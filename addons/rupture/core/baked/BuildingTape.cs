// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// What became of one baked building while a <see cref="RuptureRecorder"/> ran: which body each piece rode and
    /// where that body was. For a playback the building draws itself from this instead of from its bodies, which
    /// stay as they are.
    /// </summary>
    sealed class BuildingTape
    {
        // One use of a body from the pool.
        sealed class Ride
        {
            public readonly PoseTrack poses = new();
            public BakedBody body;
            public int use;
            /// <summary>When it became part of the merged rubble, which shows it from then on.</summary>
            public float merged = float.PositiveInfinity;
        }

        enum Kind : byte { Piece, Element, Section }

        const int Standing = -1;

        readonly BakedBuilding building;
        readonly List<Ride> rides = new();
        readonly Dictionary<(BakedBody body, int use), int> rideOf = new();
        int[] rideNow = System.Array.Empty<int>();   // by the number of a body, now
        readonly List<(float time, Kind kind, int index, int was, int now)> changes = new();
        // What was last noted of each piece, element (as the building counts them, but with rides for bodies) and section.
        readonly int[] piece, element, section;
        // The same, as the playback shows it, and how many of the changes that takes.
        int[] shownPiece, shownElement, shownSection;
        int applied;
        float shownAt;

        /// <summary>Initializes a new instance of the <see cref="BuildingTape"/> class.</summary>
        public BuildingTape(BakedBuilding building, float now)
        {
            this.building = building;
            piece = new int[building.structure.CountWithSmaller];
            element = new int[building.structure.elements.Length];
            section = new int[building.structure.sections.Length];
            System.Array.Fill(piece, Standing); System.Array.Fill(element, Standing);
            Sample(now);
            changes.Clear();   // (how it was when the recording began is no change)
            building.taping.Add(this);
        }

        /// <summary>The building it is of.</summary>
        public BakedBuilding Of => building;

        /// <summary>How many loose parts it has followed.</summary>
        public int Rides => rides.Count;

        /// <summary>The recording is dropped.</summary>
        public void Leave() { if (building) building.taping.Remove(this); }

        /// <summary>Notes what changed and where every loose part is.</summary>
        public void Sample(float now)
        {
            if (!building) return;
            var bodies = building.LooseParts;
            if (rideNow.Length < bodies.Count) rideNow = new int[bodies.Count * 2];
            for (int i = 0; i < bodies.Count; i++)
            {
                var body = bodies[i];
                if (!body.active) continue;
                var key = (body, body.use);
                var pose = body.Pose;
                if (!rideOf.TryGetValue(key, out int r))
                {
                    rideOf[key] = r = rides.Count;
                    rides.Add(new Ride { body = body, use = body.use });
                    LeadOn(body, now, pose);
                }
                rideNow[i] = r;
                rides[r].poses.Add(now, pose);
            }
            building.ReadState(this, now);
        }

        // What a new part came from is drawn until now: it ends where the new one begins, and does not halt just before.
        void LeadOn(BakedBody body, float now, PoseTrack.Pose pose)
        {
            int from = Standing;
            if (body.pieces.Count > 0) from = piece[First(body.pieces)];
            else if (body.elements.Count > 0) from = element[First(body.elements)];
            if (from >= 0 && rides[from].poses.Last < now) rides[from].poses.Add(now, pose);
        }

        static int First(HashSet<int> of) { using var one = of.GetEnumerator(); one.MoveNext(); return one.Current; }

        /// <summary>The state of a piece as the building has it now (a body by its number, or below zero).</summary>
        public void Piece(int g, int state, float now) => Note(Kind.Piece, piece, g, state >= 0 ? rideNow[state] : state, now);

        /// <summary>The state of an element as the building has it now.</summary>
        public void Element(int m, int state, float now) => Note(Kind.Element, element, m, state >= 0 ? rideNow[state] : state, now);

        /// <summary>Whether a section is opened up.</summary>
        public void Section(int k, bool open, float now) => Note(Kind.Section, section, k, open ? 1 : 0, now);

        void Note(Kind kind, int[] last, int index, int state, float now)
        {
            int was = last[index];
            if (was == state) return;
            // Merged into the rubble it is no body's any more, but it still lies there.
            if (kind != Kind.Section && state < Standing && was >= 0 && Lies(rides[was], now)) return;
            changes.Add((now, kind, index, was, state));
            last[index] = state;
        }

        bool Lies(Ride ride, float now)
        {
            if (!float.IsPositiveInfinity(ride.merged)) return true;
            if (!building.WasMerged(ride.body, ride.use)) return false;
            ride.merged = now;
            return true;
        }

        /// <summary>A part comes back out of the merged rubble, which does not show it any more: until now it is drawn where it lay.</summary>
        /// <param name="body">The body it was.</param>
        /// <param name="use">Which use of that.</param>
        /// <param name="elements">The whole elements it carries,</param>
        /// <param name="single">and the single pieces.</param>
        /// <param name="now">The time.</param>
        /// <param name="lay">Where it lay.</param>
        public void Returns(BakedBody body, int use, int[] elements, int[] single, float now, PoseTrack.Pose lay)
        {
            if (rideOf.TryGetValue((body, use), out int r)) rides[r].merged = float.PositiveInfinity;
            else
            {
                // (It lay there before the recording began, and was taken for gone.)
                rideOf[(body, use)] = r = rides.Count;
                rides.Add(new Ride { body = body, use = use });
                foreach (int m in elements) element[m] = r;
                foreach (int g in single) piece[g] = r;
            }

            rides[r].poses.Add(now, lay);
        }

        /// <summary>Forgets what came before a time.</summary>
        public void DropBefore(float time)
        {
            int old = 0;
            while (old < changes.Count && changes[old].time < time) old++;
            changes.RemoveRange(0, old);
            foreach (var r in rides) r.poses.ForgetBefore(time);
        }

        /// <summary>The building draws from the tape from now on.</summary>
        /// <param name="start">When the recording starts: what was merged into the rubble before is not drawn here.</param>
        public void Begin(float start)
        {
            if (!building) return;
            shownPiece = (int[])piece.Clone(); shownElement = (int[])element.Clone(); shownSection = (int[])section.Clone();
            applied = changes.Count;
            foreach (var r in rides) if (r.merged < start) r.merged = float.NegativeInfinity;
            building.BeginReplay(this);
        }

        /// <summary>Back to the building as it is.</summary>
        public void End() { if (building) building.EndReplay(); }

        /// <summary>Goes to a time.</summary>
        public void Show(float time)
        {
            if (!building) return;
            shownAt = time;
            for (; applied < changes.Count && changes[applied].time <= time; applied++) Apply(changes[applied], changes[applied].now);
            for (; applied > 0 && changes[applied - 1].time > time; applied--) Apply(changes[applied - 1], changes[applied - 1].was);
            for (int k = 0; k < shownSection.Length; k++) building.sections.Show(k, shownSection[k] == 0);
        }

        void Apply((float time, Kind kind, int index, int was, int now) change, int to) =>
            (change.kind switch { Kind.Piece => shownPiece, Kind.Element => shownElement, _ => shownSection })[change.index] = to;

        /// <summary>Whether a section stands closed at the time shown, and is drawn as one.</summary>
        public bool Closed(int k) => shownSection[k] == 0;

        /// <summary>Whether an element is in pieces at the time shown.</summary>
        public bool InPieces(int m) => shownElement[m] < Standing;

        /// <summary>What a piece went with at the time shown: with the building (Standing), with a loose part (its number here), or gone.</summary>
        /// <param name="m">Its element.</param>
        /// <param name="g">The piece.</param>
        public int RideOf(int m, int g) => InPieces(m) ? shownPiece[g] : shownElement[m];

        /// <summary>Whether something that came at a time was there at the time shown.</summary>
        public bool Shows(float came) => came <= shownAt;

        /// <summary>Whether something is drawn with the building, where a loose part was, or not at all.</summary>
        /// <param name="ofElement">An element, or else a piece.</param>
        /// <param name="index">Its number.</param>
        /// <param name="root">Where the building stands.</param>
        /// <param name="frame">Where its frame was at the time shown.</param>
        /// <param name="loose">Whether it had come loose.</param>
        public bool FrameOf(bool ofElement, int index, Matrix4x4 root, out Matrix4x4 frame, out bool loose)
        {
            int state = (ofElement ? shownElement : shownPiece)[index];
            loose = state >= 0;
            return FrameOf(state, root, out frame);
        }

        /// <summary>Where something was at the time shown.</summary>
        /// <param name="ride">What it went with.</param>
        /// <param name="root">Where the building stands.</param>
        /// <param name="frame">Where its frame was.</param>
        /// <returns>False if it was not there, or lay in the merged rubble.</returns>
        public bool FrameOf(int ride, Matrix4x4 root, out Matrix4x4 frame)
        {
            frame = root;
            if (ride == Standing) return true;
            if (ride < 0 || float.IsNegativeInfinity(rides[ride].merged)) return false;
            frame = FrameAt(ride);
            return true;
        }

        // (Many pieces ride one body: its place is worked out once for each moment.)
        readonly Dictionary<int, Matrix4x4> frames = new();
        float framesAt = float.NaN;

        Matrix4x4 FrameAt(int ride)
        {
            if (!Mathf.Approximately(framesAt, shownAt)) { frames.Clear(); framesAt = shownAt; }
            if (!frames.TryGetValue(ride, out var frame)) frames[ride] = frame = rides[ride].poses.At(shownAt).Matrix;
            return frame;
        }
    }
}
