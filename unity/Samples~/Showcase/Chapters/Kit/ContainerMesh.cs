using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A steel shipping container: walls and roof of folded sheet between posts and rails, and doors with their bars. It is closed.</summary>
    sealed class ContainerMesh
    {
        const float Post = 0.15f, Rail = 0.13f, Fold = 0.28f, Deep = 0.036f;     // m

        static readonly (float share, float depth)[] folded = { (0f, 0f), (0.3f, 0f), (0.45f, Deep), (0.85f, Deep) };
        static readonly float[] bars = { 0.26f, 0.72f };

        readonly MeshMaker made = new();
        readonly Vector3 half;

        ContainerMesh(Vector3 size) => half = size / 2f;

        /// <summary>Makes one, with the middle of its foot at the origin. Its doors are at +X.</summary>
        /// <param name="size">m.</param>
        internal static Mesh Make(Vector3 size)
        {
            var one = new ContainerMesh(size);
            one.Frame();
            one.Walls();
            one.Doors();
            return one.made.Make("Container");
        }

        void Box(float x, float y, float z, float wide, float high, float deep) => made.Box(new Pose(new Vector3(x, y, z), Quaternion.identity), new Vector3(wide, high, deep));

        void Frame()
        {
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2) Box(x * (half.x - Post / 2f), half.y, z * (half.z - Post / 2f), Post, half.y * 2f, Post);
            for (int side = -1; side <= 1; side += 2)
            {
                float y = half.y + side * (half.y - Rail / 2f);
                for (int end = -1; end <= 1; end += 2)
                {
                    Box(0f, y, end * (half.z - Rail / 2f), 2f * (half.x - Post), Rail, Rail);
                    Box(end * (half.x - Rail / 2f), y, 0f, Rail, Rail, 2f * (half.z - Post));
                }
            }
        }

        // Sheets between the frame, their folds upright; across on the roof.
        void Walls()
        {
            float low = Rail, high = half.y * 2f - Rail, longs = half.x - Post, across = half.z - Post;
            Sheet(new Vector3(-longs, low, 0.03f - half.z), Vector3.right, Vector3.up, 2f * longs, high - low);
            Sheet(new Vector3(longs, low, half.z - 0.03f), Vector3.left, Vector3.up, 2f * longs, high - low);
            Sheet(new Vector3(0.03f - half.x, low, across), Vector3.back, Vector3.up, 2f * across, high - low);
            Sheet(new Vector3(-longs, half.y * 2f - 0.02f, -across), Vector3.right, Vector3.forward, 2f * longs, 2f * across);
            Quad(new Vector3(-longs, 0.02f, across), new Vector3(longs, 0.02f, across), new Vector3(longs, 0.02f, -across), new Vector3(-longs, 0.02f, -across));
        }

        // Two flat doors with four bars, each with its handle.
        void Doors()
        {
            float face = half.x - 0.05f, across = half.z - Post, low = Rail, high = half.y * 2f - Rail;
            for (int side = -1; side <= 1; side += 2)
            {
                Box(face, (low + high) / 2f, side * across / 2f, 0.05f, high - low, across - 0.012f);
                foreach (float at in bars)
                {
                    Box(half.x - 0.005f, half.y, side * across * at, 0.035f, high - low + 0.1f, 0.035f);
                    Box(half.x + 0.015f, half.y * 0.95f, side * (across * at + 0.12f), 0.022f, 0.035f, 0.3f);
                    Box(half.x - 0.01f, low + 0.12f, side * across * at, 0.06f, 0.07f, 0.11f);
                    Box(half.x - 0.01f, high - 0.12f, side * across * at, 0.06f, 0.07f, 0.11f);
                }
            }
        }

        // Folded sheet: flat, in, flat, out. Seen from outside, it goes along to the right.
        void Sheet(Vector3 from, Vector3 along, Vector3 up, float wide, float high)
        {
            var inward = Vector3.Cross(along, up);
            int folds = Mathf.RoundToInt(wide / Fold);
            float fold = wide / folds;
            var line = new List<Vector3>();
            for (int i = 0; i < folds; i++) foreach (var (share, depth) in folded) line.Add(from + along * ((i + share) * fold) + inward * depth);
            line.Add(from + along * wide);
            for (int i = 0; i + 1 < line.Count; i++) Quad(line[i], line[i + 1], line[i + 1] + up * high, line[i] + up * high);
        }

        // Its corners go round against the clock, seen from outside.
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var way = Vector3.Cross(d - a, b - a);
            int first = made.Put(a, way);
            made.Put(b, way);
            made.Put(c, way);
            made.Put(d, way);
            made.Quad(first, first + 3, first + 2, first + 1);
        }
    }
}
