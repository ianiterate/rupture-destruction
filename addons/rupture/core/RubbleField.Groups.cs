// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    // Merged rubble that can be taken out again, a group of parts that lie near each other at a time. A group keeps a collision mesh
    // of its own, and remembers which triangles of its cell's mesh are its: those are blanked where they are, so nothing is built anew.
    public partial class RubbleField
    {
        const int LeastToThin = 2000;       // triangles that have been blanked, before a mesh is made smaller for them
        const float ThinsAfter = 1f;        // s, without another blow on it: not in the very frames in which things break

        /// <summary>Some parts of a batch that lie near each other: they can be taken out of the merged rubble again, together. See <see cref="Batch.Begin"/>.</summary>
        internal sealed class Group
        {
            /// <summary>Whom a blow on it is passed on to.</summary>
            internal IRuptureTarget struck;
            /// <summary>Called when it goes with the rubble it is in: there was too much, or all of it was cleared away.</summary>
            internal Action dropped;
            // What it draws: runs of indices, each in a sub-mesh of its chunk's mesh.
            internal readonly List<(int slot, int start, int count)> drawn = new();
            internal readonly List<(GameObject host, Mesh mesh)> solid = new();
            internal Chunk chunk;       // (none: it is not in the scene, not yet or not any more)
            internal Cell cell;
            internal int order;

            /// <summary>Whether it is in the scene.</summary>
            internal bool IsThere => chunk != null;

            internal void Draws(int slot, int start, int count)
            {
                for (int i = drawn.Count - 1; i >= 0; i--)
                {
                    if (drawn[i].slot != slot) continue;
                    if (drawn[i].start + drawn[i].count != start) break;
                    drawn[i] = (slot, drawn[i].start, drawn[i].count + count);
                    return;
                }

                drawn.Add((slot, start, count));
            }

            // Its chunk's mesh went into a larger one: each sub-mesh into another, so far on.
            internal void Moved((int slot, int by)[] moves)
            {
                for (int i = 0; i < drawn.Count; i++)
                {
                    var (slot, start, count) = drawn[i];
                    drawn[i] = (moves[slot].slot, start + moves[slot].by, count);
                }
            }
        }

        int[] blanks = Array.Empty<int>();
        readonly List<int> numbers = new();

        void Add(Group group, Chunk chunk, Cell cell)
        {
            (group.chunk, group.cell, group.order) = (chunk, cell, order++);
            chunk.groups.Add(group);
        }

        /// <summary>A group goes from the merged rubble, seen and solid alike: what it was merged from is there again.</summary>
        internal static void Release(Group group)
        {
            if (instance) instance.TakeOut(group);
        }

        void TakeOut(Group group)
        {
            var (chunk, cell) = (group.chunk, group.cell);
            if (chunk == null) return;
            using var perf = RupturePerf.Measure("Rubble.TakeOut");
            group.chunk = null;
            foreach (var (host, mesh) in group.solid) { TakeOut(host); Destroy(mesh); }
            chunk.groups.Remove(group);
            if (chunk.groups.Count == 0) Remove(chunk, cell);
            else if (chunk.mesh) Blank(chunk, group);
        }

        // (The triangles stay where they are, with all their corners in one place, one of their own: nothing is drawn of them. The first
        // corner of all would do as well to draw nothing, but Unity's CombineMeshes reads only the corners from the least to the last
        // one that a sub-mesh had when it was made, and crashes over any other.)
        void Blank(Chunk chunk, Group group)
        {
            const MeshUpdateFlags JustThat = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;
            int gone = 0;
            foreach (var (slot, start, count) in group.drawn)
            {
                if (blanks.Length < count) blanks = new int[Mathf.NextPowerOfTwo(count)];
                chunk.mesh.GetTriangles(numbers, slot);
                Array.Fill(blanks, numbers[start], 0, count);
                chunk.mesh.SetIndexBufferData(blanks, 0, (int)chunk.mesh.GetIndexStart(slot) + start, count, JustThat);
                gone += count / 3;
            }

            chunk.triangles -= gone;
            chunk.blank += gone;
            chunk.blankedAt = Time.time;
            triangles -= gone;
        }

        // A mesh with more blank triangles than drawn ones gives way to a smaller one of what is still drawn. Returns whether there was one.
        static bool ThinOut(Cell cell)
        {
            foreach (var chunk in cell.chunks)
            {
                if (chunk.blank < LeastToThin || chunk.blank <= chunk.triangles || Time.time - chunk.blankedAt < ThinsAfter) continue;
                using var perf = RupturePerf.Measure("Rubble.Thin");
                var thin = Thinned(chunk);
                Destroy(chunk.mesh);
                chunk.mesh = chunk.filter.sharedMesh = thin;
                chunk.blank = 0;
                return true;
            }

            return false;
        }

        static Mesh Thinned(Chunk chunk)
        {
            var old = chunk.mesh;
            var (oldPoints, oldNormals, oldTangents, oldUVs) = (old.vertices, old.normals, old.tangents, old.uv);
            var all = new int[old.subMeshCount][];
            for (int s = 0; s < all.Length; s++) all[s] = old.GetTriangles(s);
            var now = new int[oldPoints.Length];        // where each corner is in the new one, from 1 on
            var kept = new List<int>[all.Length];
            for (int s = 0; s < kept.Length; s++) kept[s] = new List<int>();
            points.Clear(); normals.Clear(); tangents.Clear(); uvs.Clear();
            foreach (var group in chunk.groups)
                for (int r = 0; r < group.drawn.Count; r++)
                {
                    var (slot, start, count) = group.drawn[r];
                    group.drawn[r] = (slot, kept[slot].Count, count);
                    for (int i = start; i < start + count; i++)
                    {
                        int corner = all[slot][i];
                        if (now[corner] == 0)
                        {
                            points.Add(oldPoints[corner]); normals.Add(oldNormals[corner]); uvs.Add(oldUVs[corner]);
                            if (oldTangents.Length > 0) tangents.Add(oldTangents[corner]);
                            now[corner] = points.Count;
                        }

                        kept[slot].Add(now[corner] - 1);
                    }
                }

            var thin = NewMesh("Rubble");
            thin.SetVertices(points); thin.SetNormals(normals); thin.SetTangents(tangents); thin.SetUVs(0, uvs);
            thin.subMeshCount = kept.Length;
            for (int s = 0; s < kept.Length; s++) thin.SetTriangles(kept[s], s, false);
            thin.RecalculateBounds();
            return thin;
        }
    }
}
