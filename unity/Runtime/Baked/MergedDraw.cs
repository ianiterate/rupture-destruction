using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>
    /// Draws many mesh parts that share a material as one mesh, or a few large ones, so a collapse costs a handful of draw calls
    /// however many pieces are loose. Each part is placed in the mesh only when it has moved:
    /// by the graphics card, or where that cannot, by a job.
    /// </summary>
    sealed class MergedDraw : IDisposable
    {
        const int IdleGatherings = 240;
        const float NearlyFull = 0.75f;
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        // Everything in one material, with or without shadow, as far as it goes in one mesh.
        sealed class Group
        {
            public Group more;                  // the rest of it
            public bool isRest;
            public int material;
            public bool shadow;
            public MergedMesh mesh, next;       // (next: a larger one, made before it is needed)
            public NativeArray<MergedEntry> entries, before;
            public NativeArray<MergedVertex> vertices;
            public NativeArray<Color32> colours;
            public NativeArray<int> indices;
            public int count, countBefore, corners, numbers;
            public bool drawn;
            public int idle;
        }

        readonly MergedShapes shapes;
        readonly List<Group> groups = new();
        Group[] first = new Group[8], filling = new Group[8];      // by material and shadow; filling: where the next part goes

        // On the graphics card, or null: here.
        readonly MergedCard card;
        readonly bool changesSeldom;
        NativeArray<MergedCard.Placed> placed;
        NativeArray<Vector2Int> work;
        NativeArray<MergedPlan> planned = new(1, Allocator.Persistent);

        /// <summary>Initializes a new instance of the <see cref="MergedDraw"/> class.</summary>
        /// <param name="shapes">What the parts are looked up in: for the graphics card a <see cref="MergedPool"/>.</param>
        /// <param name="onCard">Whether the graphics card is to place the parts, if it can.</param>
        /// <param name="changesSeldom">Every gathering is another one, and there are few: nothing is kept on the processor in between.</param>
        public MergedDraw(MergedShapes shapes, bool onCard, bool changesSeldom = false)
        {
            this.shapes = shapes;
            this.changesSeldom = changesSeldom && !onCard;
            card = onCard && shapes is MergedPool ? MergedCard.TryMake() : null;
        }

        /// <summary>Whether the graphics card places the parts.</summary>
        public bool OnCard => card != null;

        /// <summary>Starts a new gathering: what was added before is forgotten, what was placed is kept to compare with.</summary>
        public void Begin()
        {
            foreach (var g in groups)
            {
                (g.entries, g.before) = (g.before, g.entries);
                g.countBefore = g.count;
                g.count = g.corners = g.numbers = 0;
            }

            Array.Copy(first, filling, first.Length);
        }

        static int KeyOf(int material, bool shadow) => (material << 1) | (shadow ? 1 : 0);

        public void Add(MergedPart part, int material, bool shadow, Matrix4x4 matrix)
        {
            int key = KeyOf(material, shadow);
            if (key >= first.Length)
            {
                Array.Resize(ref first, key * 2);
                Array.Resize(ref filling, key * 2);
            }

            first[key] ??= Begun(material, shadow);
            filling[key] ??= first[key];
            var g = filling[key];
            if (g.count > 0 && (g.corners + part.vertexCount > MergedMesh.Corners || g.numbers + part.indexCount > MergedMesh.Numbers))
                filling[key] = g = RestOf(g);
            MergedShapes.Grow(ref g.entries, g.count + 1);
            g.entries[g.count++] = new MergedEntry { part = part, matrix = matrix };
            g.corners += part.vertexCount;
            g.numbers += part.indexCount;
        }

        Group Begun(int material, bool shadow)
        {
            var g = new Group { material = material, shadow = shadow };
            groups.Add(g);
            return g;
        }

        Group RestOf(Group g)
        {
            if (g.more != null) return g.more;
            g.more = Begun(g.material, g.shadow);
            g.more.isRest = true;
            return g.more;
        }

        /// <summary>Places what moved since the last gathering and hands the meshes to the graphics card.</summary>
        public void End()
        {
            // (One that is made ahead for what does not fit in the last one is a new one here.)
            for (int i = 0; i < groups.Count; i++) Place(groups[i]);
        }

        void Place(Group g)
        {
            g.drawn = g.count > 0;
            if (!g.drawn)
            {
                Rest(g);
                return;
            }
            g.idle = 0;
            using var perf = RupturePerf.Measure("Baked.Place");
            var plan = Plan(g);
            if (plan.moved == 0) return;
            if (!plan.same) MakeRoom(g, plan.vertices, plan.indices);
            if (!changesSeldom) LookAhead(g, plan.vertices, plan.indices);
            Bounds bounds = default;
            bounds.SetMinMax(plan.low, plan.high);
            if (card != null) card.Place((MergedPool)shapes, placed, work, (plan.moved, plan.vertexGroups, plan.indexGroups), g.mesh);
            else PlaceHere(g, plan);
            if (!plan.same) g.mesh.Mesh.SetSubMesh(0, new SubMeshDescriptor(0, plan.indices) { firstVertex = 0, vertexCount = plan.vertices, bounds = bounds }, Quiet);
            g.mesh.Mesh.bounds = bounds;
        }

        // Where everything goes, and what of it has to be written.
        MergedPlan Plan(Group g)
        {
            // Room for the worst: every part moved. (A part's groups are its corners over 64 and its corner numbers over 96, rounded up.)
            int most = 0;
            if (card != null)
            {
                MergedShapes.Grow(ref placed, g.count);
                foreach (var e in g.entries.GetSubArray(0, g.count))
                    most += (e.part.vertexCount / MergedCard.CornersEach) + (e.part.indexCount / MergedCard.NumbersEach) + 2;
            }
            MergedShapes.Grow(ref placed, 1);
            MergedShapes.Grow(ref work, Mathf.Max(1, most));
            if (!g.before.IsCreated) MergedShapes.Grow(ref g.before, 1);
            new MergedPlanJob
            {
                entries = g.entries, before = g.before, boxes = shapes.Boxes, count = g.count, comparable = !changesSeldom && g.count == g.countBefore && g.mesh != null,
                onCard = card != null, placed = placed, work = work, plan = planned,
            }.Run();
            return planned[0];
        }

        // Without a graphics card that can: the processor places what moved and sends the corners.
        static void Send(Group g, MergedPlan plan)
        {
            g.mesh.Vertices.SetData(g.vertices, plan.from, plan.from, plan.to - plan.from);
            if (plan.same) return;
            g.mesh.Indices.SetData(g.indices, 0, 0, plan.indices);
            if (g.mesh.Colours != null) g.mesh.Colours.SetData(g.colours, 0, 0, plan.vertices);
        }

        void PlaceHere(Group g, MergedPlan plan)
        {
            MergedShapes.Grow(ref g.vertices, plan.vertices);
            MergedShapes.Grow(ref g.indices, plan.indices);
            MergedShapes.Grow(ref g.colours, shapes.Coloured ? plan.vertices : 1);
            new PlaceJob
            {
                entries = g.entries, sources = shapes.Sources, vertices = g.vertices, colours = g.colours, indices = g.indices, anew = !plan.same, coloured = shapes.Coloured,
            }.Schedule(g.count, 16).Complete();
            Send(g, plan);
            if (changesSeldom) Forget(g);
        }

        static void Forget(Group g)
        {
            if (g.vertices.IsCreated) g.vertices.Dispose();
            if (g.indices.IsCreated) g.indices.Dispose();
            if (g.colours.IsCreated) g.colours.Dispose();
            g.vertices = default;
            g.colours = default;
            g.indices = default;
        }

        void MakeRoom(Group g, int vertices, int indices)
        {
            if (g.mesh != null && g.mesh.VertexRoom >= vertices && g.mesh.IndexRoom >= indices) return;
            MergedMesh.Give(g.mesh);
            g.mesh = null;
            if (g.next != null && g.next.VertexRoom >= vertices && g.next.IndexRoom >= indices) (g.mesh, g.next) = (g.next, null);
            else if (g.isRest && !changesSeldom) g.mesh = MergedMesh.Take(Mathf.Max(vertices, MergedMesh.Corners), Mathf.Max(indices, MergedMesh.Numbers), shapes.Coloured, false);
            else g.mesh = MergedMesh.Take(vertices, indices, shapes.Coloured, !changesSeldom);
        }

        // A mesh that is nearly full has a larger one made for it now, one in a frame for all buildings together: buildings that are
        // struck alike would all run out of room in the same frame.
        void LookAhead(Group g, int vertices, int indices)
        {
            if (vertices < g.mesh.VertexRoom * NearlyFull && indices < g.mesh.IndexRoom * NearlyFull) return;
            // (As large as they get: the next one is for the rest.)
            if (g.mesh.VertexRoom >= MergedMesh.Corners || g.mesh.IndexRoom >= MergedMesh.Numbers)
            {
                var rest = RestOf(g);
                if (rest.mesh == null) rest.next ??= MergedMesh.Ahead(MergedMesh.Corners, MergedMesh.Numbers, shapes.Coloured);
            }
            else g.next ??= MergedMesh.Ahead(vertices, indices, shapes.Coloured);
        }

        static void Release(Group g)
        {
            MergedMesh.Give(g.mesh);
            MergedMesh.Give(g.next);
            g.mesh = g.next = null;
        }

        // A group nothing has been in for a while gives its memory back (pieces go in and out of the shadowed
        // group as the eye moves, so not at once).
        static void Rest(Group g)
        {
            if (++g.idle != IdleGatherings) return;
            Release(g);
            Forget(g);
        }

        /// <summary>The (first) mesh of one material as the last gathering left it on the graphics card, or null: for the tests.</summary>
        internal Mesh MeshOf(int material, bool shadow)
        {
            int key = KeyOf(material, shadow);
            return key < first.Length && first[key] is { drawn: true } g ? g.mesh.Mesh : null;
        }

        /// <summary>How many meshes the last gathering is in: for the tests.</summary>
        internal int Meshes
        {
            get
            {
                int n = 0;
                foreach (var g in groups) if (g.drawn) n++;
                return n;
            }
        }

        /// <summary>How many corner numbers the last gathering placed in a material: for the tests.</summary>
        internal int IndicesOf(int material)
        {
            int n = 0;
            foreach (var g in groups)
                if (g.material == material && g.drawn)
                    foreach (var e in g.entries.GetSubArray(0, g.count)) n += e.part.indexCount;
            return n;
        }

        /// <summary>Draws what the last gathering placed, and says in how many calls.</summary>
        public int Draw(Material[] materials, ShadowCastingMode shadows, int layer)
        {
            int calls = 0;
            foreach (var g in groups)
            {
                if (!g.drawn) continue;
                var rp = new RenderParams(materials[g.material]) { shadowCastingMode = g.shadow ? shadows : ShadowCastingMode.Off, receiveShadows = true, layer = layer };
                Graphics.RenderMesh(rp, g.mesh.Mesh, 0, Matrix4x4.identity);
                calls++;
            }
            return calls;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var g in groups)
            {
                if (g.entries.IsCreated) g.entries.Dispose();
                if (g.before.IsCreated) g.before.Dispose();
                Forget(g);
                Release(g);
            }
            groups.Clear();
            Array.Clear(first, 0, first.Length);
            Array.Clear(filling, 0, filling.Length);
            card?.Dispose();
            if (placed.IsCreated) placed.Dispose();
            if (work.IsCreated) work.Dispose();
            if (planned.IsCreated) planned.Dispose();
        }

        // Puts each part that moved where it now is: corners, normals and tangents turned as the graphics card
        // would have turned them, and its corner numbers counted from its place in the merged mesh.
        [BurstCompile]
        struct PlaceJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<MergedEntry> entries;
            [ReadOnly] public NativeArray<MergedSource> sources;
            [NativeDisableParallelForRestriction] public NativeArray<MergedVertex> vertices;
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<Color32> colours;
            [NativeDisableParallelForRestriction] public NativeArray<int> indices;
            // (The same parts as before in the same order: only their places are written, not their colours and corner numbers.)
            public bool anew, coloured;

            // (It reads what MergedSource points at, within the part the scan found to be sound.)
            public void Execute(int index)
            {
                var e = entries[index];
                if (e.moved == 0) return;
                var from = sources[e.part.source];
                var m = e.matrix;
                Vector3 a = new(m.m00, m.m10, m.m20), b = new(m.m01, m.m11, m.m21), c = new(m.m02, m.m12, m.m22), at = new(m.m03, m.m13, m.m23);
                // Normals turn with the inverse transpose, which is these three (over the determinant, which only its sign survives of).
                Vector3 na = Vector3.Cross(b, c), nb = Vector3.Cross(c, a), nc = Vector3.Cross(a, b);
                float sign = Vector3.Dot(a, na) < 0f ? -1f : 1f;
                for (int k = 0; k < e.part.vertexCount; k++)
                {
                    var v = from.Corner(e.part.vertex + k);
                    var p = a * v.position.x + b * v.position.y + c * v.position.z + at;
                    var n = (na * v.normal.x + nb * v.normal.y + nc * v.normal.z) * sign;
                    var t = a * v.tangent.x + b * v.tangent.y + c * v.tangent.z;
                    float nl = n.magnitude, tl = t.magnitude;
                    v.position = p;
                    v.normal = nl > 0f ? n / nl : n;
                    if (tl > 0f) t /= tl;
                    v.tangent = new Vector4(t.x, t.y, t.z, v.tangent.w * sign);
                    vertices[e.vertex + k] = v;
                }
                if (!anew) return;
                if (coloured) for (int k = 0; k < e.part.vertexCount; k++) colours[e.vertex + k] = from.Colour(e.part.vertex + k);
                int shift = e.part.shift + e.vertex;
                // A mirrored part is wound the other way round, or it would be drawn inside out.
                for (int k = 0; k < e.part.indexCount; k += 3)
                {
                    int i0 = from.Number(e.part.index + k) + shift, i1 = from.Number(e.part.index + k + 1) + shift, i2 = from.Number(e.part.index + k + 2) + shift;
                    indices[e.index + k] = i0;
                    indices[e.index + k + 1] = sign < 0f ? i2 : i1;
                    indices[e.index + k + 2] = sign < 0f ? i1 : i2;
                }
            }
        }
    }
}
