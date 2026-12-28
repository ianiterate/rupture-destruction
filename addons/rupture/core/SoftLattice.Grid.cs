// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using static Rupture.NativeRoom;

namespace Rupture
{
    // How it is laid round a mesh.
    internal sealed partial class SoftLattice
    {
        // Which cells have something of the mesh in them: those its surface goes through, and those it goes round.
        bool[] Fill(Vector3[] vertices, int[] triangles)
        {
            var full = Around(Skin(vertices, triangles));
            for (int i = 0; i < full.Length; i++) full[i] = !full[i];
            return full;
        }

        // Which cells the mesh's surface goes through.
        bool[] Skin(Vector3[] vertices, int[] triangles)
        {
            var skin = new bool[size.x * size.y * size.z];
            float step = Mathf.Min(Cell.x, Cell.y, Cell.z) * 0.5f;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 a = vertices[triangles[t]], ab = vertices[triangles[t + 1]] - a, ac = vertices[triangles[t + 2]] - a;
                int parts = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(ab.magnitude, ac.magnitude, (ab - ac).magnitude) / step), 1, 256);
                for (int i = 0; i <= parts; i++)
                    for (int j = 0; j <= parts - i; j++) skin[Place(a + ab * (i / (float)parts) + ac * (j / (float)parts))] = true;
            }

            return skin;
        }

        // Which cells can be reached from the rim of the grid without going through the skin.
        bool[] Around(bool[] skin)
        {
            var outside = new bool[skin.Length];
            var queue = new Queue<int>();
            for (int i = 0; i < skin.Length; i++) if (OnRim(CellOf(i))) Reach(i);
            while (queue.Count > 0)
            {
                var c = CellOf(queue.Dequeue());
                for (int k = 0; k < 6; k++)
                {
                    var o = c;
                    o[k / 2] += (k & 1) * 2 - 1;
                    if (o[k / 2] >= 0 && o[k / 2] < size[k / 2]) Reach(IndexOf(o));
                }
            }

            return outside;

            void Reach(int i)
            {
                if (skin[i] || outside[i]) return;
                outside[i] = true;
                queue.Enqueue(i);
            }
        }

        bool OnRim(Vector3Int c) => c.x == 0 || c.y == 0 || c.z == 0 || c.x == size.x - 1 || c.y == size.y - 1 || c.z == size.z - 1;

        void Points(bool[] full)
        {
            var points = new List<Vector3>(); var eights = new List<int>();
            var number = new Dictionary<Vector3Int, int>();
            cellAt = new int[full.Length];
            int cells = 0;
            for (int i = 0; i < full.Length; i++)
            {
                cellAt[i] = full[i] ? cells++ : -1;
                if (!full[i]) continue;
                var c = CellOf(i);
                for (int k = 0; k < 8; k++)
                {
                    var corner = c + new Vector3Int(k & 1, (k >> 1) & 1, k >> 2);
                    if (!number.TryGetValue(corner, out int p))
                    {
                        number[corner] = p = points.Count;
                        points.Add(low + Vector3.Scale(corner, Cell));
                    }
                    eights.Add(p);
                }
            }
            Count = points.Count;
            at = new NativeArray<Vector3>(points.ToArray(), Allocator.Persistent);
            start = new NativeArray<Vector3>(at, Allocator.Persistent);
            corners = new NativeArray<int>(eights.ToArray(), Allocator.Persistent);
            left = Room<float>(cells);
            heat = Room<float>(Count); held = Room<byte>(Count); outcome = Room<float>(3);
            floorAt = Room<Vector3>(Count); floorUp = Room<Vector3>(Count); floors = Room<byte>(Count);
            for (int i = 0; i < Count; i++) heat[i] = HeatLimits.Cold;
        }

        void Weigh(float weight)
        {
            mass = Room<float>(Count);
            Mass = Mathf.Max(0.01f, weight);
        }

        // Every point with those it shares a cell with, itself first.
        void Join()
        {
            var beside = Beside();
            var first = new int[Count + 1]; var member = new List<int>(); var shared = new List<int>();
            for (int i = 0; i < Count; i++)
            {
                first[i] = member.Count;
                Add(i, null);
                foreach (var (o, cells) in beside[i]) Add(o, cells);
            }
            first[Count] = member.Count;
            job = new SoftJob
            {
                first = new NativeArray<int>(first, Allocator.Persistent), member = new NativeArray<int>(member.ToArray(), Allocator.Persistent),
                rest = Room<Vector3>(member.Count), length = Room<float>(member.Count), turn = Room<Quaternion>(Count),
                shared = new NativeArray<int>(shared.ToArray(), Allocator.Persistent), joined = Room<byte>(member.Count), corners = corners, left = left, each = Mass / corners.Length,
                at = at, start = start, heat = heat, held = held, mass = mass, floorAt = floorAt, floorUp = floorUp, floors = floors, outcome = outcome,
                next = Room<Vector3>(Count), goal = Room<Vector3>(Count), goals = Room<int>(Count), speed = Room<Vector3>(Count), soft = Room<float>(Count), warmer = Room<float>(Count),
                block = Room<int>(Count), blockRest = Room<Vector3>(Count), queue = Room<int>(Count), blocks = Room<SoftBlock>(Count), state = Room<int>(3),
                part = Room<int>(Count), parts = Room<SoftPart>(Count), before = Room<Vector3>(Count), shape = Room<Vector3>(Count), lies = Room<Quaternion>(Count),
            };
            SetBack();

            void Add(int point, List<int> cells)
            {
                member.Add(point);
                for (int s = 0; s < SoftJob.Shared; s++) shared.Add(cells != null && s < cells.Count ? cells[s] : -1);
            }
        }

        // For every point those it shares a cell with, and which cells.
        SortedDictionary<int, List<int>>[] Beside()
        {
            var beside = new SortedDictionary<int, List<int>>[Count];
            for (int i = 0; i < Count; i++) beside[i] = new SortedDictionary<int, List<int>>();
            for (int c = 0; c < corners.Length; c++)
                for (int j = c / 8 * 8; j < c / 8 * 8 + 8; j++)
                {
                    if (j == c) continue;
                    if (!beside[corners[c]].TryGetValue(corners[j], out var cells)) beside[corners[c]][corners[j]] = cells = new List<int>();
                    cells.Add(c / 8);
                }
            return beside;
        }
    }
}
