// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The grid of points a mesh hangs in while it is hot. The box round the mesh is divided into cells, those with nothing
    /// of it in them are left out, and the corners of the rest are points with a weight and a temperature of their own.
    /// It works in the object's own space at its real size, in any scene and in the Editor too.
    /// </summary>
    internal sealed partial class SoftLattice : System.IDisposable
    {
        internal int Count { get; private set; }
        /// <summary>How large a cell is along each axis, m.</summary>
        internal Vector3 Cell { get; private set; }
        internal float Mass { get; private set; }
        /// <summary>The farthest any point went in the last step, m.</summary>
        internal float Moved { get; private set; }
        /// <summary>The hottest point, degrees C.</summary>
        internal float Hottest { get; private set; } = HeatLimits.Cold;
        /// <summary>Whether any point can move: it is hot, or it hangs on nothing.</summary>
        internal bool Loose { get; private set; }

        internal NativeArray<Vector3> at, start;
        internal NativeArray<float> heat;
        internal NativeArray<byte> held;
        internal NativeArray<int> corners;          // eight for each cell
        internal NativeArray<float> left;           // per cell, the share of what it held that is still solid: see MeltDrops
        SoftJob job;
        JobHandle working;
        bool busy;
        NativeArray<float> mass, outcome;
        NativeArray<Vector3> floorAt, floorUp;
        NativeArray<byte> floors;
        int[] liveNear;                              // per place in the box, one more than the place of the nearest cell with something left in it
        int[] cellAt;                                // per place in the box, its cell, or -1
        Vector3Int size;
        Vector3 low;
        int steps;
        bool standsAlone;
        const float Presses = 2.5f;                  // times its own weight: with more on it, what stands by itself gives way too
        static RaycastHit[] hits = new RaycastHit[16];
        static Collider[] near = new Collider[32];

        /// <summary>Initializes a new instance of the <see cref="SoftLattice"/> class: the grid laid round a mesh.</summary>
        /// <param name="vertices">Its points, at its real size.</param>
        /// <param name="triangles">Its triangles.</param>
        /// <param name="cells">How many cells along its longest side.</param>
        /// <param name="weight">What the whole of it weighs, kg.</param>
        internal SoftLattice(Vector3[] vertices, int[] triangles, int cells, float weight)
        {
            var box = new Bounds(vertices[0], Vector3.zero);
            foreach (var v in vertices) box.Encapsulate(v);
            Vector3 all = Vector3.Max(box.size, Vector3.one * 0.01f);
            float edge = Mathf.Max(all.x, all.y, all.z) / cells;
            size = Vector3Int.Max(Vector3Int.one, Vector3Int.RoundToInt(all / edge));
            Cell = new Vector3(all.x / size.x, all.y / size.y, all.z / size.z);
            low = box.center - all * 0.5f;
            var full = Fill(vertices, triangles);
            Points(full);
            Weigh(weight);
            Join();
        }

        // A step costs by the point: a block or a ball, full of them, is given bigger cells.
        const int MostPoints = 700;

        /// <summary>Lays a grid that is no dearer than it should be: see the constructor for what it takes.</summary>
        internal static SoftLattice Round(Vector3[] vertices, int[] triangles, int cells, float weight)
        {
            while (true)
            {
                var made = new SoftLattice(vertices, triangles, cells, weight);
                if (made.Count <= MostPoints || cells <= 4) return made;
                cells = Mathf.Max(4, Mathf.Min(cells - 1, Mathf.FloorToInt(cells * Mathf.Pow(MostPoints / (float)made.Count, 0.4f))));
                made.Dispose();
            }
        }

        int IndexOf(Vector3Int c) => c.x + size.x * (c.y + size.y * c.z);
        Vector3Int CellOf(int i) => new(i % size.x, i / size.x % size.y, i / (size.x * size.y));

        int Place(Vector3 p)
        {
            var c = new Vector3Int(0, 0, 0);
            for (int k = 0; k < 3; k++) c[k] = Mathf.Clamp(Mathf.FloorToInt((p[k] - low[k]) / Cell[k]), 0, size[k] - 1);
            return IndexOf(c);
        }

        /// <summary>Everything as it was at first: straight, cold and at rest.</summary>
        internal void SetBack()
        {
            Finish();
            NativeArray<Vector3>.Copy(start, at); NativeArray<Vector3>.Copy(start, job.shape);
            for (int i = 0; i < left.Length; i++) left[i] = 1f;
            for (int i = 0; i < Count; i++) mass[i] = 0f;
            for (int i = 0; i < corners.Length; i++) mass[corners[i]] += job.each;
            job.eaten = 0;
            if (liveNear != null) System.Array.Clear(liveNear, 0, liveNear.Length);
            for (int i = 0; i < Count; i++)
            {
                heat[i] = HeatLimits.Cold;
                job.speed[i] = Vector3.zero; job.turn[i] = job.lies[i] = Quaternion.identity; job.block[i] = -1;
                floors[i] = 0;
                for (int k = job.first[i]; k < job.first[i + 1]; k++)
                {
                    job.rest[k] = start[job.member[k]] - start[i];
                    job.length[k] = job.rest[k].magnitude;
                    job.joined[k] = 1;
                }
            }
            job.state[0] = job.state[2] = 0; job.state[1] = -1;
            Moved = 0f; Hottest = HeatLimits.Cold; Loose = false;
            steps = 0;
        }

        /// <summary>Holds points in a heat for a moment.</summary>
        internal void Warm(Vector3 point, float radius, float temperature, float seconds, HeatLimits limits)
        {
            Finish();
            for (int i = 0; i < Count; i++)
            {
                float far = (at[i] - point).magnitude;
                if (far >= radius) continue;
                heat[i] = limits.Warmed(heat[i], RuptureHeat.Share(temperature, far, radius), seconds);
                Hottest = Mathf.Max(Hottest, heat[i]);
            }
        }

        /// <summary>The point nearest to a place, and how hot it is.</summary>
        internal int Nearest(Vector3 point, out float hot)
        {
            Finish();
            int found = -1;
            float least = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                float far = (at[i] - point).sqrMagnitude;
                if (far >= least || mass[i] <= 0f) continue;
                least = far;
                found = i;
            }
            hot = found < 0 ? HeatLimits.Cold : heat[found];
            return found;
        }

        /// <summary>Begins one physics step beside the game: the heat spreads and goes, and what is hot gives way to its weight. See <see cref="Finish"/>.</summary>
        /// <param name="limits">What its material does in the heat.</param>
        /// <param name="gravity">In its own space, m/s2: with what presses on it.</param>
        /// <param name="flow">How readily it runs: 1 as usual.</param>
        /// <param name="coolTime">Seconds in which it loses two thirds of its heat.</param>
        /// <param name="time">The length of the step, s.</param>
        internal void Step(HeatLimits limits, Vector3 gravity, float flow, float coolTime, float time)
        {
            job.limits = limits; job.gravity = gravity; job.flow = flow; job.coolTime = coolTime; job.time = time; job.cell = Cell;
            job.whole = (byte)(standsAlone && gravity.magnitude < Physics.gravity.magnitude * Presses ? 1 : 0);
            working = job.Schedule();
            busy = true;
            JobHandle.ScheduleBatchedJobs();
            steps++;
        }

        /// <summary>The step that was begun, for what is to follow on it.</summary>
        internal JobHandle Working => busy ? working : default;

        /// <summary>Adds to the step what follows on it. From then on some of it may melt away.</summary>
        /// <param name="more">What follows.</param>
        /// <param name="melted">Whether some of it has melted already.</param>
        internal void Also(JobHandle more, bool melted)
        {
            working = more;
            busy = true;
            job.eaten = (byte)(melted ? 2 : 1);
            JobHandle.ScheduleBatchedJobs();
        }

        /// <summary>Waits for the step that was begun, if any, and takes what came of it.</summary>
        internal void Finish()
        {
            if (!busy) return;
            busy = false;
            working.Complete();
            Moved = outcome[0]; Hottest = outcome[1]; Loose = outcome[2] > 0f;
        }

        /// <summary>Which axis it is longest along.</summary>
        internal int Longest => Geometry.Longest(size);

        /// <summary>Whether something solid is left round a point.</summary>
        internal bool Lives(int point) => mass[point] > 0f;

        /// <summary>Whether a place lies in what is left of it: roughly, by its cells as they stand now.</summary>
        internal bool Holds(Vector3 point)
        {
            Finish();
            float reach = Cell.magnitude * 0.6f;
            for (int c = 0; c < left.Length; c++)
            {
                if (left[c] < 0.5f) continue;
                Vector3 middle = (at[corners[c * 8]] + at[corners[c * 8 + 7]]) * 0.5f;
                if ((middle - point).sqrMagnitude < reach * reach) return true;
            }
            return false;
        }

        /// <summary>The cell a place in the straight shape lies in, and where in it.</summary>
        internal int CellAt(Vector3 p, out Vector3 within)
        {
            int place = Place(p);
            if (cellAt[place] < 0) place = NearestCell(CellOf(place));
            within = Within(place, p);
            return cellAt[place];
        }

        // Where a point lies in the cell at a place of the grid, from 0 to 1 along each side (more or less if it is not in it).
        Vector3 Within(int place, Vector3 p)
        {
            var c = CellOf(place);
            return new Vector3((p.x - low.x) / Cell.x - c.x, (p.y - low.y) / Cell.y - c.y, (p.z - low.z) / Cell.z - c.z);
        }

        /// <summary>As <see cref="CellAt"/>, but of the cells that have something solid left in them. The place may lie outside that cell.</summary>
        internal int LiveCellAt(Vector3 p, out Vector3 within)
        {
            int cell = CellAt(p, out within), here = Place(p);
            if (left[cell] > SoftJob.Little) return cell;
            // (Many ask from the same place: the answer is kept for as long as it is right.)
            liveNear ??= new int[cellAt.Length];
            int place = liveNear[here] - 1;
            if (place < 0 || left[cellAt[place]] <= SoftJob.Little) place = NearestCell(CellOf(here), true);
            if (place < 0) return cell;
            liveNear[here] = place + 1;
            within = Within(place, p);
            return cellAt[place];
        }

        /// <summary>Where a place in the straight shape has gone.</summary>
        internal Vector3 Now(Vector3 p)
        {
            int cell = LiveCellAt(p, out var w);
            Vector3 sum = Vector3.zero;
            for (int k = 0; k < 8; k++) sum += at[corners[cell * 8 + k]] * Geometry.Share(w, k);
            return sum;
        }

        int NearestCell(Vector3Int to, bool live = false)
        {
            int found = -1, least = int.MaxValue;
            for (int i = 0; i < cellAt.Length; i++)
            {
                if (cellAt[i] < 0 || (live && left[cellAt[i]] <= SoftJob.Little)) continue;
                int far = (CellOf(i) - to).sqrMagnitude;
                if (far < least) { least = far; found = i; }
            }
            return found;
        }

        /// <summary>For each cell the nearest one that something is so of: itself, if it is.</summary>
        internal int[] NearestCells(System.Predicate<int> isSo)
        {
            var found = new int[left.Length];
            var place = new Vector3Int[left.Length];
            for (int i = 0; i < cellAt.Length; i++) if (cellAt[i] >= 0) place[cellAt[i]] = CellOf(i);
            for (int c = 0; c < found.Length; c++)
            {
                found[c] = c;
                if (isSo(c)) continue;
                int least = int.MaxValue;
                for (int o = 0; o < found.Length; o++)
                {
                    int far = (place[o] - place[c]).sqrMagnitude;
                    if (far < least && isSo(o)) { least = far; found[c] = o; }
                }
            }
            return found;
        }

        /// <summary>The share of its strength that is left: what has melted away has none.</summary>
        internal float StrengthLeft(HeatLimits limits)
        {
            Finish();
            float sum = 0f;
            for (int i = 0; i < Count; i++) sum += limits.StrengthAt(heat[i]) * mass[i];
            return sum / Mass;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (!at.IsCreated) return;
            Finish();
            job.first.Dispose(); job.member.Dispose(); job.rest.Dispose(); job.length.Dispose(); job.turn.Dispose();
            job.next.Dispose(); job.goal.Dispose(); job.goals.Dispose(); job.speed.Dispose(); job.soft.Dispose();
            job.warmer.Dispose(); job.block.Dispose(); job.blockRest.Dispose(); job.queue.Dispose(); job.blocks.Dispose();
            job.state.Dispose(); job.part.Dispose(); job.parts.Dispose(); job.before.Dispose(); job.shape.Dispose();
            job.lies.Dispose(); job.shared.Dispose(); job.joined.Dispose(); left.Dispose(); at.Dispose(); start.Dispose();
            heat.Dispose(); held.Dispose(); corners.Dispose(); mass.Dispose(); outcome.Dispose(); floorAt.Dispose();
            floorUp.Dispose(); floors.Dispose();
        }
    }
}
