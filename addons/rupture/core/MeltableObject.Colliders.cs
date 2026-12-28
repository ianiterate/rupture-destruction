// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // What a bent object is struck and stood on by: a row of convex blocks along its longest side, in place of the
    // colliders it had.
    public partial class MeltableObject
    {
        const int Blocks = 8;
        const float Again = 0.02f;           // m: they follow once it has gone this far

        readonly List<Mesh> hulls = new();
        readonly List<MeshCollider> blocks = new();
        readonly List<Collider> hidden = new();
        readonly List<List<int>> blockPoints = new();
        float gone;

        void FollowColliders(float moved)
        {
            gone += moved;
            if (blocks.Count > 0 && gone < Again) return;
            gone = 0f;
            if (blockPoints.Count == 0) DivideIntoBlocks();
            if (hidden.Count == 0) HideOwn();
            for (int b = 0; b < blockPoints.Count; b++)
            {
                if (b >= blocks.Count) MakeBlock(b);
                Shape(b, transform.lossyScale);
            }
        }

        // The object's own colliders stay as they were: the blocks take their place.
        void HideOwn()
        {
            foreach (var c in GetComponents<Collider>())
                if (Colliders.IsSolid(c) && !(c is MeshCollider m && blocks.Contains(m))) { c.enabled = false; hidden.Add(c); }
        }

        void Shape(int b, Vector3 scale)
        {
            var lattice = hot.Lattice;
            var points = new Vector3[blockPoints[b].Count];
            // (Where all has melted away there is nothing to strike: such a point goes where one lies that is left.)
            int left = blockPoints[b].FindIndex(lattice.Lives);
            for (int i = 0; i < points.Length; i++)
            {
                int one = blockPoints[b][i];
                Vector3 p = lattice.at[lattice.Lives(one) || left < 0 ? one : blockPoints[b][left]];
                points[i] = new Vector3(p.x / scale.x, p.y / scale.y, p.z / scale.z);
            }
            var hull = hulls[b];
            hull.SetVertices(points);
            hull.RecalculateBounds();
            // (Run out flat, or melted away to a sheet, it has no depth left to make a block of.)
            bool solid = left >= 0 && DepthOf(points, scale) > 0.01f;
            blocks[b].enabled = solid;
            if (!solid) return;
            blocks[b].sharedMesh = null;
            blocks[b].sharedMesh = hull;
        }

        // How far points reach out of the plane they lie in most, m: 0 for points in one plane, line or place, however that lies.
        internal static float DepthOf(Vector3[] points, Vector3 scale)
        {
            Vector3 one = Vector3.Scale(points[0], scale), way = Vector3.zero, up = Vector3.zero;
            float far = 0f;
            foreach (var p in points)
            {
                Vector3 to = Vector3.Scale(p, scale) - one;
                if (to.sqrMagnitude > way.sqrMagnitude) way = to;
            }
            foreach (var p in points)
            {
                Vector3 across = Vector3.Cross(way, Vector3.Scale(p, scale) - one);
                if (across.sqrMagnitude > up.sqrMagnitude) up = across;
            }
            // (All of them on one line: there is no plane.)
            if (up.magnitude < 0.01f * way.magnitude) return 0f;
            up = up.normalized;
            foreach (var p in points) far = Mathf.Max(far, Mathf.Abs(Vector3.Dot(up, Vector3.Scale(p, scale) - one)));
            return far;
        }

        void MakeBlock(int b)
        {
            var hull = MeshSlicer.Part.Arrays.HullMesh($"{name} block", new Vector3[blockPoints[b].Count]);
            hull.MarkDynamic();
            hulls.Add(hull);
            meshes.Use(hull);
            var c = gameObject.AddComponent<MeshCollider>();
            c.cookingOptions = HullBaker.Cooking;
            c.convex = true;
            if (hidden.Count > 0) c.sharedMaterial = hidden[0].sharedMaterial;
            blocks.Add(c);
        }

        // The cells along its longest side, shared out over the blocks. (A hull takes at most 255 points: of more, an even choice.)
        void DivideIntoBlocks()
        {
            int axis = hot.Lattice.Longest, count = Mathf.Min(Blocks, detail);
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < hot.Lattice.Count; i++) { low = Mathf.Min(low, hot.Lattice.start[i][axis]); high = Mathf.Max(high, hot.Lattice.start[i][axis]); }
            var of = new SortedSet<int>[count];
            for (int b = 0; b < count; b++) of[b] = new SortedSet<int>();
            for (int c = 0; c < hot.Lattice.corners.Length; c += 8)
            {
                float middle = 0f;
                for (int k = 0; k < 8; k++) middle += hot.Lattice.start[hot.Lattice.corners[c + k]][axis] / 8f;
                int b = Mathf.Clamp((int)((middle - low) / (high - low) * count), 0, count - 1);
                for (int k = 0; k < 8; k++) of[b].Add(hot.Lattice.corners[c + k]);
            }
            foreach (var those in of)
            {
                if (those.Count < 4) continue;
                var points = new List<int>(those);
                int every = points.Count / 240 + 1;
                blockPoints.Add(every == 1 ? points : points.FindAll(p => p % every == 0));
            }
        }

        void RestoreColliders()
        {
            gone = 0f;
            foreach (var c in blocks) if (c) c.enabled = false;
            if (breakable && breakable.IsBroken) return;
            foreach (var c in hidden) if (c) c.enabled = true;
            hidden.Clear();
        }
    }
}
