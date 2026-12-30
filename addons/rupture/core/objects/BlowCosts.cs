// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Rupture
{
    /// <summary>What a blow on an object can free: the piece it lands on first, then the cheapest of the others.</summary>
    sealed class BlowCosts
    {
        readonly BreakableObject target;
        readonly CutPattern pattern;
        readonly ObjectCutting cutting;
        readonly HeldPieces held;
        readonly ObjectHeat heat;

        /// <summary>Initializes a new instance of the <see cref="BlowCosts"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal BlowCosts(BreakableObject target)
        {
            this.target = target;
            pattern = target.Pattern;
            cutting = target.Cutting;
            held = target.Held;
            heat = target.Heat;
        }

        /// <summary>J to break a cubic metre of it into fragments, as tough as it is set and as hot as it is.</summary>
        internal float ShatterEnergy => target.Material.shatterEnergy * Mathf.Max(0f, heat.Toughness);

        /// <summary>J of the weakest blow that does something to it: all that breaks it, or, holding together, what a piece of usual size costs.</summary>
        internal float Least => target.BreakEnergy / (target.holdTogether && !target.HasBrokenVersion ? Mathf.Max(1, cutting.arrays == null ? pattern.PiecesToCome : cutting.arrays.Count) : 1);

        /// <summary>The ball that much energy could break, m.</summary>
        internal static float RadiusFor(float energy, float perM3) => Mathf.Pow(energy / Mathf.Max(1e-6f, perM3) * 3f / (4f * Mathf.PI), 1f / 3f);

        /// <summary>Whether it is steel that no blow breaks, as long as nothing else did: it only gives.</summary>
        internal bool OnlyGives => !target.blowsBreakSteel && !target.IsBroken && target.Material.behaviour == BreakBehaviour.Ductile && !target.HasBrokenVersion;

        /// <summary>
        /// Whether a first blow of this energy breaks it: all of its break energy for one that shatters whole, and enough to free a
        /// piece for one that holds together.
        /// </summary>
        internal bool Enough(Vector3 point, float energy)
        {
            if (OnlyGives) return false;
            if (!target.holdTogether || target.HasBrokenVersion) return energy >= target.BreakEnergy;
            if (cutting.arrays == null || cutting.arrays.Count == 0) return energy >= target.BreakEnergy / pattern.PiecesToCome;
            foreach (var (cost, _) in Of(point, energy, out _)) if (Affords(energy, cost)) return true;
            return false;
        }

        /// <summary>How large the piece at a place is, m3: about, as long as it is not cut.</summary>
        internal float VolumeAt(Vector3 point)
        {
            if (cutting.arrays == null || cutting.arrays.Count == 0) return target.Volume / pattern.PiecesToCome;
            int struck = StruckPiece(point, 0.05f);
            return struck < 0 ? 0f : cutting.arrays[struck].volume;
        }

        /// <summary>
        /// What a blow breaks off; nothing if it is too weak. The piece it lands on comes first, if the energy is enough for it,
        /// and the cheapest of the others after it. Small pieces are cheap, so where the pieces are small (round Focus, or where it
        /// is thin) it crumbles, even a little way off and also when the one struck is too much for the blow.
        /// </summary>
        internal List<int> FreedBy(Vector3 point, float energy)
        {
            var costs = Of(point, energy, out int struck);
            costs.Sort((x, y) => x.cost.CompareTo(y.cost));
            int first = costs.FindIndex(c => c.piece == struck);
            if (first > 0 && Affords(energy, costs[first].cost))
            {
                costs.Insert(0, costs[first]);
                costs.RemoveAt(first + 1);
            }

            var freed = new List<int>();
            float left = energy;
            foreach (var (cost, piece) in costs)
            {
                if (!Affords(left, cost)) break;
                left = Mathf.Max(0f, left - cost);
                freed.Add(piece);
            }

            return freed;
        }

        // What each piece that still holds costs a blow. The one it lands on costs its own volume and no more; any other
        // costs its volume inside the ball that much energy could break, and more the further outside it lies.
        List<(float cost, int piece)> Of(Vector3 point, float energy, out int struck)
        {
            float perM3 = ShatterEnergy, reach = Mathf.Max(0.05f, RadiusFor(energy, perM3));
            struck = StruckPiece(point, reach);
            var costs = new List<(float cost, int piece)>();
            for (int i = 0; i < cutting.arrays.Count; i++)
            {
                if (!held.Holds(i)) continue;
                float d = i == struck ? 0f : Vector3.Distance(held.PlaceOf(i).MultiplyPoint3x4(cutting.arrays[i].Centre), point) / reach;
                costs.Add((perM3 * cutting.arrays[i].volume * Mathf.Max(1f, d * d), i));
            }
            return costs;
        }

        // (With room for rounding: a blow of just what a piece costs frees it.)
        static bool Affords(float energy, float cost) => cost <= energy * 1.0001f;

        // The piece a blow at this point lands on: the one the point is in, or whose surface is nearest and no further off
        // than this. -1: it lands on none (it goes through a hole made before).
        int StruckPiece(Vector3 point, float within)
        {
            if (cutting.meshes == null) return -1;
            using var kept = ListPool<(float d, int piece)>.Get(out var near);
            for (int i = 0; i < cutting.meshes.Count; i++)
            {
                if (!held.Holds(i) || !cutting.meshes[i]) continue;
                float d = Mathf.Sqrt(cutting.meshes[i].bounds.SqrDistance(held.PlaceOf(i).inverse.MultiplyPoint3x4(point)));
                if (d <= within) near.Add((d, i));
            }
            near.Sort();
            int struck = -1;
            float best = within;
            foreach (var (d, i) in near)
            {
                // (A piece is never nearer than the box round it.)
                if (struck >= 0 && d > Mathf.Max(0f, best)) break;
                float to = Depth(cutting.meshes[i], held.PlaceOf(i).inverse.MultiplyPoint3x4(point));
                if (to > best || (struck >= 0 && to >= best)) continue;
                best = to;
                struck = i;
            }
            return struck;
        }

        // How far a point is from a mesh's surface, below 0 inside it.
        static float Depth(Mesh mesh, Vector3 p)
        {
            float best = float.MaxValue;
            bool inside = false;
            using (ListPool<Vector3>.Get(out var v))
            using (ListPool<int>.Get(out var t))
            {
                mesh.GetVertices(v);
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    mesh.GetTriangles(t, sub);
                    for (int i = 0; i + 2 < t.Count; i += 3)
                    {
                        Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], normal = Vector3.Cross(b - a, c - a);
                        if (normal.sqrMagnitude < 1e-20f) continue;
                        float d = (Geometry.Closest(p, a, b, c) - p).sqrMagnitude;
                        if (d >= best) continue;
                        best = d;
                        inside = Vector3.Dot(p - a, normal) < 0f;
                    }
                }
            }
            return inside ? -Mathf.Sqrt(best) : Mathf.Sqrt(best);
        }
    }
}
