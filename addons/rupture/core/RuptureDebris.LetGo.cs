// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Crumbs that lie on rubble which moves again.
    public partial class RuptureDebris
    {
        const float LiesNear = 0.3f;            // m, from the box round what moves
        const float ColumnSide = 0.5f;          // m
        const int MostColumns = 128 * 128;      // (over a wider place they are broader)

        // The space round what moves, as columns on the ground plan, each from its lowest box to its highest: thousands of
        // crumbs are asked for hundreds of boxes, and need one look each.
        static float[] columnFrom = Array.Empty<float>(), columnTo = Array.Empty<float>();
        static float columnSide;
        static int columnsAlong, columnsAcross;

        /// <summary>What it lay on has gone: every piece that rests in or just over one of these boxes, in the world, falls on.</summary>
        internal static void LetGo(List<Bounds> boxes)
        {
            if (!instance || instance.alive == 0 || boxes.Count == 0) return;
            var round = boxes[0];
            foreach (var box in boxes) round.Encapsulate(box);
            round.Expand(2f * LiesNear);
            LayColumns(round);
            foreach (var box in boxes) Fill(round.min, box);
            instance.LetGoIn(round);
        }

        static void LayColumns(Bounds round)
        {
            columnSide = Mathf.Max(ColumnSide, Mathf.Sqrt(round.size.x * round.size.z / MostColumns));
            columnsAlong = (int)(round.size.x / columnSide) + 1;
            columnsAcross = (int)(round.size.z / columnSide) + 1;
            int all = columnsAlong * columnsAcross;
            if (columnFrom.Length < all) { columnFrom = new float[all]; columnTo = new float[all]; }
            Array.Fill(columnFrom, float.PositiveInfinity, 0, all);
            Array.Fill(columnTo, float.NegativeInfinity, 0, all);
        }

        static void Fill(Vector3 corner, Bounds box)
        {
            box.Expand(2f * LiesNear);
            Vector3 from = box.min - corner, to = box.max - corner;
            int x1 = Mathf.Min((int)(to.x / columnSide), columnsAlong - 1), z1 = Mathf.Min((int)(to.z / columnSide), columnsAcross - 1);
            for (int z = Mathf.Max(0, (int)(from.z / columnSide)); z <= z1; z++)
            {
                for (int x = Mathf.Max(0, (int)(from.x / columnSide)); x <= x1; x++)
                {
                    int column = z * columnsAlong + x;
                    columnFrom[column] = Mathf.Min(columnFrom[column], box.min.y);
                    columnTo[column] = Mathf.Max(columnTo[column], box.max.y);
                }
            }
        }

        void LetGoIn(Bounds round)
        {
            Vector3 corner = round.min;
            for (int i = tail, c = 0; c < alive; c++, i = (i + 1) % state.Length)
            {
                if (state[i] != Resting) continue;
                Vector3 p = position[i];
                if (!round.Contains(p)) continue;
                int column = (int)((p.z - corner.z) / columnSide) * columnsAlong + (int)((p.x - corner.x) / columnSide);
                if (p.y < columnFrom[column] || p.y > columnTo[column]) continue;
                state[i] = Flying;
                groundY[i] = p.y - 2f;      // (near enough to look for the ground under it before it is there)
                groundAt[i] = new Vector2(float.NaN, float.NaN);
            }
        }
    }
}
