// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using static Rupture.NativeRoom;

namespace Rupture
{
    /// <summary>
    /// The drops a hot mesh melts into, from the first (when all of them are still solid and hang in the <see cref="SoftLattice"/>)
    /// to the last (when they have set on the floor), and the skin that is drawn over those that run. See <see cref="MeltJob"/>.
    /// </summary>
    sealed class MeltDrops : System.IDisposable
    {
        const int MostHeats = 16;
        const int Anew = 25;                 // steps until a floor is looked for again

        struct Floor
        {
            public Vector3 at, up;
            public float from;               // the height it was looked for from
            public int step;
            public bool found, beside;       // whether something stands there that could be a wall
        }

        MeltJob job;
        PoolJob pool;
        // (The skin as it was last taken, while the next one is made.)
        NativeArray<Vector3> skinAt = Room<Vector3>(256), skinNormal = Room<Vector3>(256);
        NativeArray<Vector4> skinHeat = Room<Vector4>(256);
        NativeArray<int> skinCorners = Room<int>(1536);
        int skinPoints, skinCount;
        readonly SoftLattice lattice;
        readonly DropGrid grid;
        readonly float[] fullAtFirst;
        readonly Vector3[] first;            // the middle of each drop, before anything moved
        readonly int[] standsFor;            // per cell of the lattice the cell whose drops tell what is left of it
        readonly Dictionary<Vector3Int, Floor> found = new();
        static RaycastHit[] hits = new RaycastHit[16];
        static Collider[] touched = new Collider[16];
        int steps;
        bool making, hasMelted;              // (since it was last put back)

        /// <summary>How many of the drops run now.</summary>
        internal int Running { get; private set; }
        /// <summary>The hottest of what has melted, degrees C.</summary>
        internal float Hottest { get; private set; } = HeatLimits.Cold;
        /// <summary>The share of it that is still solid as it was: 1 to 0.</summary>
        internal float SolidShare { get; private set; } = 1f;
        /// <summary>The share of it that broke off in pieces.</summary>
        internal float LostShare { get; private set; }
        /// <summary>The middle of what glows, world space, how much it gives off and how hot it is there.</summary>
        internal Vector3 GlowAt { get; private set; }
        internal float GlowPower { get; private set; }
        internal float GlowHeat { get; private set; }
        /// <summary>A number that is another one whenever what is still solid has changed.</summary>
        internal int Eaten { get; private set; }

        internal DropGrid Grid => grid;
        internal NativeArray<float> Full => job.full;
        internal int Count => job.state.Length;
        internal NativeArray<byte> State => job.state;
        internal NativeArray<Vector3> At => job.at;
        internal NativeArray<float> Mass => job.mass;

