// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Which room of a storey each of its elements goes with. The storey is looked at from above on a fine grid: what stands or
    /// hangs in it (walls, lintels, beams) divides it into rooms. A wall between two rooms goes with one of them. A room much larger
    /// than asked for, or a storey that is open all round, is divided into bays.
    /// </summary>
    sealed class RoomFinder
    {
        const float Cell = 0.25f;               // m
        const int MostCells = 40000;            // of one storey: a large one is looked at less closely
        const int Rim = 2;                      // cells all round, which are outside
        const float LeastRoom = 1f;             // m2: less is a cavity
        const float Divides = 0.08f;            // of the storey's height, that has to be filled for a wall
        const int Blocked = -1, Unseen = -2, Outside = -3;

        readonly IReadOnlyList<BakedElement> elements;
        readonly IReadOnlyList<BakedShape> shapes;
        readonly List<int> members;
        readonly float roomSize;
        readonly Bounds box;
        readonly float cell;
        readonly int wide, deep;
        readonly int[] room;                    // per cell
        readonly List<Bounds> rooms = new();    // seen from above
        readonly Stack<int> open = new();

        RoomFinder(IReadOnlyList<BakedElement> elements, IReadOnlyList<BakedShape> shapes, List<int> members, float roomSize)
        {
            this.elements = elements;
            this.shapes = shapes;
            this.members = members;
            this.roomSize = Mathf.Max(1f, roomSize);
            box = elements[members[0]].bounds;
            foreach (int m in members) box.Encapsulate(elements[m].bounds);
            cell = Mathf.Max(Cell, Mathf.Sqrt(box.size.x * box.size.z / MostCells));
            wide = Mathf.CeilToInt(box.size.x / cell) + (2 * Rim);
            deep = Mathf.CeilToInt(box.size.z / cell) + (2 * Rim);
            room = new int[wide * deep];
        }

        /// <summary>Finds them.</summary>
        /// <param name="elements">What the building is made of.</param>
        /// <param name="shapes">The shapes of those.</param>
        /// <param name="members">The elements of one storey.</param>
        /// <param name="roomSize">How long and wide a bay of an open storey is, m.</param>
        /// <returns>For each of the members a number for its room.</returns>
        internal static int[] Find(IReadOnlyList<BakedElement> elements, IReadOnlyList<BakedShape> shapes, List<int> members, float roomSize)
        {
            var finder = new RoomFinder(elements, shapes, members, roomSize);
            finder.PutWalls();
            finder.Fill();
            finder.CoverOpen();
            return finder.Share();
        }

        Vector3 MiddleOf(int c) => new(box.min.x + (c % wide + 0.5f - Rim) * cell, 0f, box.min.z + (c / wide + 0.5f - Rim) * cell);

        // The cells an element covers, seen from above, with so much added all round, m.
        IEnumerable<int> CellsOf(int m, float more)
        {
            var e = elements[m];
            var toShape = e.toStructure.inverse;
            var own = shapes[e.shape].bounds;
            var scale = new Vector3(e.toStructure.GetColumn(0).magnitude, e.toStructure.GetColumn(1).magnitude, e.toStructure.GetColumn(2).magnitude);
            own.Expand(new Vector3(more / Mathf.Max(1e-4f, scale.x), more / Mathf.Max(1e-4f, scale.y), more / Mathf.Max(1e-4f, scale.z)) * 2f);
            int x0 = Column(e.bounds.min.x - more, box.min.x, wide), x1 = Column(e.bounds.max.x + more, box.min.x, wide);
            int z0 = Column(e.bounds.min.z - more, box.min.z, deep), z1 = Column(e.bounds.max.z + more, box.min.z, deep);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = MiddleOf(z * wide + x);
                    p.y = e.bounds.center.y;
                    if (own.Contains(toShape.MultiplyPoint3x4(p))) yield return z * wide + x;
                }
        }

        int Column(float at, float from, int count) => Mathf.Clamp(Mathf.FloorToInt((at - from) / cell) + Rim, 0, count - 1);

        void PutWalls()
        {
            var filled = new float[room.Length];
            foreach (int m in members)
            {
                if (StoreyFinder.IsSlab(elements[m].bounds.size)) continue;
                // (Half a cell more, or a thin wall falls between two of them.)
                foreach (int c in CellsOf(m, cell * 0.5f)) filled[c] += elements[m].bounds.size.y;
            }

            for (int c = 0; c < room.Length; c++) room[c] = filled[c] > box.size.y * Divides ? Blocked : Unseen;
        }

        void Fill()
        {
            Flood(0, Outside);
            for (int c = 0; c < room.Length; c++)
            {
                if (room[c] != Unseen) continue;
                int number = rooms.Count;
                if (Flood(c, number) * cell * cell >= LeastRoom) continue;
                for (int k = 0; k < room.Length; k++) if (room[k] == number) room[k] = Blocked;
                rooms.RemoveAt(number);
            }
        }

        // Everything open that hangs together with a cell. Returns how many cells that is.
        int Flood(int from, int number)
        {
            int count = 0;
            var seen = new Bounds(MiddleOf(from), Vector3.zero);
            open.Push(from);
            room[from] = number;
            while (open.Count > 0)
            {
                int c = open.Pop(), x = c % wide, z = c / wide;
                count++;
                seen.Encapsulate(MiddleOf(c));
                if (x > 0) Enter(c - 1, number);
                if (x < wide - 1) Enter(c + 1, number);
                if (z > 0) Enter(c - wide, number);
                if (z < deep - 1) Enter(c + wide, number);
            }

            if (number >= 0) rooms.Add(seen);
            return count;
        }

        void Enter(int c, int number)
        {
            if (room[c] != Unseen) return;
            room[c] = number;
            open.Push(c);
        }

        // What is open to the outside but lies on or under a floor (a car park, a storey of columns) is a room too.
        void CoverOpen()
        {
            int number = rooms.Count;
            Bounds seen = default;
            bool any = false;
            foreach (int m in members)
            {
                if (!StoreyFinder.IsSlab(elements[m].bounds.size)) continue;
                foreach (int c in CellsOf(m, 0f))
                {
                    if (room[c] != Outside) continue;
                    room[c] = number;
                    if (any) seen.Encapsulate(MiddleOf(c));
                    else seen = new Bounds(MiddleOf(c), Vector3.zero);
                    any = true;
                }
            }

            if (any) rooms.Add(seen);
        }

        // Each element goes with the room it has most of, and there with the bay its middle is in.
        int[] Share()
        {
            if (rooms.Count == 0) rooms.Add(box);
            var first = new int[rooms.Count];
            for (int r = 1; r < first.Length; r++)
            {
                var (x, z) = Bays(rooms[r - 1]);
                first[r] = first[r - 1] + x * z;
            }

            var share = new int[members.Count];
            for (int i = 0; i < share.Length; i++)
            {
                int r = RoomOf(members[i]);
                share[i] = first[r] + BayOf(rooms[r], elements[members[i]].bounds.center);
            }

            return share;
        }

        int RoomOf(int m)
        {
            var votes = new int[rooms.Count];
            foreach (int c in CellsOf(m, cell * 2f)) if (room[c] >= 0) votes[room[c]]++;
            int most = 0;
            for (int r = 1; r < votes.Length; r++) if (votes[r] > votes[most]) most = r;
            return votes[most] > 0 ? most : Nearest(elements[m].bounds.center);
        }

        int Nearest(Vector3 to)
        {
            int nearest = 0;
            to.y = 0f;
            for (int r = 1; r < rooms.Count; r++) if (Far(r) < Far(nearest)) nearest = r;
            return nearest;

            float Far(int r) => rooms[r].SqrDistance(new Vector3(to.x, rooms[r].center.y, to.z));
        }

        // (A room a little larger than asked for stays one.)
        (int x, int z) Bays(Bounds of) => (Count(of.size.x), Count(of.size.z));

        int Count(float size) => Mathf.Max(1, Mathf.CeilToInt(size / roomSize - 0.25f));

        int BayOf(Bounds of, Vector3 at)
        {
            var (x, z) = Bays(of);
            // (A cell further on: the columns that stand on the borders of the bays then all go with the bay on the same side, and each bay has its own.)
            return In(at.z + cell, of.min.z, of.size.z, z) * x + In(at.x + cell, of.min.x, of.size.x, x);

            static int In(float at, float from, float size, int count) => Mathf.Clamp(Mathf.FloorToInt((at - from) / Mathf.Max(1e-3f, size) * count), 0, count - 1);
        }
    }
}
