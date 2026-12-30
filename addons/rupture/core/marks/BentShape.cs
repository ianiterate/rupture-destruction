// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// How a thing of metal has been bent out of shape: the dents in it, and how far it bows and twists along its length. It says
    /// where every point of it has moved to, so what is drawn of it, in one or in pieces, and what lies on it all bend alike. All
    /// in its own space at real size, in metres.
    /// </summary>
    sealed class BentShape
    {
        /// <summary>How deep a dent may be, of how far it reaches: a deeper one would fold over.</summary>
        const float Deepest = 0.5f;
        const float Joins = 0.35f;          // of its reach: a blow as near to an old dent as this deepens that one
        const float JoinsWhenFull = 1.5f;   // the same, once it may have no more dents
        const float FinestEdge = 0.012f;    // m: a shorter edge is not cut for a dent
        const float EdgesAcross = 5f;       // from the middle of a dent to its outline
        const float MostTwist = 40f;        // degrees
        const float Bends = 1e-4f;          // m: less is not seen
        const float RoundIt = 2.6f;         // of a dent's reach: a box that has all of it, with a little to spare
        const float NearIt = 1.7f;          // of the square of its reach: what is further off has not moved
        const float Parts = 14f;            // of its length: an edge that runs along more than one of them is too long to bow

        readonly List<BentDent> dents = new();
        Bounds dented;                      // round its dents
        BentCurve curve;
        int bowed;                          // what Folds was when it began to bow

        /// <summary>Initializes a new instance of the <see cref="BentShape"/> class.</summary>
        /// <param name="bounds">Of the thing, at real size.</param>
        internal BentShape(Bounds bounds)
        {
            int axis = Geometry.Longest(bounds.size);
            curve = new BentCurve { axis = axis, low = bounds.min[axis], length = bounds.size[axis], centre = bounds.center, knee = 0.5f };
        }

        /// <summary>The same shape for a part that was cut from the thing: from here on each is bent by itself.</summary>
        internal BentShape Copy()
        {
            var copy = new BentShape(default) { dented = dented, curve = curve, bowed = bowed, Changes = Changes, Folds = Folds };
            copy.dents.AddRange(dents);
            return copy;
        }

        /// <summary>Goes up with every change.</summary>
        internal int Changes { get; private set; }

        /// <summary>Goes up with every change that may need a finer mesh: a dent that is new or reaches further, or the first time it bows.</summary>
        internal int Folds { get; private set; }

        /// <summary>How it bows.</summary>
        internal BentCurve Curve => curve;

        /// <summary>Copies its dents for a job.</summary>
        internal NativeArray<BentDent> DentsFor(Allocator allocator)
        {
            var copy = new NativeArray<BentDent>(dents.Count, allocator);
            for (int i = 0; i < dents.Count; i++) copy[i] = dents[i];
            return copy;
        }

        /// <summary>How many dents are in it.</summary>
        internal int Dents => dents.Count;

        /// <summary>Whether it bows or twists.</summary>
        internal bool Bows => curve.bows;

        /// <summary>Whether it is bent at all.</summary>
        internal bool IsBent => Bows || dents.Count > 0;

        /// <summary>The way its longest side runs.</summary>
        internal int Axis => curve.axis;

        /// <summary>How long it is.</summary>
        internal float Length => curve.length;

        /// <summary>The middle of it.</summary>
        internal Vector3 Middle => curve.centre;

        /// <summary>Lets it sag between its two ends, which stay where they are: from its load, or because it is hot. It never comes back up by itself.</summary>
        /// <param name="by">How far, and which way, in the middle.</param>
        /// <param name="turn">How far it is twisted there, degrees.</param>
        internal void Sag(Vector3 by, float turn)
        {
            by[curve.axis] = 0f;
            if (by.sqrMagnitude <= curve.sag.sqrMagnitude + (Bends * Bends) && Mathf.Abs(turn) <= Mathf.Abs(curve.sagTwist) + 0.02f) return;
            curve.sag = by;
            curve.sagTwist = turn;
            Bowed();
        }

        /// <summary>A blow bends it between its two ends, further than it was.</summary>
        /// <param name="by">How far, and which way.</param>
        /// <param name="turn">How far that twists it, degrees.</param>
        /// <param name="at">Where it was struck.</param>
        /// <param name="most">How far blows may bend it in all, m.</param>
        internal void Bow(Vector3 by, float turn, Vector3 at, float most)
        {
            by[curve.axis] = 0f;
            if (by.sqrMagnitude < Bends * Bends) return;
            float where = Mathf.Clamp((at[curve.axis] - curve.low) / Mathf.Max(1e-5f, Length), 0.2f, 0.8f);
            // (Struck again in another place, it is bent most somewhere between the two.)
            curve.knee = Mathf.Lerp(where, curve.knee, curve.bow.magnitude / (curve.bow.magnitude + by.magnitude));
            curve.bow = Vector3.ClampMagnitude(curve.bow + by, most);
            curve.twist = Mathf.Clamp(curve.twist + turn, -MostTwist, MostTwist);
            Bowed();
        }

        void Bowed()
        {
            if (!curve.bows) bowed = ++Folds;
            curve.bows = true;
            Changes++;
        }

        /// <summary>Pushes a dent into it.</summary>
        /// <param name="at">Where.</param>
        /// <param name="push">How deep, and which way.</param>
        /// <param name="reach">How far round it the surface is pushed along.</param>
        /// <param name="most">How many dents it may have. Past that a blow only deepens those it has.</param>
        /// <returns>Whether it left anything to see.</returns>
        internal bool Push(Vector3 at, Vector3 push, float reach, int most)
        {
            if (push.sqrMagnitude < Bends * Bends || reach <= 0f) return false;
            int near = NearestDent(at, dents.Count < most ? Joins : JoinsWhenFull, reach);
            if (near < 0 && dents.Count >= most) return false;
            var dent = near >= 0 ? dents[near] : new BentDent { at = at, reach = reach, turn = (at.x * 12.9f) + (at.y * 78.2f) + (at.z * 37.7f) };
            if (near < 0 || reach > dent.reach) dent.fold = ++Folds;
            dent.reach = Mathf.Max(dent.reach, reach);
            // (Twice the energy does not push it in twice as far.)
            Vector3 way = (dent.push + push).normalized;
            dent.push = way * Mathf.Min(dent.reach * Deepest, Mathf.Sqrt(dent.push.sqrMagnitude + push.sqrMagnitude));
            if (near >= 0) dents[near] = dent;
            else dents.Add(dent);
            if (dents.Count == 1) dented = Round(dent);
            else dented.Encapsulate(Round(dent));
            Changes++;
            return true;
        }

        static Bounds Round(BentDent dent) => new(dent.at, Vector3.one * (dent.reach * RoundIt));

        int NearestDent(Vector3 at, float within, float reach)
        {
            int nearest = -1;
            float best = float.PositiveInfinity;
            for (int i = 0; i < dents.Count; i++)
            {
                float far = (dents[i].at - at).magnitude;
                if (far >= best || far > within * Mathf.Max(reach, dents[i].reach)) continue;
                best = far;
                nearest = i;
            }

            return nearest;
        }

        /// <summary>Tells which edges are too long to bend as this does, by their two ends. The same from either end, so no gap opens.</summary>
        /// <param name="folds">What <see cref="Folds"/> was when the mesh was last made fine enough: only what came since is looked at. -1: it never was.</param>
        internal System.Func<Vector3, Vector3, bool> CoarseSince(int folds)
        {
            var since = dents.FindAll(dent => dent.fold > folds).ToArray();
            var round = since.Length > 0 ? Round(since[0]) : default;
            foreach (var dent in since) round.Encapsulate(Round(dent));
            bool bows = Bows && bowed > folds;
            return (a, b) => (bows && IsCoarse(b - a, Axis, Length)) || (since.Length > 0 && IsCoarse(a, b, since, round));
        }

        static bool IsCoarse(Vector3 a, Vector3 b, BentDent[] dents, Bounds round)
        {
            Vector3 way = b - a, middle = (a + b) * 0.5f;
            if (!round.Intersects(new Bounds(middle, Geometry.Abs(way)))) return false;
            float length = way.magnitude;
            foreach (var dent in dents)
                if (length > Mathf.Max(FinestEdge, dent.reach / EdgesAcross) && (middle - dent.at).magnitude < (dent.reach * BentDent.Outmost) + (length * 0.5f)) return true;
            return false;
        }

        /// <summary>Whether an edge is too long for something of this length to bow, however far it does.</summary>
        /// <param name="way">From one end of the edge to the other.</param>
        /// <param name="axis">The way the thing runs.</param>
        /// <param name="length">How long it is, m.</param>
        internal static bool IsCoarse(Vector3 way, int axis, float length) => Mathf.Abs(way[axis]) > length / Parts;

        /// <summary>Whether anything within a box has moved.</summary>
        internal bool Moves(Bounds within)
        {
            if (Bows) return true;
            if (dents.Count == 0 || !dented.Intersects(within)) return false;
            foreach (var dent in dents) if (within.SqrDistance(dent.at) < dent.reach * dent.reach * NearIt) return true;
            return false;
        }

        /// <summary>How much of the sag a point takes part in: 0 at both ends, 1 in the middle.</summary>
        internal float Belly(Vector3 at) => curve.Belly(at);

        /// <summary>Where a point of it has moved to.</summary>
        internal Vector3 Moved(Vector3 at)
        {
            Vector3 to = curve.Moved(at);
            if (dents.Count == 0 || !dented.Contains(at)) return to;
            foreach (var dent in dents) to += dent.Moves(at);
            return to;
        }

        /// <summary>The way a surface faces once it has moved.</summary>
        /// <param name="at">A point of it, before.</param>
        /// <param name="moved">Where that point has moved to.</param>
        /// <param name="normal">The way it faced, of length 1.</param>
        internal Vector3 Faced(Vector3 at, Vector3 moved, Vector3 normal) => BentJob.Faced(this, at, moved, normal);

        /// <summary>Straight again.</summary>
        internal void Straighten()
        {
            dents.Clear();
            curve.sag = curve.bow = Vector3.zero;
            curve.sagTwist = curve.twist = 0f;
            curve.knee = 0.5f;
            curve.bows = false;
            Changes++;
        }
    }
}