        /// <summary>Initializes a new instance of the <see cref="MeltDrops"/> class: the drops of a mesh, all of them solid.</summary>
        /// <param name="grid">How it is shared out over them.</param>
        /// <param name="lattice">What it hangs in while it is solid.</param>
        internal MeltDrops(DropGrid grid, SoftLattice lattice)
        {
            this.grid = grid;
            this.lattice = lattice;
            var place = new List<int>(); var middle = new List<Vector3>();
            for (int z = 1; z < grid.Size.z - 1; z++)
                for (int y = 1; y < grid.Size.y - 1; y++)
                    for (int x = 1; x < grid.Size.x - 1; x++)
                    {
                        int i = grid.IndexOf(x, y, z);
                        if (grid.Full[i] < 0.02f) { grid.Full[i] = 0f; continue; }
                        place.Add(i); middle.Add(grid.MiddleOf(x, y, z));
                    }
            first = middle.ToArray();
            int n = place.Count, cells = lattice.corners.Length / 8;
            fullAtFirst = grid.Full;
            job = new MeltJob
            {
                corners = lattice.corners, latticeAt = lattice.at, latticeHeat = lattice.heat, felt = Room<HeatFelt>(MostHeats),
                node = Room<int>(n), cell = Room<int>(n), within = Room<Vector3>(n), marks = Room<Vector3>(n), floors = Room<byte>(n),
                floorAt = Room<Vector3>(n), floorUp = Room<Vector3>(n), wallAt = Room<Vector3>(n), wallUp = Room<Vector3>(n),
                mass = Room<float>(n), melted = Room<float>(n), heat = Room<float>(n), density = Room<float>(n), pull = Room<float>(n), rim = Room<float>(n), state = Room<byte>(n), bare = Room<byte>(n),
                at = Room<Vector3>(n), speed = Room<Vector3>(n), next = Room<Vector3>(n), shift = Room<Vector3>(n), shown = Room<Vector3>(n),
                who = Room<int>(grid.Full.Length), full = Room<float>(grid.Full.Length), cellFull = Room<float>(cells), cellLeft = lattice.left,
                heads = Room<int>(n * 2 + 1), link = Room<int>(n), near = Room<int>(n * MeltJob.MostNear), nearCount = Room<int>(n), results = Room<float>(MeltJob.Results),
                size = grid.Size, spacing = grid.Spacing, cellSize = lattice.Cell, restDensity = DensityAtRest(),
            };
            for (int i = 0; i < n; i++)
            {
                job.node[i] = place[i];
                job.cell[i] = lattice.CellAt(middle[i], out _);
                job.cellFull[job.cell[i]] += grid.Full[place[i]];
            }
            for (int i = 0; i < n; i++) job.whole += grid.Full[place[i]];
            standsFor = lattice.NearestCells(c => job.cellFull[c] > 0f);
            pool = new PoolJob
            {
                state = job.state, bare = job.bare, floors = job.floors, shown = job.shown, marks = job.marks, floorAt = job.floorAt, floorUp = job.floorUp,
                mass = job.mass, heat = job.heat, rim = job.rim, outBox = Room<Vector3>(2), spacing = grid.Spacing,
                blocks = Room<int>(64), where = Room<Vector3Int>(1), places = Room<PoolPlace>(PoolJob.InBlock), outAt = Room<Vector3>(256), outNormal = Room<Vector3>(256), outHeat = Room<Vector4>(256),
                outCorners = Room<int>(1536), results = Room<int>(PoolJob.Results),
            };
            SetBack();
        }

        // How dense an even grid of drops is, in the measure of the job.
        static float DensityAtRest()
        {
            float sum = 0f;
            for (int x = -2; x <= 2; x++)
                for (int y = -2; y <= 2; y++)
                    for (int z = -2; z <= 2; z++) sum += MeltJob.Weight(x * x + y * y + z * z);
            return sum;
        }

        /// <summary>Everything solid again, as it was at first.</summary>
        internal void SetBack()
        {
            lattice.Finish();
            job.full.CopyFrom(fullAtFirst);
            for (int i = 0; i < job.who.Length; i++) job.who[i] = -1;
            for (int i = 0; i < Count; i++)
            {
                job.who[job.node[i]] = i;
                job.cell[i] = lattice.CellAt(first[i], out var inside);
                job.marks[i] = first[i];
                job.within[i] = inside;
                job.mass[i] = fullAtFirst[job.node[i]];
                job.melted[i] = 0f;
                job.heat[i] = HeatLimits.Cold;
                job.state[i] = MeltJob.Solid;
                job.nearCount[i] = 0;
                job.density[i] = 1f;
                job.rim[i] = 0f;
                job.floors[i] = 0;
                job.speed[i] = job.wallUp[i] = Vector3.zero;
            }
            for (int c = 0; c < job.cellLeft.Length; c++) job.cellLeft[c] = 1f;
            for (int i = 0; i < pool.results.Length; i++) pool.results[i] = 0;
            for (int i = 0; i < job.results.Length; i++) job.results[i] = 0f;
            job.results[MeltJob.SolidShare] = 1f;
            job.feltCount = 0;
            Running = steps = 0;
            Hottest = HeatLimits.Cold; SolidShare = 1f; GlowPower = LostShare = 0f;
            hasMelted = making = false;
            skinPoints = skinCount = 0;
            Eaten++;
            found.Clear();
        }

