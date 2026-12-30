// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>What of a baked building flies only as visual debris: pieces that get no body, and the small stuff that makes a blow look heavy.</summary>
    sealed class BuildingDebris
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;

        /// <summary>Lumps thrown from one place.</summary>
        internal struct Handful
        {
            public Vector3 point, velocity;
            public int count;
            public Material material;
            public Material topping;    // of what sat on the piece they come from, if anything did: a third of them are of this
            public DebrisShape shape;
            public Vector2 size;        // m, the least and the most
            public float longest;       // m, of that piece: made larger (chunkSize), they stay shorter than it. 0: it does not matter
            public float spread;        // m/s, each its own way
            public float scatter;       // m, about the point
            public float? ground;       // how high it is there, m; null: it is looked for
        }

        // While many pieces come loose in one go, one look for the ground serves them all (each looks again for
        // itself as it lands); otherwise every piece has its own.
        bool manyLoose;
        float? sharedGround;
        float lastFreed;                    // kg, by the last Free
        float chunksOwed, colouredOwed;     // what rounding left over, so a small share of many small handfuls still adds up

        /// <summary>Initializes a new instance of the <see cref="BuildingDebris"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingDebris(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            bodies = building.bodies;
        }

        /// <summary>So much comes loose in one go now that each piece goes on as a lump or two (many), or as it usually does.</summary>
        internal void BeginBreak(bool many)
        {
            manyLoose = many;
            sharedGround = null;
        }

        /// <summary>That was all of it. mass: kg.</summary>
        internal void EndBreak(float mass)
        {
            manyLoose = false;
            lastFreed = mass;
        }

        /// <summary>Nothing is coming loose, and nothing is owed.</summary>
        internal void Forget()
        {
            BeginBreak(false);
            lastFreed = chunksOwed = colouredOwed = 0f;
        }

        float? GroundAt(Vector3 at)
        {
            if (!manyLoose) return null;
            return sharedGround ??= RuptureDebris.GroundAt(at);
        }

        /// <summary>
        /// Rubble is thrown, not launched: nothing but a blast sends it up fast, and nothing sends it out of sight. What a striker
        /// knocks out goes on with it, never faster than it (`struckAt`, its speed).
        /// </summary>
        internal static Vector3 Tame(Vector3 v, bool blast, float struckAt = 0f)
        {
            if (struckAt > 0f) return Vector3.ClampMagnitude(v, struckAt);
            if (blast) return Vector3.ClampMagnitude(v, 22f);
            // What crumbles off a building drops: it keeps a little of the sideways speed it had and none going up.
            float flat = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            float k = flat > 5f ? 5f / flat : 1f;
            return new Vector3(v.x * k, Mathf.Clamp(v.y, -14f, 1.5f), v.z * k);
        }

        // What flies off or ends in the rubble is drawn in the structure's own materials: it may outlive the building.
        Material SurfaceOf(BakedShape shape) => structure.materials[shape.surface] ? structure.materials[shape.surface] : structure.materials[shape.inside];

        Material InsideOf(BakedShape shape) => structure.materials[shape.inside] ? structure.materials[shape.inside] : structure.materials[shape.surface];

        /// <summary>Glass shows its face, all else its broken inside.</summary>
        internal Material RubbleOf(BakedShape shape) => pieces.matter[shape.physical].behaviour == BreakBehaviour.Glass ? SurfaceOf(shape) : InsideOf(shape);

        /// <summary>All the building's visual debris is thrown here, where chunkSize and chunkAmount apply.</summary>
        internal void Throw(Handful lumps)
        {
            float share = building.chunkAmount;
            if (lumps.shape == DebrisShape.Chunk && !Mathf.Approximately(building.chunkSize, 1f))
            {
                float scale = Mathf.Max(0.05f, building.chunkSize);
                share /= Mathf.Max(1f, scale * scale);
                // (Never longer than the piece it came from, unless it always was.)
                float longest = lumps.longest > 0f ? lumps.longest : float.MaxValue;
                Vector2 size = lumps.size;
                lumps.size = new Vector2(Mathf.Min(size.x * scale, Mathf.Max(size.x, longest * 0.6f)), Mathf.Min(size.y * scale, Mathf.Max(size.y, longest)));
            }

            if (!Mathf.Approximately(share, 1f)) lumps.count = Whole(ref chunksOwed, lumps.count * share);
            // The look for the ground is made even when nothing is thrown: a ray through the scene has the physics take in
            // what has just changed, so without it the building would come down another way for having other chunks.
            if (lumps.count <= 0)
            {
                if (lumps.ground == null) RuptureDebris.GroundAt(lumps.point);
                return;
            }

            // A third of them in the colour of what sat on the piece; a lone one every third time.
            int coloured = lumps.topping ? Mathf.Min(lumps.count, Whole(ref colouredOwed, lumps.count / 3f)) : 0;
            Burst(lumps, lumps.count - coloured, lumps.material);
            Burst(lumps, coloured, lumps.topping);
        }

        // How many whole ones there are now, with what was left over before. What is left over now goes to the next.
        static int Whole(ref float owed, float more)
        {
            owed += more;
            int whole = Mathf.FloorToInt(owed);
            owed -= whole;
            return whole;
        }

        void Burst(Handful lumps, int count, Material material)
        {
            if (count > 0) RuptureDebris.Burst(lumps.point, lumps.velocity, count, material, lumps.shape, lumps.spread, lumps.size, lumps.scatter, lumps.ground ?? float.NaN, building.leaving.OfChunks);
        }

        /// <summary>A piece that gets no body flies as visual debris of its own size. was: the body it rode, if it did.</summary>
        internal void AsDebris(int g, int was, Vector3 velocity, Vector3 point, Loosening how = default)
        {
            using var perf = RupturePerf.Measure("Baked.AsDebris");
            var mod = structure.elements[pieces.elementOf[g]];
            var shape = structure.shapes[mod.shape];
            var box = Geometry.Across(pieces.BoundsOf(g), mod.toStructure);
            float reach = Mathf.Max(box.extents.x, box.extents.y, box.extents.z);
            Vector3 at = (was >= 0 ? bodies.all[was].transform : transform).TransformPoint(box.center);
            Vector3 moves = was >= 0 ? bodies.all[was].rb.GetPointVelocity(at) * 0.6f + velocity * 0.4f : velocity;
            Handful lumps;
            if (pieces.matter[shape.physical].behaviour == BreakBehaviour.Glass) lumps = Shards(shape, reach, Tame(moves * 0.8f, false, how.fastest));
            else
            {
                float outward = how.scattered ? Mathf.Min(3f, 1f + velocity.magnitude * 0.2f) : how.outward * 1.3f;
                Vector3 thrown = Tame(moves + (at - point).normalized * outward, !how.scattered && how.outward > 3f, how.fastest);
                lumps = pieces.matter[shape.physical].debris == DebrisShape.Brick ? Bricks(g, shape, reach, thrown) : Crumbs(g, shape, reach, thrown);
            }

            lumps.point = at;
            lumps.topping = pieces.IsSmaller(g) ? null : ChipsOf(mod.decoration, g - mod.firstPiece);
            lumps.ground = GroundAt(at);
            Throw(lumps);
        }

        /// <summary>A bit that was sawn off and hangs on nothing drops as lumps of its size. was: the body it rode, if it did. mass: kg.</summary>
        internal void Crumbles(SawnBit bit, int was, float mass)
        {
            var shape = structure.shapes[structure.elements[bit.element].shape];
            float reach = Mathf.Max(bit.bounds.extents.x, bit.bounds.extents.y, bit.bounds.extents.z);
            Vector3 at = (was >= 0 ? bodies.all[was].transform : transform).TransformPoint(bit.bounds.center);
            bool bricks = pieces.matter[shape.physical].debris == DebrisShape.Brick;
            Throw(new Handful
            {
                point = at, velocity = Vector3.down, count = Mathf.Clamp(Mathf.RoundToInt(mass / (bricks ? 12f : 45f)), 1, 6),
                material = bricks ? SurfaceOf(shape) : InsideOf(shape), shape = pieces.matter[shape.physical].debris, longest = reach * 2f,
                size = bricks ? new Vector2(0.2f, 0.24f) : new Vector2(0.12f, Mathf.Clamp(reach * 0.8f, 0.2f, 0.6f)),
                spread = 0.5f, scatter = reach * 0.5f, ground = GroundAt(at)
            });
        }

        // Glass does not travel as a pane: it goes to shards where it was, and they drop.
        // (A whole pane goes to as many of them when a great many pieces come loose at once: there are few panes in a
        // building, and a window that went to two was not seen to break.)
        Handful Shards(BakedShape shape, float pane, Vector3 velocity) => new()
        {
            velocity = velocity, count = Mathf.Clamp(Mathf.RoundToInt(pane * pane * 16f), manyLoose ? 2 : 3, 8),
            material = SurfaceOf(shape), shape = DebrisShape.Shard, size = new Vector2(0.1f, Mathf.Clamp(pane, 0.2f, 0.5f)),
            spread = 0.8f, scatter = pane * 0.7f
        };

        // A lump of brickwork comes apart into loose bricks, each its own size and its own way up. (Drawn as
        // one brick the size of the lump, all of them lying alike, it landed as flat stacks.)
        // (Loose bricks show their faces, so they take the wall's own material, not the one of its broken inside.)
        Handful Bricks(int g, BakedShape shape, float reach, Vector3 velocity) => new()
        {
            velocity = velocity, count = manyLoose ? 2 + (g & 1) : Mathf.Clamp(Mathf.RoundToInt(pieces.mass[g] / 12f), 3, 9),
            material = SurfaceOf(shape), shape = DebrisShape.Brick, size = new Vector2(0.2f, 0.24f),
            spread = 1.2f, scatter = reach * 0.6f
        };

        // Concrete and the like crumble: a piece goes on as a few rough lumps, each on its own way
        // (not as its own cut shape, and never many of them moving as one sheet).
        // (When a great many come loose at once, each goes on as one or two bigger lumps: nothing just vanishes.)
        Handful Crumbs(int g, BakedShape shape, float reach, Vector3 velocity) => new()
        {
            velocity = velocity, count = manyLoose ? 1 + (g & 1) : Mathf.Clamp(Mathf.RoundToInt(pieces.mass[g] / 45f), 2, 6),
            material = InsideOf(shape), shape = pieces.matter[shape.physical].debris, longest = reach * 2f,
            size = new Vector2(manyLoose ? 0.25f : 0.12f, Mathf.Clamp(reach * 0.8f, manyLoose ? 0.35f : 0.2f, 0.6f)),
            spread = 1.1f, scatter = reach * 0.6f
        };

        /// <summary>
        /// The small stuff that makes a blow look heavy: thrown from its point every time. freed: the mass that came loose with it,
        /// kg (what the last Free returned unless said otherwise). fastest: the striker's speed when one struck, m/s; its chips go
        /// as fast as the pieces.
        /// </summary>
        internal void Crunch(Vector3 point, Vector3 velocity, int element, int count, float freed = -1f, float fastest = 0f)
        {
            if (freed < 0f) freed = lastFreed;
            var shape = structure.shapes[structure.elements[element].shape];
            // Told to whoever listens (dust, sound, score): where, how hard, what material, how much.
            var physical = pieces.matter[shape.physical];
            float volume = freed / Mathf.Max(1f, physical.density);
            RuptureEvents.RaiseFractured(point, 0.5f * freed * velocity.sqrMagnitude, physical, Mathf.Max(volume, 0.05f));
            if (count <= 0) return;
            Throw(new Handful
            {
                point = point, velocity = Tame(fastest > 0f ? velocity : velocity * 0.5f, false, fastest), count = count,
                material = InsideOf(shape), shape = physical.debris, size = new Vector2(0.12f, 0.4f),
                spread = Mathf.Min(3.5f, 1.5f + velocity.magnitude * 0.15f), scatter = 0.4f
            });
        }

        // A material some of a piece's chips take, so its colour does not vanish with it. Null: it has no decoration.
        Material ChipsOf(int number, int piece)
        {
            var decoration = DecorationOf(number);
            if (decoration == null) return null;
            int first = decoration.firstPart[piece], count = decoration.firstPart[piece + 1] - first;
            return count > 0 ? structure.materials[decoration.partMaterials[first + piece % count]] : null;
        }

        /// <summary>A decoration by its number, which every element has (0: none, and null).</summary>
        internal BakedDecoration DecorationOf(int number) => number > 0 ? structure.decorations[number - 1] : null;
    }
}
