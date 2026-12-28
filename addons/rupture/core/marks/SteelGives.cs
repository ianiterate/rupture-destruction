// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>How far metal gives under a blow. Numbers for a game: right for a plate and a beam, near enough for the rest.</summary>
    static class SteelGives
    {
        const float Skin = 0.012f;          // m: most of what is made of metal is hollow, with sides about this thick at most
        const float LongestBow = 0.12f;     // of its length
        const float MostTwist = 25f;        // degrees, from one blow
        const float Slender = 5f;           // as many times as long as it is thick, or a blow does not bend it
        const float IntoBow = 0.6f;         // of the energy, when it does
        const float Weakest = 1e6f;         // Pa: nothing is taken to be softer
        const float Thinnest = 0.0008f;     // m, of a sheet
        const float Hinge = 0.33f;          // of its section times its depth: what turns, where a beam folds
        const float WideAsDeep = 3.2f;      // a dent reaches at least as many times as far as it is deep...
        const float RoundWhatStruck = 2.4f; // ...and as many times as far as what struck sinks in

        /// <summary>A blow that metal takes without breaking, in the space of what it lands on, at real size.</summary>
        internal struct Blow
        {
            /// <summary>Where it lands, and the way it goes (of length 1).</summary>
            public Vector3 at, way;

            /// <summary>What it brings (J), and how large what brings it is (m).</summary>
            public float energy, radius;
        }

        /// <summary>What a blow lands on.</summary>
        internal struct Metal
        {
            /// <summary>Its bounds at real size.</summary>
            public Bounds box;

            /// <summary>Its cross-section (m2), its strength (Pa), and how much deeper than usual it is dented.</summary>
            public float section, yield, softer;

            /// <summary>A dent or a bow that is not deeper than this is not worth it, m.</summary>
            public float least;

            /// <summary>How many dents it may have.</summary>
            public int dents;
        }

        /// <summary>Bends a thing as a blow would.</summary>
        /// <param name="shape">The thing.</param>
        /// <param name="blow">The blow.</param>
        /// <param name="metal">What the thing is made of.</param>
        internal static void Take(BentShape shape, Blow blow, Metal metal)
        {
            Vector3 size = metal.box.size;
            int u = (shape.Axis + 1) % 3, v = (shape.Axis + 2) % 3;
            float thick = Mathf.Min(size[u], size[v]), energy = blow.energy;
            // (A sheet is long and thin too, but not a beam: it is as wide as it is long.)
            if (shape.Length > Slender * Mathf.Max(size[u], size[v]))
            {
                Vector3 across = blow.way;
                across[shape.Axis] = 0f;
                float square = across.magnitude, deep = Mathf.Max(thick, (Mathf.Abs(across[u]) * size[u]) + (Mathf.Abs(across[v]) * size[v]));
                float bow = metal.softer * Bow(energy * IntoBow * square * square, shape.Length, metal.section, deep, metal.yield);
                Vector3 aside = blow.at - shape.Middle;
                if (bow > metal.least) shape.Bow(across.normalized * bow, Twist(bow, Vector3.Cross(aside, across.normalized)[shape.Axis], deep), blow.at, LongestBow * shape.Length);
                energy *= 1f - (IntoBow * square * square);
            }

            // (No deeper than a third of its second side: a small thing is thrown, not turned inside out.)
            float middle = size.x + size.y + size.z - Mathf.Max(size.x, size.y, size.z) - Mathf.Min(size.x, size.y, size.z);
            float depth = Mathf.Min(middle / 3f, metal.softer * Depth(energy, size, metal.yield));
            if (depth > metal.least) shape.Push(blow.at, blow.way * depth, Reach(depth, blow.radius), metal.dents);
        }

        // How deep a blow dents it, m: as far as pushing a plate in spends its energy.
        static float Depth(float energy, Vector3 size, float yield)
        {
            float thick = Mathf.Clamp(Mathf.Min(size.x, size.y, size.z), Thinnest, Skin);
            return Mathf.Sqrt(Mathf.Max(0f, energy) / (Mathf.PI * Mathf.Max(Weakest, yield) * thick));
        }

        // How far round it a dent of this depth reaches, m, when what made it is this large.
        static float Reach(float depth, float radius) => Mathf.Max(WideAsDeep * depth, RoundWhatStruck * Mathf.Sqrt(2f * Mathf.Max(0.01f, radius) * depth));

        // How far a blow across a beam bends it, m: until the hinge in its middle has spent the energy.
        static float Bow(float energy, float length, float section, float deep, float yield)
        {
            float hinge = Mathf.Max(1f, Hinge * section * deep * Mathf.Max(Weakest, yield));
            return Mathf.Min(LongestBow * length, energy * length / (8f * hinge));
        }

        // How far that twists it, degrees, when it was struck so far beside its middle line.
        static float Twist(float bow, float aside, float deep) => Mathf.Clamp(bow * aside / Mathf.Max(1e-4f, deep * deep) * Mathf.Rad2Deg * 0.5f, -MostTwist, MostTwist);
    }
}