        /// <summary>What is still solid is gone with the pieces it broke into. What has set on it falls.</summary>
        internal void LetGo()
        {
            lattice.Finish();
            LostShare += job.results[MeltJob.SolidShare];
            SolidShare = job.results[MeltJob.SolidShare] = 0f;
            for (int i = 0; i < Count; i++)
            {
                if (job.state[i] == MeltJob.Solid) { job.state[i] = MeltJob.Gone; job.full[job.node[i]] = 0f; }
                else if (job.state[i] == MeltJob.Stuck) job.state[i] = MeltJob.Runs;
            }
            for (int c = 0; c < job.cellLeft.Length; c++) job.cellLeft[c] = 0f;
        }

        /// <summary>Remembers a heat for the next step.</summary>
        internal void Feel(Vector3 point, float radius, float temperature, float seconds, bool inside)
        {
            if (temperature <= job.limits.melts && job.feltCount >= MostHeats / 2) return;
            lattice.Finish();
            // (The same flame may be held to it more than once in a step.)
            for (int i = 0; i < job.feltCount; i++)
            {
                var one = job.felt[i];
                if (one.at != point || !Mathf.Approximately(one.radius, radius) || !Mathf.Approximately(one.temperature, temperature)) continue;
                one.seconds += seconds;
                job.felt[i] = one;
                return;
            }
            if (job.feltCount < MostHeats) job.felt[job.feltCount++] = new HeatFelt { at = point, radius = radius, temperature = temperature, seconds = seconds, inside = (byte)(inside ? 1 : 0) };
        }

        /// <summary>Begins a step beside the game, after that of the lattice.</summary>
        internal void Step(HeatLimits limits, Matrix4x4 toWorld, float flow, float coolTime, float time, bool drawn)
        {
            job.limits = limits; job.toWorld = toWorld; job.gravity = Physics.gravity; job.flow = flow; job.coolTime = coolTime; job.time = time;
            var handle = job.Schedule(lattice.Working);
            job.feltCount = 0;               // (what is felt from now on is for the next step)
            // (Once all of it has set, only its colour changes: that needs no new skin in every step.)
            bool still = Running == 0 && lattice.Moved < 1e-5f && (steps & 3) != 0;
            if (hasMelted && drawn && !still) { MakeRoom(); handle = pool.Schedule(handle); making = true; }
            lattice.Also(handle, hasMelted);
            steps++;
        }

        /// <summary>Takes what came of the last step, which must be done.</summary>
        internal void Take()
        {
            for (int c = 0; c < standsFor.Length; c++) if (standsFor[c] != c) job.cellLeft[c] = job.cellLeft[standsFor[c]];
            Running = (int)job.results[MeltJob.Running];
            Hottest = job.results[MeltJob.HottestDrop];
            SolidShare = job.results[MeltJob.SolidShare];
            hasMelted |= Running > 0;
            GlowAt = new Vector3(job.results[MeltJob.GlowX], job.results[MeltJob.GlowY], job.results[MeltJob.GlowZ]);
            GlowPower = job.results[MeltJob.GlowPower];
            GlowHeat = job.results[MeltJob.GlowHeat];
            if (job.results[MeltJob.Changed] > 0f) Eaten++;
            if (!making) return;
            making = false;
            if (pool.results[PoolJob.Corners] == 0) return;     // (it had no room: the one before is shown once more)
            var box = default(Bounds);
            box.SetMinMax(pool.outBox[0], pool.outBox[1]);
            Box = box;
            (skinPoints, skinCount) = (pool.results[PoolJob.Points], pool.results[PoolJob.Corners]);
            (skinAt, pool.outAt) = (pool.outAt, skinAt);
            (skinNormal, pool.outNormal) = (pool.outNormal, skinNormal);
            (skinHeat, pool.outHeat) = (pool.outHeat, skinHeat);
            (skinCorners, pool.outCorners) = (pool.outCorners, skinCorners);
        }

