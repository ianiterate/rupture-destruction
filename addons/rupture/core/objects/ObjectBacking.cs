// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>What an object is fixed to, as plaster is to a wall: which of its pieces still have enough of that behind them.</summary>
    sealed class ObjectBacking
    {
        const float Enough = 0.4f;      // the share of what was behind a piece that has to be left to hold it
        const float Gap = 0.05f;        // m: how far behind it that may lie
        const float Bare = 0.05f;       // a piece with less than this share of it covered had nothing behind it as it was built

        readonly BreakableObject target;
        readonly ObjectSolid solid;
        readonly ObjectCutting cutting;

        // Behind piece i lie those from start[i] up to start[i + 1], each over so many square metres.
        int[] start;
        readonly List<(int piece, float area)> behind = new();
        bool[] bare, stuck;
        // The cuts this is of.
        List<Mesh> own, its;

        /// <summary>Initializes a new instance of the <see cref="ObjectBacking"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectBacking(BreakableObject target)
        {
            this.target = target;
            solid = target.Solid;
            cutting = target.Cutting;
        }

        /// <summary>Whether it is fixed to another.</summary>
        internal bool Any => target.fixedTo && target.fixedTo != target;

        /// <summary>What carries all of it: what it is fixed to, or what that is fixed to, and so on.</summary>
        internal BreakableObject Core
        {
            get
            {
                var core = target;
                // (No wall has more layers. Two that are fixed to each other would go on for ever.)
                for (int i = 0; i < 16 && core.fixedTo; i++) core = core.fixedTo;
                return core;
            }
        }

        /// <summary>Which of its pieces hold on to what is behind them. It is this object's own list, and changes at the next call.</summary>
        internal bool[] Stuck()
        {
            var other = target.fixedTo;
            // (It broke, so it is cut. While it is whole all of it is there, and how it will come apart does not matter.)
            bool whole = !other.IsBroken;
            if (stuck == null || stuck.Length != cutting.meshes.Count) stuck = new bool[cutting.meshes.Count];
            if (whole || other.Held.objects == null)
            {
                System.Array.Fill(stuck, whole);
                return stuck;
            }

            if (own != cutting.meshes || its != other.Cutting.meshes) LookBehind(other);
            for (int i = 0; i < stuck.Length; i++)
            {
                float was = 0f, left = 0f;
                for (int k = start[i]; k < start[i + 1]; k++)
                {
                    was += behind[k].area;
                    if (other.Held.Stands(behind[k].piece)) left += behind[k].area;
                }

                stuck[i] = !bare[i] && left >= was * Enough;
            }

            // What had nothing behind it holds on to those beside it.
            for (int i = 0; i < stuck.Length; i++)
                if (bare[i]) stuck[i] = cutting.neighbours[i].Exists(j => !bare[j] && stuck[j]);
            return stuck;
        }

        void LookBehind(BreakableObject other)
        {
            own = cutting.meshes;
            its = other.Cutting.meshes;
            int n = own.Count;
            start = new int[n + 1];
            bare = new bool[n];
            behind.Clear();
            var all = own[0].bounds;
            foreach (var mesh in own) all.Encapsulate(mesh.bounds);
            // Seen square to it: through its thinnest side.
            int through = Geometry.Thinnest(all.size), a = (through + 1) % 3, b = (through + 2) % 3;
            var near = all;
            near.Expand(Gap * 2f);
            var place = solid.Frame().inverse * other.Solid.Frame();
            var boxes = new List<(Bounds box, int piece)>();
            for (int j = 0; j < its.Count; j++)
            {
                var box = Geometry.Across(its[j].bounds, place);
                if (box.Intersects(near)) boxes.Add((box, j));
            }

            boxes.Sort((x, y) => x.box.min[a].CompareTo(y.box.min[a]));
            // (In that order, so that only those near a piece are looked at: none starts further before it than the widest is wide.)
            var from = new float[boxes.Count];
            float widest = 0f;
            for (int j = 0; j < from.Length; j++)
            {
                from[j] = boxes[j].box.min[a];
                widest = Mathf.Max(widest, boxes[j].box.size[a]);
            }

            for (int i = 0; i < n; i++)
            {
                start[i] = behind.Count;
                var box = own[i].bounds;
                float covered = 0f, end = box.max[a];
                for (int j = FirstFrom(from, box.min[a] - widest); j < from.Length && from[j] < end; j++)
                {
                    var (at, piece) = boxes[j];
                    float area = Mathf.Max(0f, Shared(box, at, a)) * Mathf.Max(0f, Shared(box, at, b));
                    if (area <= 0f) continue;
                    behind.Add((piece, area));
                    covered += area;
                }

                bare[i] = covered < Bare * box.size[a] * box.size[b];
            }

            start[n] = behind.Count;
        }

        // The first in a rising list that is not below a value.
        static int FirstFrom(float[] rising, float value)
        {
            int low = 0, high = rising.Length;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (rising[middle] < value) low = middle + 1; else high = middle;
            }

            return low;
        }

        static float Shared(Bounds one, Bounds other, int axis) => Mathf.Min(one.max[axis], other.max[axis]) - Mathf.Max(one.min[axis], other.min[axis]);
    }
}
