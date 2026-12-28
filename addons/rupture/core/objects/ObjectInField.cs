// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// What a field does to an object: its damage adds up as that of blows does, and once it is enough the object breaks when its
    /// turn comes (see <see cref="FieldBreaks"/>). A field that is smaller than the object works where it touches it: it breaks out
    /// the pieces there, or all of an object that breaks whole.
    /// </summary>
    sealed class ObjectInField : IBreaksInTurn
    {
        const float Small = 0.5f;           // m from its middle to its corners: a smaller one is asked about in its middle only
        const int Finest = 8;               // a field that is smaller than it is asked about at no more places than this, each way

        readonly BreakableObject target;
        readonly Transform transform;
        readonly HeldPieces held;
        readonly ObjectSolid solid;
        readonly ObjectWeakness weakness;
        readonly BlowCosts costs;
        readonly BlowDamage blowDamage;
        readonly ObjectBlows blows;
        readonly PieceThrow throwing;

        bool waits;
        float energy;                       // J, since it waits
        Vector3 point;
        Vector3 pushed;                     // m/s, by the field, since it waits: what stands fast takes none of it before

        /// <summary>Initializes a new instance of the <see cref="ObjectInField"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectInField(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            held = target.Held;
            solid = target.Solid;
            weakness = target.Weakness;
            costs = target.Costs;
            blowDamage = target.BlowDamage;
            blows = target.Blows;
            throwing = target.Throwing;
        }

        // (Objects have no order of their own: of two as far off, the one that came first goes first.)
        int IBreaksInTurn.Place => 0;

        /// <summary>A field acts on it until its next look.</summary>
        internal void Take(RuptureField field, Bounds box)
        {
            if (!solid.Source || (target.IsBroken && held.objects == null)) return;
            bool inside = field.IsSmallerThan(solid.filter ? Vector3.Scale(solid.Source.bounds.extents, solid.Scale).magnitude : box.extents.magnitude);
            Vector3 at = inside ? NearestTo(field, box.center) : field.NearestOf(box);
            if (field.IsCovered(at, transform)) return;
            float damage = inside ? Inside(field, box, at, out float weaken, out float way) : Mean(field, box, out weaken, out way) * target.Volume;
            weakness.Take(field, weaken);
            if (damage <= 0f) return;
            energy += damage;
            point = at;
            if (StandsFast && field.CanMove(target.Mass) && field.TryDose(at, out var here) && (waits || here.passes)) pushed += here.push;
            if (waits) return;
            if (costs.Enough(at, energy + blowDamage.taken))
            {
                waits = true;
                FieldBreaks.Add(this, 0, way);
            }
            else
            {
                pushed = Vector3.zero;
                Hurt();
            }
        }

        // (What is a body of its own the field pushes as it is, and its pieces go on as it went.)
        bool StandsFast => !target.body || target.body.isKinematic;

        // Its damage over all of the object, J/m3, and the most it weakens it anywhere. (Each eighth of it by its middle.)
        static float Mean(RuptureField field, Bounds box, out float weaken, out float way)
        {
            weaken = 0f;
            way = float.PositiveInfinity;
            float sum = 0f;
            int places = box.extents.magnitude < Small ? 1 : 8;
            for (int i = 0; i < places; i++)
            {
                Vector3 off = places == 1 ? Vector3.zero : new Vector3((i & 1) - 0.5f, ((i >> 1) & 1) - 0.5f, (i >> 2) - 0.5f);
                if (!field.TryDose(box.center + Vector3.Scale(off, box.extents), out var dose)) continue;
                sum += dose.damage;
                weaken = Mathf.Max(weaken, dose.weaken);
                way = Mathf.Min(way, dose.way);
            }

            return sum / places;
        }

        // Where it comes nearest to the inmost part of a field.
        Vector3 NearestTo(RuptureField field, Vector3 middle)
        {
            Vector3 at = middle;
            // (From the one to the other and back: enough for all but a hair's breadth.)
            for (int turn = 0; turn < 3; turn++) Colliders.Nearest(target, field.CoreAt(at), out at);
            return at;
        }

        // What a field that is smaller than it does to it, J: nothing if it does not touch it.
        float Inside(RuptureField field, Bounds box, Vector3 at, out float weaken, out float way)
        {
            (weaken, way) = (0f, float.PositiveInfinity);
            if (!field.TryDose(at, out var dose)) return 0f;
            (weaken, way) = (dose.weaken, dose.way);
            if (dose.damage <= 0f) return 0f;
            // (What breaks whole is one part, like a pane in a building.)
            if (!target.holdTogether || target.HasBrokenVersion) return dose.damage * target.Volume;
            return Mathf.Max(dose.damage * costs.VolumeAt(at), Sum(field, box));
        }

        // Its damage all through the object, J, from places so near to each other that the field cannot be between them.
        float Sum(RuptureField field, Bounds box)
        {
            var to = Matrix4x4.identity;
            if (solid.filter) (box, to) = (Geometry.Scaled(solid.Source.bounds, solid.Scale), solid.Frame());
            Vector3Int places = new(Places(field, box.extents.x), Places(field, box.extents.y), Places(field, box.extents.z));
            float sum = 0f;
            for (int x = 0; x < places.x; x++)
                for (int y = 0; y < places.y; y++)
                    for (int z = 0; z < places.z; z++)
                    {
                        Vector3 off = new(((x + 0.5f) / places.x * 2f) - 1f, ((y + 0.5f) / places.y * 2f) - 1f, ((z + 0.5f) / places.z * 2f) - 1f);
                        if (field.TryDose(to.MultiplyPoint3x4(box.center + Vector3.Scale(off, box.extents)), out var dose)) sum += dose.damage;
                    }

            return sum / (places.x * places.y * places.z) * target.Volume;
        }

        static int Places(RuptureField field, float half)
        {
            int places = 1;
            while (places < Finest && field.IsSmallerThan(half / places)) places++;
            return places;
        }

        void Hurt()
        {
            float all = energy;
            energy = 0f;
            // (It is done all over, and not by something that strikes: that leaves no dent.)
            throwing.pushed = pushed;
            // (It may have to wait for its cut: then its pieces take that along once they are there.)
            if (!blows.Hurt(all, point, Vector3.zero, false) || held.objects != null) throwing.pushed = Vector3.zero;
            pushed = Vector3.zero;
        }

        /// <inheritdoc />
        int IBreaksInTurn.LoosenedBy(int part)
        {
            if (!waits || !target || !target.isActiveAndEnabled) return 0;
            if (held.objects != null || target.holdTogether) return Mathf.Max(1, target.Cutting.Ready ? costs.FreedBy(point, energy + blowDamage.taken).Count : 1);
            return target.IsBroken ? 0 : target.Pattern.PiecesToCome;
        }

        /// <inheritdoc />
        void IBreaksInTurn.Break(List<int> parts)
        {
            waits = false;
            Hurt();
        }

        /// <summary>It is whole, and no field has done anything to it.</summary>
        internal void Forget()
        {
            weakness.Forget();
            energy = 0f;
            pushed = throwing.pushed = Vector3.zero;
            if (!waits) return;
            waits = false;
            FieldBreaks.Drop(this);
        }
    }
}