        // The skin needs more room as the pool grows: it is made larger before the step, from what the last one asked for.
        void MakeRoom()
        {
            int blocks = pool.results[PoolJob.Blocks], points = pool.results[PoolJob.Points];
            if (blocks < 0) { Larger(ref pool.blocks, -blocks); return; }
            if (blocks + 8 > pool.where.Length) { Larger(ref pool.where, blocks + 8); Larger(ref pool.places, pool.where.Length * PoolJob.InBlock); }
            int wanted = points + points / 8 + 64;      // (a little to spare)
            if (wanted <= pool.outAt.Length) return;
            Larger(ref pool.outAt, wanted);
            Larger(ref pool.outNormal, pool.outAt.Length);
            Larger(ref pool.outHeat, pool.outAt.Length);
            Larger(ref pool.outCorners, pool.outAt.Length * 6 + 64);
        }

        static void Larger<T>(ref NativeArray<T> room, int n)
            where T : struct
        {
            if (n <= room.Length) return;
            room.Dispose();
            room = Room<T>(n + n / 2);
        }

        /// <summary>Where that lies.</summary>
        internal Bounds Box { get; private set; }

        /// <summary>Whether there is a skin to draw, as it was when it was last taken.</summary>
        internal bool HasSkin => skinCount > 0;

        /// <summary>Writes the skin into a mesh, in world space.</summary>
        internal void Draw(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(skinAt, 0, skinPoints);
            mesh.SetNormals(skinNormal, 0, skinPoints);
            mesh.SetUVs(HeatGlow.Channel, skinHeat, 0, skinPoints);
            mesh.SetIndices(skinCorners, 0, skinCount, MeshTopology.Triangles, 0, false);
            mesh.bounds = Box;
        }

        /// <summary>The drop nearest to a place that has melted, how far off it is (squared) and how hot.</summary>
        internal bool TryGetNearest(Vector3 point, out float far, out float hot)
        {
            lattice.Finish();
            far = float.MaxValue; hot = HeatLimits.Cold;
            for (int i = 0; i < Count; i++)
            {
                if (job.state[i] == MeltJob.Solid || job.state[i] == MeltJob.Gone) continue;
                float to = (job.at[i] - point).sqrMagnitude;
                if (to >= far) continue;
                far = to;
                hot = job.heat[i];
            }
            return far < float.MaxValue;
        }

        /// <summary>Finds what lies under every drop that runs, and what stands in its way. Asked once for each place, and again now and then.</summary>
        internal void FindFloors(PhysicsScene physics, Transform own, HeatLimits limits)
        {
            if (!hasMelted && lattice.Hottest < limits.melts - 100f) return;
            for (int i = 0; i < Count; i++)
            {
                if (!NeedsAFloor(i)) continue;
                Vector3 p = job.at[i];
                var floor = FloorUnder(physics, own, p);
                job.floors[i] = (byte)(floor.found ? 1 : 0);
                job.floorAt[i] = floor.at; job.floorUp[i] = floor.up;
                job.wallUp[i] = Vector3.zero;
                if (floor.beside && job.state[i] == MeltJob.Runs) FindWall(physics, own, i, p);
            }
        }

        // (What is still solid may melt at any time: it is looked at now and then.)
        bool NeedsAFloor(int i)
        {
            byte state = job.state[i];
            return state == MeltJob.Solid ? ((i + steps) & 15) == 0 : state != MeltJob.Gone && state != MeltJob.Set && state != MeltJob.Stuck;
        }

