// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>An object breaks: into all its pieces at once, or a blow at a time into those the blow can free.</summary>
    sealed class ObjectBreaking
    {
        readonly BreakableObject target;
        readonly Transform transform;
        readonly ObjectSources sources;
        readonly PieceLooks looks;
        readonly ObjectCutting cutting;
        readonly PieceBones bones;
        readonly PieceThrow throwing;
        readonly PieceMaker maker;
        readonly ReadyPieces ahead;
        readonly BreakingAgain again;
        readonly HeldPieces held;
        readonly WholeObject whole;
        readonly BlowCosts costs;
        readonly PreparedVersion version;
        readonly ObjectCracks cracks;
        readonly ObjectDents dents;

        const float Blunt = 0.2f;       // m: how large what breaks it is taken to be, for the dent it leaves

        /// <summary>Initializes a new instance of the <see cref="ObjectBreaking"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectBreaking(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            sources = target.Sources;
            looks = target.Looks;
            cutting = target.Cutting;
            bones = target.Bones;
            throwing = target.Throwing;
            maker = target.Maker;
            ahead = target.Ahead;
            again = target.Again;
            held = target.Held;
            whole = target.Whole;
            costs = target.Costs;
            version = target.Version;
            cracks = target.Cracks;
            dents = target.Dents;
        }

        /// <summary>It breaks now: into a prepared version of it, or into the pieces it was cut into.</summary>
        internal void Break(Vector3 point, Vector3 velocity, float energy)
        {
            using var timed = RupturePerf.Measure("Object.Break");
            if (target.HasBrokenVersion) { version.Break(point, velocity, energy); throwing.pushed = Vector3.zero; return; }
            if (!cutting.Complete(point)) return;
            cutting.WaitForCooking();
            looks.Forget();
            ahead.Check();
            if (!target.holdTogether) dents.Struck(point, velocity, energy, Blunt);
            target.IsBroken = true;
            if (target.holdTogether) BreakHeld(point, velocity, energy);
            else BreakLoose(point, velocity, energy);
            throwing.pushed = Vector3.zero;
        }

        // Every piece flies on as a body of its own.
        void BreakLoose(Vector3 point, Vector3 velocity, float energy)
        {
            var t = transform;
            Vector3 baseVelocity = target.body ? target.body.linearVelocity : Vector3.zero;
            Vector3 spin = target.body ? target.body.angularVelocity : Vector3.zero;
            float reach = throwing.Reach;
            throwing.FindMiddle();
            var mould = maker.MouldForRest(t, sources.shown, t.parent, cutting.arrays.Count, true);
            for (int i = 0; i < cutting.arrays.Count; i++)
            {
                var go = maker.Make(i, mould, t.parent);
                dents.Made(i, go);
                var rb = go.GetComponent<Rigidbody>();
                // Pieces near the point struck are thrown with what struck them, the rest keep the object's own motion (or their bone's).
                Vector3 centre = go.transform.TransformPoint(cutting.arrays[i].Centre);
                bones.Motion(i, centre, out var carried, out var turning);
                rb.linearVelocity = baseVelocity + carried + throwing.pushed + Vector3.Cross(spin, centre - t.position) + PieceThrow.Thrown(velocity, centre, point, reach) + throwing.Opening(i, go.transform.rotation);
                rb.angularVelocity = spin + turning;
                maker.spawned.Add(rb);
                RuptureRecorder.Made(go);
                RuptureManager.Track(rb, target.pieceLife, target.pieceEnd, target.endTime, target.lifeFromRest);
                again.Let(go, i);
            }
            ahead.Drop();
            whole.Gone(point, energy);
        }

        // The first blow: every piece takes the object's place, all in one group (standing, or moving as the
        // object moved), and the blow frees what it can.
        void BreakHeld(Vector3 point, Vector3 velocity, float energy)
        {
            throwing.FindMiddle();
            held.Stand();
            ahead.Drop();
            for (int i = 0; i < held.objects.Length; i++) dents.Made(i, held.objects[i]);
            whole.Gone(point, energy, false);
            Strike(point, velocity, energy <= 0f ? target.BreakEnergy * 0.25f : energy);
            // Told only now, so that Pieces already holds what this first blow freed.
            target.TellBroken(point);
        }

        /// <summary>A blow on it, or on the pieces of it that still hold together. True: something came loose.</summary>
        internal bool Strike(Vector3 point, Vector3 velocity, float energy)
        {
            if (held.objects == null)
            {
                if (target.IsBroken || costs.OnlyGives || (target.holdTogether && energy > 0f && !costs.Enough(point, energy))) return false;
                target.Break(point, velocity, energy);
                return held.objects != null ? maker.spawned.Count > 0 : target.IsBroken;
            }

            var freed = costs.FreedBy(point, energy);
            if (freed.Count == 0) return false;
            float radius = BlowCosts.RadiusFor(energy, costs.ShatterEnergy), volume = 0f;
            var struck = new HashSet<int>();
            foreach (int i in freed)
            {
                struck.Add(held.groupOf[i]);
                held.Loosen(i, point, velocity, radius);
                cracks.Lost(i);
                volume += cutting.arrays[i].volume;
            }

            foreach (int group in struck) held.Split(group);
            dents.Struck(point, velocity, energy, Blunt);
            RuptureEvents.RaiseFractured(point, energy, target.Material, volume);
            return true;
        }
    }
}
