// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Buffers;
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
        /// What of a blow counts for it when it is fixed to something: a coat is thin, and by itself so much of it would come off for
        /// the energy that breaks a wall. It loses about as wide a patch as the hole that same energy makes in what carries it.
        /// </summary>
        /// <param name="energy">The blow's energy, J.</param>
        internal float OfCoat(float energy)
        {
            var core = target.Backing.Core;
            if (core == target || !target.holdTogether) return energy;
            float wide = Mathf.Max(LeastPatch, HoleIn(ThicknessOf(core), energy, core.Costs.ShatterEnergy) * Wider);
            return Mathf.Min(energy, EnergyFor(wide, ThicknessOf(target), ShatterEnergy));
        }

        const float LeastPatch = 0.1f, Wider = 1.15f;       // m; and how much wider the patch is than the hole

        static float ThicknessOf(BreakableObject one)
        {
            var size = Geometry.Scaled(one.Solid.Source.bounds, one.transform.lossyScale).size;
            return Mathf.Max(1e-3f, size[Geometry.Thinnest(size)]);
        }

        /// <summary>
        /// How far the hole reaches that a blow makes in a wall, m: what is inside the ball that much energy could break costs its volume, and
        /// further out the more the further (see <see cref="Of"/>), so that through a thin wall it reaches further than that ball.
        /// </summary>
        /// <param name="thick">How thick the wall is, m.</param>
        /// <param name="energy">The blow's energy, J.</param>
        /// <param name="perM3">What a cubic metre of it costs, J.</param>
        internal static float HoleIn(float thick, float energy, float perM3)
        {
            float r = RadiusFor(energy, perM3), r2 = r * r;
            float four = ((8f / 3f * r * r2 / thick) - r2) * r2;
            return Mathf.Max(r, Mathf.Sqrt(Mathf.Sqrt(Mathf.Max(0f, four))));
        }

        /// <summary>The other way round: the energy of the blow that makes a hole that wide, J.</summary>
        /// <param name="reach">How far the hole reaches from its middle, m.</param>
        /// <param name="thick">How thick the wall is, m.</param>
        /// <param name="perM3">What a cubic metre of it costs, J.</param>
        internal static float EnergyFor(float reach, float thick, float perM3)
        {
            // (Each round comes nearer, and after these it is within a hundredth.)
            float four = reach * reach * reach * reach, r = reach;
            for (int i = 0; i < 12; i++) r = Mathf.Min(reach, Mathf.Pow(3f / 8f * thick * ((r * r * r * r) + four), 0.2f));
            return perM3 * 4f / 3f * Mathf.PI * r * r * r;
        }

        /// <summary>
        /// Whether a first blow of this energy breaks it: all of its break energy for one that shatters whole, and enough to free a
        /// piece for one that holds together.
        /// </summary>
        internal bool Enough(Vector3 point, float energy)
        {
            if (OnlyGives) return false;
            if (!target.holdTogether || target.HasBrokenVersion) return energy >= target.BreakEnergy;
            if (cutting.arrays == null || cutting.arrays.Count == 0) return energy >= target.BreakEnergy / pattern.PiecesToCome;
            if (!MayFree(point, energy)) return false;
            foreach (var (cost, _, _) in Of(point, energy, out _)) if (Affords(energy, cost)) return true;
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
        /// <para>Of bricks that rest on each other (see <see cref="BreakableObject.looseBricksFall"/>) the nearest come first: one hole, and
        /// not the half bricks out of the whole wall.</para>
        /// </summary>
        internal List<int> FreedBy(Vector3 point, float energy) => MayFree(point, energy) ? Weighed(point, energy) : new List<int>();

        /// <summary>The same, with every piece weighed.</summary>
        internal List<int> Weighed(Vector3 point, float energy)
        {
            var costs = Of(point, energy, out int struck);
            if (target.OfRestingBricks) costs.Sort((x, y) => x.away.CompareTo(y.away));
            else costs.Sort((x, y) => x.cost.CompareTo(y.cost));
            int first = costs.FindIndex(c => c.piece == struck);
            if (first > 0 && Affords(energy, costs[first].cost))
            {
                costs.Insert(0, costs[first]);
                costs.RemoveAt(first + 1);
            }

            var freed = new List<int>();
            float left = energy;
            foreach (var (cost, _, piece) in costs)
            {
                if (!Affords(left, cost)) break;
                left = Mathf.Max(0f, left - cost);
                freed.Add(piece);
            }

            return freed;
        }

        /// <summary>
        /// Whether a blow could free any piece at all. Where rubble meets what stands there are hundreds of blows in one step that cannot, and
        /// working out all that each of them costs would take most of a frame. (It may say yes where there is none: only the costs themselves tell.)
        /// </summary>
        internal bool MayFree(Vector3 point, float energy)
        {
            float perM3 = ShatterEnergy, reach = Mathf.Max(0.05f, RadiusFor(energy, perM3));
            for (int i = 0; i < cutting.arrays.Count; i++)
            {
                float least = perM3 * cutting.arrays[i].volume;
                if (!Affords(energy, least) || !held.Holds(i)) continue;
                if (!cutting.meshes[i]) return true;
                var place = held.PlaceOf(i);
                float d = Vector3.Distance(place.MultiplyPoint3x4(cutting.arrays[i].Centre), point);
                // (The one it lands on costs least, and that is one whose box is within reach.)
                if (Affords(energy, least * Mathf.Max(1f, d * d / (reach * reach)))) return true;
                if (d <= FurthestFrom(i, place, reach)) return true;
            }

            return false;
        }

        // How far its middle can be from a point that is no further than this from the box round the piece.
        float FurthestFrom(int i, Matrix4x4 place, float within)
        {
            Vector3 size = place.lossyScale;
            return (within + cutting.meshes[i].bounds.size.magnitude) * Mathf.Max(1f, Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
        }

        // What each piece that still holds costs a blow. The one it lands on costs its own volume and no more; any other
        // costs its volume inside the ball that much energy could break, and more the further outside it lies.
        // (away: how far it is, in reaches of that ball.)
        List<(float cost, float away, int piece)> Of(Vector3 point, float energy, out int struck)
        {
            float perM3 = ShatterEnergy, reach = Mathf.Max(0.05f, RadiusFor(energy, perM3));
            var places = ArrayPool<Matrix4x4>.Shared.Rent(cutting.arrays.Count);
            for (int i = 0; i < cutting.arrays.Count; i++) if (held.Holds(i)) places[i] = held.PlaceOf(i);
            struck = StruckPiece(point, reach, places);
            var costs = new List<(float cost, float away, int piece)>();
            for (int i = 0; i < cutting.arrays.Count; i++)
            {
                if (!held.Holds(i)) continue;
                float d = i == struck ? 0f : Vector3.Distance(places[i].MultiplyPoint3x4(cutting.arrays[i].Centre), point) / reach;
                costs.Add((perM3 * cutting.arrays[i].volume * Mathf.Max(1f, d * d), d, i));
            }

            ArrayPool<Matrix4x4>.Shared.Return(places);
            return costs;
        }

        // (With room for rounding: a blow of just what a piece costs frees it.)
        static bool Affords(float energy, float cost) => cost <= energy * 1.0001f;

        // The piece a blow at this point lands on: the one the point is in, or whose surface is nearest and no further off
        // than this. -1: it lands on none (it goes through a hole made before).
        // (places: where each that holds is, when that is known already.)
        int StruckPiece(Vector3 point, float within, Matrix4x4[] places = null)
        {
            if (cutting.meshes == null) return -1;
            using var kept = ListPool<(float d, int piece)>.Get(out var near);
            for (int i = 0; i < cutting.meshes.Count; i++)
            {
                if (!held.Holds(i) || !cutting.meshes[i]) continue;
                var place = places != null ? places[i] : held.PlaceOf(i);
                if (Vector3.Distance(place.MultiplyPoint3x4(cutting.arrays[i].Centre), point) > FurthestFrom(i, place, within)) continue;
                float d = Mathf.Sqrt(cutting.meshes[i].bounds.SqrDistance(place.inverse.MultiplyPoint3x4(point)));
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