        // What was found under a place, unless that is old, was looked for from lower down, or the drop has gone through it.
        Floor FloorUnder(PhysicsScene physics, Transform own, Vector3 p)
        {
            float wide = grid.Spacing * 2f;
            var key = new Vector3Int(Mathf.FloorToInt(p.x / wide), Mathf.FloorToInt(p.y / 2f), Mathf.FloorToInt(p.z / wide));
            if (found.TryGetValue(key, out var floor) && steps - floor.step <= Anew && p.y <= floor.from
                && (!floor.found || Vector3.Dot(p - floor.at, floor.up) >= -grid.Spacing)) return floor;
            floor = Look(physics, own, new Vector3((key.x + 0.5f) * wide, p.y + grid.Spacing * 1.5f, (key.z + 0.5f) * wide));
            // (Not all of them in one step.)
            floor.step = steps - (((key.x * 7) + (key.z * 3)) & 7);
            found[key] = floor;
            return floor;
        }

        Floor Look(PhysicsScene physics, Transform own, Vector3 from)
        {
            var floor = new Floor { from = from.y };
            int n = physics.AllAlong(from, Vector3.down, 30f, ref hits);
            float nearest = float.MaxValue;
            for (int k = 0; k < n; k++)
            {
                var hit = hits[k];
                if (hit.distance >= nearest || !Counts(hit.collider, own)) continue;
                nearest = hit.distance;
                floor.found = true; floor.at = hit.point; floor.up = hit.normal;
            }
            n = physics.AllInBall(from, grid.Spacing * 3f, ref touched);
            for (int k = 0; k < n; k++) floor.beside |= Counts(touched[k], own);
            return floor;
        }

        // Towards where it runs.
        void FindWall(PhysicsScene physics, Transform own, int i, Vector3 p)
        {
            Vector3 way = job.speed[i];
            way.y = 0f;
            float fast = way.magnitude;
            if (fast < 0.02f) return;
            way /= fast;
            int n = physics.AllAlong(p - way * grid.Spacing, way, grid.Spacing * 2f + fast * 0.08f, ref hits);
            float nearest = float.MaxValue;
            for (int k = 0; k < n; k++)
            {
                var hit = hits[k];
                if (hit.distance >= nearest || hit.normal.y > 0.7f || !Counts(hit.collider, own)) continue;
                nearest = hit.distance;
                job.wallAt[i] = hit.point; job.wallUp[i] = hit.normal;
            }
        }

        static bool Counts(Collider c, Transform own) => !c.transform.IsChildOf(own) && !(c.attachedRigidbody && !c.attachedRigidbody.isKinematic);

        /// <inheritdoc />
        public void Dispose()
        {
            if (!job.node.IsCreated) return;
            lattice.Finish();
            job.felt.Dispose(); job.node.Dispose(); job.cell.Dispose(); job.within.Dispose(); job.marks.Dispose();
            job.floors.Dispose(); job.floorAt.Dispose(); job.floorUp.Dispose(); job.wallAt.Dispose(); job.wallUp.Dispose();
            job.mass.Dispose(); job.melted.Dispose(); job.heat.Dispose(); job.density.Dispose(); job.pull.Dispose();
            job.rim.Dispose(); job.state.Dispose(); job.bare.Dispose(); job.at.Dispose(); job.speed.Dispose(); job.next.Dispose();
            job.shift.Dispose(); job.shown.Dispose(); job.who.Dispose(); job.full.Dispose(); job.cellFull.Dispose();
            job.heads.Dispose(); job.link.Dispose(); job.near.Dispose(); job.nearCount.Dispose(); job.results.Dispose();
            pool.blocks.Dispose(); pool.where.Dispose(); pool.places.Dispose(); pool.outAt.Dispose(); pool.outNormal.Dispose();
            pool.outHeat.Dispose(); pool.outCorners.Dispose(); pool.outBox.Dispose(); pool.results.Dispose(); skinAt.Dispose();
            skinNormal.Dispose(); skinHeat.Dispose(); skinCorners.Dispose();
        }
    }
}
