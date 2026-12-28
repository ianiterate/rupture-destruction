// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// How the steel of a baked building is bent: columns and beams bow and twist under more than their load, in the heat and
    /// under heavy blows, and what strikes steel dents it. It stays until the building is put back whole. It is a look and no
    /// more: a bent part carries, weighs and collides as it did.
    /// </summary>
    sealed class PieceBends
    {
        const int Most = 120;               // elements that blows and loads bend in one building
        const int MostDents = 8;            // in one of them
        const int MostAtABlow = 10;         // elements that one blow bends
        const float Slender = 4f;           // as many times as long as it is thick, or it does not bow
        const float HeatBow = 0.075f;       // of its length, just before nothing of its strength is left
        const float LoadBow = 0.055f;       // of its length, just before it gives way under its load
        const float LoadTurn = 11f;         // degrees, then
        const float FromStrain = 0.4f;      // of that, once it carries as much as it can and begins to wear
        const float Shows = 0.25f;          // of the way from what it carries in the whole building to the most it can: from there on it bows
        const float Gives = 1.9f;           // times that, once it has given way and everything above comes down on it
        const float Quick = 2.5f;           // of all that in a second
        const float Fine = 0.0006f;         // of its length: less than that further is not worth bending it anew
        const float Least = 0.004f;         // m: a shallower dent is not seen in a building
        const float Shown = 2.5f;           // times as far as a blow would really bend it: a building is seen from far away
        const float Beyond = 0.6f;          // m: how far round what is struck out steel still feels the blow

        const float Warm = 0.03f;           // of its strength: heat that has taken less does not bend it
        const float Light = 0.05f;          // of the load it can carry: less does not begin to bend it
        const float WeightFalls = 12f;      // times its own mass: what hangs on a falling part and strikes with it
        const float Smallest = 0.05f;       // m: no blow is narrower

        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly PieceHeat heat;

        /// <summary>An element that is bent.</summary>
        internal sealed class Bent
        {
            /// <summary>Which element, and how it is bent, in its own space at real size.</summary>
            public int element;
            /// <summary>How it is bent.</summary>
            public BentShape shape;
            /// <summary>How large its shape is drawn.</summary>
            public Vector3 scale;
            /// <summary>From the building's space to its own at real size, and back.</summary>
            public Matrix4x4 toOwn, toBuilding;
            /// <summary>When it was first bent.</summary>
            public float born;
            /// <summary>The way it sags.</summary>
            public Vector3 sags;
            /// <summary>How far its load bends it (1: as far as it can without giving way), how much of its strength the heat has taken, how far of the first it has come, and how far that is, m.</summary>
            public float load, hot, come, sagged;
        }

        readonly Dictionary<int, Bent> all = new();
        readonly List<(int element, float far)> near = new();
        int[] steel;
        bool[] isSteel;

        /// <summary>Initializes a new instance of the <see cref="PieceBends"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PieceBends(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            heat = building.heat;
        }

        /// <summary>All that is bent, by element.</summary>
        internal IReadOnlyDictionary<int, Bent> All => all;

        // The elements of steel, found once.
        int[] Steel
        {
            get
            {
                if (steel != null) return steel;
                isSteel = new bool[structure.elements.Length];
                var found = new List<int>();
                for (int m = 0; m < isSteel.Length; m++)
                {
                    var shape = structure.shapes[structure.elements[m].shape];
                    if (pieces.MatterOf(m).behaviour != BreakBehaviour.Ductile || !shape.whole || !shape.whole.isReadable) continue;
                    isSteel[m] = true;
                    found.Add(m);
                }

                return steel = found.ToArray();
            }
        }

        bool IsSteel(int m) => Steel.Length > 0 && isSteel[m];

        Bent Bend(int m)
        {
            if (all.TryGetValue(m, out var bent)) return bent;
            var to = structure.elements[m].toStructure;
            Vector3 scale = to.lossyScale;
            bent = new Bent { element = m, scale = scale, born = Time.time, shape = new BentShape(Geometry.Scaled(structure.shapes[structure.elements[m].shape].bounds, scale)) };
            bent.toOwn = Matrix4x4.Scale(scale) * pieces.toShape[m];
            bent.toBuilding = bent.toOwn.inverse;
            // A beam goes down; a column to a side of its own, the same in every run.
            Vector3 way = BuildingPieces.LiesFlat(structure.elements[m].bounds) ? Vector3.down : Quaternion.AngleAxis(m * 137.5f, Vector3.up) * Vector3.right;
            way = bent.toOwn.MultiplyVector(way);
            way[bent.shape.Axis] = 0f;
            bent.sags = way.normalized;
            all[m] = bent;
            return bent;
        }

        bool IsSlender(int m)
        {
            Vector3 size = Geometry.Scaled(structure.shapes[structure.elements[m].shape].bounds, structure.elements[m].toStructure.lossyScale).size;
            int axis = Geometry.Longest(size);
            return size[axis] >= Slender * Mathf.Min(size[(axis + 1) % 3], size[(axis + 2) % 3]);
        }

        // ---- What bends it ----

        /// <summary>Heat has taken some of the strength of what stands.</summary>
        internal void Heated(int m)
        {
            if (!building.showDents) return;
            float gone = 1f - heat.WeakestOf(m);
            if (gone <= Warm || pieces.elementState[m] != ElementStanding || !IsSteel(m) || !IsSlender(m)) return;
            var bent = Bend(m);
            bent.hot = Mathf.Max(bent.hot, gone);
        }

        /// <summary>What a standing part carries now.</summary>
        /// <param name="source">The part.</param>
        /// <param name="now">As a share of the most it can.</param>
        /// <param name="whole">What it carried in the whole building.</param>
        internal void Strained(int source, float now, float whole)
        {
            float from = Mathf.Lerp(whole, 1f, Shows);
            if (now > from) Load(source, FromStrain * Mathf.InverseLerp(from, 1f, now));
        }

        /// <summary>It carries more than it can, and wears.</summary>
        /// <param name="source">The part.</param>
        /// <param name="wear">How far, 0 to 1.</param>
        internal void Worn(int source, float wear) => Load(source, wear < 1f ? Mathf.Lerp(FromStrain, 1f, wear) : Gives);

        void Load(int source, float share)
        {
            int m = pieces.ElementOf(source);
            if (!building.showDents || !IsSteel(m)) return;
            if (!all.TryGetValue(m, out var bent))
            {
                if (all.Count >= Most || share < Light || !IsSlender(m)) return;
                bent = Bend(m);
            }

            bent.load = Mathf.Max(bent.load, share);
        }

        /// <summary>A blow lands on what stands, or on a loose part. What of the steel round it does not break off is bent.</summary>
        /// <param name="point">Where, in the world.</param>
        /// <param name="way">The way it goes, of any length.</param>
        /// <param name="energy">What it brings, J.</param>
        /// <param name="radius">How far round the point it struck, m.</param>
        /// <param name="body">The loose part, or null for what stands.</param>
        internal void Struck(Vector3 point, Vector3 way, float energy, float radius, BakedBody body = null)
        {
            if (!building.showDents || Steel.Length == 0 || energy <= 0f || way == Vector3.zero) return;
            var back = (body ? body.transform : transform).worldToLocalMatrix;
            Vector3 at = back.MultiplyPoint3x4(point);
            float felt = FindNear(at, radius + Beyond, body ? body.id : Standing);
            way = back.MultiplyVector(way).normalized;
            foreach (var (m, far) in near)
            {
                if (!all.ContainsKey(m) && all.Count >= Most) continue;
                float share = Feels(far, radius + Beyond) / Mathf.Max(1f, felt);
                // (What a falling part brings is its own weight and what hangs on it, not that of all the building above.)
                float brings = body ? Mathf.Min(energy * share, WeightFalls * MassOf(m) * way.sqrMagnitude * body.lastVelocity.sqrMagnitude) : energy * share;
                var bent = Bend(m);
                Dent(bent, at, way, Mathf.Max(brings, 0f), radius);
                // (Too light a blow: it takes no place among those that are bent.)
                if (!bent.shape.IsBent && bent.load <= 0f && bent.hot <= 0f) all.Remove(m);
            }
        }

        static float Feels(float far, float reach) => (1f - (far / reach)) * (1f - (far / reach));

        void Dent(Bent bent, Vector3 at, Vector3 way, float energy, float radius)
        {
            var shape = structure.shapes[structure.elements[bent.element].shape];
            var metal = new SteelGives.Metal { box = Geometry.Scaled(shape.bounds, bent.scale), yield = pieces.MatterOf(bent.element).tensile, softer = Shown, least = Least, dents = MostDents };
            metal.section = shape.volume * Mathf.Abs(bent.scale.x * bent.scale.y * bent.scale.z) / Mathf.Max(1e-3f, bent.shape.Length);
            Vector3 own = metal.box.ClosestPoint(bent.toOwn.MultiplyPoint3x4(at));
            SteelGives.Take(bent.shape, new SteelGives.Blow { at = own, way = bent.toOwn.MultiplyVector(way).normalized, energy = energy, radius = Mathf.Max(Smallest, radius) }, metal);
        }

        // The steel nearest to a point, among what goes with something. Returns how much of a blow there it feels in all.
        float FindNear(Vector3 at, float reach, int ride)
        {
            near.Clear();
            foreach (int m in Steel)
            {
                float far = structure.elements[m].bounds.SqrDistance(at);
                if (far < reach * reach && GoesWith(m, ride)) near.Add((m, Mathf.Sqrt(far)));
            }

            // (Always in the same order.)
            near.Sort((x, y) =>
            {
                int nearer = x.far.CompareTo(y.far);
                return nearer != 0 ? nearer : x.element.CompareTo(y.element);
            });
            if (near.Count > MostAtABlow) near.RemoveRange(MostAtABlow, near.Count - MostAtABlow);
            float felt = 0f;
            foreach (var (_, far) in near) felt += Feels(far, reach);
            return felt;
        }

        bool GoesWith(int m, int ride)
        {
            if (pieces.elementState[m] != ElementBroken) return pieces.elementState[m] == ride;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) if (pieces.state[g] == ride) return true;
            return false;
        }

        float MassOf(int m)
        {
            float mass = 0f;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) mass += pieces.mass[g];
            return mass;
        }

        // ---- What comes of it ----

        /// <summary>Every frame: what gives under its load goes a little further.</summary>
        /// <param name="time">How long it has been, s.</param>
        internal void Step(float time)
        {
            foreach (var bent in all.Values)
            {
                if (bent.load <= 0f && bent.hot <= 0f) continue;
                bent.come = Mathf.MoveTowards(bent.come, bent.load, Quick * time);
                float by = Mathf.Max(bent.come * LoadBow, bent.hot * HeatBow) * bent.shape.Length;
                if (by < bent.sagged + (Fine * bent.shape.Length)) continue;
                bent.sagged = by;
                bent.shape.Sag(bent.sags * by, bent.come * (bent.element % 2 == 0 ? LoadTurn : -LoadTurn));
            }
        }

        /// <summary>One of them is gone.</summary>
        internal void Drop(int m) => all.Remove(m);

        /// <summary>Nothing is bent any more.</summary>
        internal void Forget() => all.Clear();
    }
}
