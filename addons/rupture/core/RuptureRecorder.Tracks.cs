// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // What it records: the bodies and pieces, which of the whole objects were there, and the baked buildings.
    public partial class RuptureRecorder
    {
        sealed class Track
        {
            public Transform at;
            public Rigidbody body;
            /// <summary>Nothing to see itself: pieces hang from it, so it is never switched off.</summary>
            public bool carrier;
            public float from, until = float.PositiveInfinity;
            public readonly PoseTrack poses = new();

            // As it was before the playback.
            bool wasActive, wasKinematic;
            Vector3 wasAt, wasScale, wasVelocity, wasSpin;
            Quaternion wasTurned;

            public void Sample(float now)
            {
                if (!float.IsPositiveInfinity(until)) return;
                // Removed, or put away into a pool: its part of the recording ends here.
                if (!at || !at.gameObject.activeInHierarchy) { until = now; return; }
                poses.Add(now, PoseTrack.Pose.Of(at));
            }

            public void Show(float time)
            {
                if (!at) return;
                // Before it came loose, or after it was removed, it is not there.
                bool there = carrier || (time > from && time < until);
                if (at.gameObject.activeSelf != there) at.gameObject.SetActive(there);
                if (!there) return;
                var pose = poses.At(time);
                at.localScale = pose.scale;
                at.SetPositionAndRotation(pose.position, pose.rotation);
            }

            public void Remember()
            {
                if (!at) return;
                wasActive = at.gameObject.activeSelf;
                at.GetLocalPositionAndRotation(out wasAt, out wasTurned);
                wasScale = at.localScale;
                if (!body) return;
                wasKinematic = body.isKinematic;
                if (!wasKinematic) { wasVelocity = body.linearVelocity; wasSpin = body.angularVelocity; }
                body.isKinematic = true;
            }

            public void GiveBack(bool place)
            {
                if (!at) return;
                if (at.gameObject.activeSelf != wasActive) at.gameObject.SetActive(wasActive);
                // A piece that hangs from a carrier always goes back to its place on it.
                bool hangs = !body && at.parent;
                if (place || hangs)
                {
                    at.SetLocalPositionAndRotation(wasAt, wasTurned);
                    at.localScale = wasScale;
                }
                if (!body) return;
                body.isKinematic = wasKinematic;
                if (wasKinematic) return;
                body.linearVelocity = place ? wasVelocity : Vector3.zero;
                body.angularVelocity = place ? wasSpin : Vector3.zero;
            }
        }

        // A renderer that a break switched off, or putting it back on.
        sealed class Switch
        {
            public Renderer renderer;
            public readonly List<(float time, bool on)> turns = new();
            bool was;

            public void Show(float time)
            {
                if (!renderer) return;
                bool on = !turns[0].on;
                foreach (var turn in turns) if (turn.time < time) on = turn.on;
                if (renderer.enabled != on) renderer.enabled = on;
            }

            public void Remember() => was = renderer && renderer.enabled;
            public void GiveBack() { if (renderer) renderer.enabled = was; }
        }

        // The recorders that are recording or hold a recording.
        static readonly List<RuptureRecorder> holding = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { holding.Clear(); Throwing = false; }

        readonly List<Track> tracks = new();
        readonly Dictionary<Transform, Track> trackOf = new();
        readonly List<Switch> switches = new();
        readonly List<Baked.BuildingTape> tapes = new();
        readonly HashSet<GameObject> kept = new();
        float nextSample, nextLook;

        /// <summary>Whether a recording is being played back anywhere.</summary>
        internal static bool AnyPlaying => holding.Exists(r => r.IsPlaying);
        /// <summary>When the earliest of the recordings begins. Infinity: there is none.</summary>
        internal static float Earliest
        {
            get
            {
                float first = float.PositiveInfinity;
                foreach (var r in holding) first = Mathf.Min(first, r.start);
                return first;
            }
        }
        /// <summary>Whether anything is recording, or holds a recording.</summary>
        internal static bool AnyHolding => holding.Count > 0;

        /// <summary>A piece has been made, or something pieces hang from (a carrier): it is there from now on.</summary>
        internal static void Made(GameObject piece, bool carrier = false)
        {
            foreach (var r in holding) if (!r.IsPlaying) r.Follow(piece.transform, carrier);
        }

        /// <summary>A break switched a renderer off, or putting it back switched it on.</summary>
        internal static void Switched(Renderer renderer, bool on)
        {
            foreach (var r in holding)
            {
                if (r.IsPlaying) continue;
                var s = r.switches.Find(x => x.renderer == renderer);
                if (s == null) { s = new Switch { renderer = renderer }; r.switches.Add(s); }
                s.turns.Add((UnityEngine.Time.time, on));
            }
        }

        /// <summary>Takes something out of the scene for good, or only out of sight while a recording still shows it.</summary>
        internal static void Remove(GameObject go)
        {
            bool holds = false;
            foreach (var r in holding)
            {
                if (!r.trackOf.TryGetValue(go.transform, out var track)) continue;
                holds = true;
                r.kept.Add(go);
                track.until = Mathf.Min(track.until, UnityEngine.Time.time);
            }
            if (holds) go.SetActive(false);
            else Destroy(go);
        }

        void Follow(Transform piece, bool carrier)
        {
            if ((records.value & (1 << piece.gameObject.layer)) == 0 && !carrier) return;
            if (!trackOf.TryGetValue(piece, out var track))
            {
                trackOf[piece] = track = new Track { at = piece, from = UnityEngine.Time.time };
                track.poses.Add(track.from, PoseTrack.Pose.Of(piece));
                tracks.Add(track);
            }
            track.carrier |= carrier;
        }

        void Look(float now, bool first)
        {
            foreach (var body in FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude))
            {
                if (body.isKinematic || (records.value & (1 << body.gameObject.layer)) == 0 || trackOf.ContainsKey(body.transform)) continue;
                // (A building's loose parts are on its tape.)
                if (body.TryGetComponent<Baked.BakedBody>(out _) || ReadyPieces.Waits(body.transform)) continue;
                Follow(body.transform, false);
                // What was there before it was found was there all along.
                if (first) trackOf[body.transform].from = float.NegativeInfinity;
            }
            foreach (var building in Baked.BakedBuilding.All)
                if (!tapes.Exists(t => t.Of == building)) tapes.Add(new Baked.BuildingTape(building, now));
        }

        // Before a playback: how everything is now, to put it back after.
        void Remember()
        {
            foreach (var t in tracks)
            {
                // (Its body may have come after the piece itself, or gone.)
                if (t.at) t.body = t.at.GetComponent<Rigidbody>();
                t.Remember();
            }
            foreach (var s in switches) s.Remember();
            foreach (var tape in tapes) tape.Begin(start);
            RubbleField.HideFrom(start);
        }

        void GiveBack(bool place)
        {
            foreach (var t in tracks) t.GiveBack(place);
            foreach (var s in switches) s.GiveBack();
            foreach (var tape in tapes) tape.End();
            RubbleField.HideFrom(float.PositiveInfinity);
        }

        // Only the last seconds are kept: what ended before them goes.
        void DropBefore(float time)
        {
            start = time;
            int left = 0;
            for (int i = 0; i < tracks.Count; i++)
            {
                var t = tracks[i];
                if (t.until > time) { t.poses.ForgetBefore(time); tracks[left++] = t; continue; }
                trackOf.Remove(t.at);
                if (t.at && kept.Remove(t.at.gameObject)) Free(t.at.gameObject);
            }
            tracks.RemoveRange(left, tracks.Count - left);
            for (int i = switches.Count - 1; i >= 0; i--)
            {
                var turns = switches[i].turns;
                // (The last turn before it tells how the renderer was at the start.)
                while (turns.Count > 1 && turns[1].time <= time) turns.RemoveAt(0);
                if (!switches[i].renderer) switches.RemoveAt(i);
            }
            foreach (var tape in tapes) tape.DropBefore(time);
            DropEffects(time);
        }

        // Out of the scene, unless another recorder still shows it.
        static void Free(GameObject go)
        {
            if (go && !holding.Exists(r => r.kept.Contains(go))) Destroy(go);
        }

        void ForgetTracks()
        {
            var gone = new List<GameObject>(kept);
            kept.Clear();
            foreach (var go in gone) Free(go);
            foreach (var tape in tapes) tape.Leave();
            tracks.Clear(); trackOf.Clear(); switches.Clear(); tapes.Clear();
        }
    }
}
