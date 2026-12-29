// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>
    /// Where settled rubble ends up. Loose parts that have come to rest are merged, a batch at a time, into the
    /// mesh of the ground cell they lie in: one renderer and one static collider per cell instead of a body, a
    /// handful of colliders and a draw call per piece. Merged rubble stays for good and costs next to nothing,
    /// so a heap can stay a heap. Its collision mesh is cooked off the main thread; the parts it replaces stay
    /// until it is in place, so nothing resting on them falls through.
    /// <para>One per scene, made on first use. <c>Rupture.Baked.BakedBuilding</c> feeds it by itself
    /// (see its <c>mergeSettledAfter</c>); other code can merge its own rubble with <see cref="Begin"/>.</para>
    /// </summary>
    [AddComponentMenu("Rupture/Rubble Field")]
    [DefaultExecutionOrder(-50)]   // before the buildings, whichever of them was there first
    [HelpURL(Manual.Components + "RubbleField.md")]
    [DisallowMultipleComponent]
    public partial class RubbleField : MonoBehaviour, ISolidLater
    {
        /// <summary>Side of a ground cell, m: rubble lying in one cell shares one mesh.</summary>
        [Tooltip("Side of a ground cell, m: rubble lying in one cell shares one mesh.")]
        public float cellSize = 16f;
        /// <summary>Most triangles of merged rubble kept in the scene. Past it, the oldest batches go, seen and solid alike.</summary>
        [Tooltip("Most triangles of merged rubble kept in the scene. Past it, the oldest batches go, seen and solid alike.")]
        public int maxTriangles = 2000000;
        /// <summary>A cell with more separate batches than this, left alone for a couple of seconds, has its smallest batches joined.</summary>
        [Tooltip("A cell with more separate batches than this, left alone for a couple of seconds, has its smallest batches joined.")]
        public int joinAbove = 4;
        /// <summary>Most triangles joined into one mesh in one go (joining copies them on the main thread).</summary>
        [Tooltip("Most triangles joined into one mesh in one go (joining copies them on the main thread).")]
        public int joinTriangles = 40000;
        /// <summary>Whether merged rubble casts shadows.</summary>
        [Tooltip("Whether merged rubble casts shadows.")]
        public ShadowCastingMode shadows = ShadowCastingMode.On;

        /// <summary>The scene's rubble field (made on first use).</summary>
        public static RubbleField Instance
        {
            get
            {
                if (!instance && Application.isPlaying)
                {
                    instance = FindAnyObjectByType<RubbleField>();
                    if (!instance) instance = new GameObject("Rupture Rubble").AddComponent<RubbleField>();
                    RuptureWorld.Adopt(instance.gameObject);
                }
                return instance;
            }
        }
        static RubbleField instance;

        // The object to move when it has to go to another scene. None before the first use.
        internal static GameObject Root => instance ? instance.transform.root.gameObject : null;

        /// <summary>Triangles of merged rubble in the scene.</summary>
        public static int Triangles => instance ? instance.triangles : 0;
        /// <summary>Renderers the merged rubble is drawn with (one per cell once a cell has been joined).</summary>
        public static int Renderers => instance ? instance.renderers : 0;
        /// <summary>Batches being merged right now (their collision meshes are still being cooked).</summary>
        public static int InFlight => instance ? instance.flying.Count : 0;

        int triangles, renderers;

        bool rehearsed;
        Mesh rehearsal;     // there for half a second

        /// <summary>
        /// Realtime global illumination (measured with URP's Surface Cache GI) takes one long frame, a fifth of a
        /// second on the graphics card, the first time a mesh it has not seen enters a scene after loading. Merged
        /// rubble is such a mesh. This shows it one ahead of time: a speck of the given material at a point (under
        /// a building, say), there for half a second. Call it shortly after a level has loaded; once per scene is enough.
        /// </summary>
        public static void Rehearse(Material material, Vector3 at)
        {
            var field = Instance;
            if (!field || field.rehearsed || !material) return;
            field.rehearsed = true;
            var mesh = field.rehearsal = new Mesh { name = "Rubble rehearsal" };
            mesh.SetVertices(new List<Vector3> { new(0f, 0f, 0f), new(0.02f, 0f, 0f), new(0f, 0f, 0.02f), new(0f, 0.02f, 0f) });
            mesh.SetTriangles(RehearsalTriangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Rubble rehearsal");
            go.transform.SetParent(field.transform, false);
            go.transform.position = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            Destroy(go, 0.5f); Destroy(mesh, 0.6f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        /// <summary>
        /// Read a mesh's vertices ahead of time (as a level loads), so merging rubble drawn with it never has to in
        /// the middle of play. The mesh must be readable. Rubble of a mesh that was not read here is read on first use.
        /// </summary>
        public static void Preload(Mesh mesh) => RubbleGeometry.Preload(mesh);

        static readonly int[] RehearsalTriangles = { 0, 1, 2, 0, 3, 1, 1, 3, 2, 2, 3, 0 };

        // ---- A batch of settled parts on its way into the field ----

        /// <summary>A batch of settled parts being merged into one cell. Made by <see cref="Begin"/>.</summary>
        public sealed class Batch
        {
            internal Vector3 origin; internal long cell;
            internal readonly List<(Mesh mesh, int sub, Material material, Matrix4x4 toWorld, Group group)> parts = new();
            internal readonly List<(Vector3 centre, Quaternion rotation, Vector3 size, int layer, Group group)> boxes = new();
            internal readonly List<(Mesh hull, Matrix4x4 toWorld, int layer, Group group)> hulls = new();
            internal readonly List<Group> groups = new();   // (none: what it brings stays together for good)
            internal Mesh visual; internal Material[] looks;
            internal readonly List<(int layer, Mesh mesh, Group group)> collision = new();
            internal bool onTape;   // of a building that is being recorded: a playback shows it itself
            internal Task cooking; internal Action inPlace; internal int steps;
            /// <summary>Called off: the parts it was to replace have been disturbed. Nothing of it reaches the scene.</summary>
            public bool Cancelled { get; private set; }
            /// <summary>In the scene: the parts it replaces can go.</summary>
            public bool InPlace { get; internal set; }

            /// <summary>Something drawn: one sub-mesh of a mesh, with its material, where it lies.</summary>
            public void Add(Mesh mesh, int subMesh, Material material, Matrix4x4 toWorld)
            {
                if (mesh && material && subMesh >= 0 && subMesh < mesh.subMeshCount) parts.Add((mesh, subMesh, material, toWorld, Last));
            }
            /// <summary>Something solid, as a box.</summary>
            public void AddBox(Vector3 centre, Quaternion rotation, Vector3 size, int layer) => boxes.Add((centre, rotation, size, layer, Last));
            /// <summary>Something solid, as a convex hull (a readable mesh of a few corners).</summary>
            public void AddHull(Mesh hull, Matrix4x4 toWorld, int layer) { if (hull) hulls.Add((hull, toWorld, layer, Last)); }
            /// <summary>Call it off (a part it was to replace has moved again).</summary>
            public void Cancel() => Cancelled = true;

            /// <summary>What is added from now on goes into this group, until the next is begun: it can be taken out of the rubble again by itself.</summary>
            internal void Begin(Group group) => groups.Add(group);

            Group Last => groups.Count > 0 ? groups[^1] : null;
        }

        readonly List<Batch> flying = new();

        /// <summary>Start a batch for the cell a point lies in. Add what is drawn and what is solid, then <see cref="Commit"/>.</summary>
        public Batch Begin(Vector3 at)
        {
            Vector3 middle = new((CellAlong(at.x) + 0.5f) * cellSize, 0f, (CellAlong(at.z) + 0.5f) * cellSize);
            return new Batch { cell = CellOf(at), origin = middle };
        }

        /// <summary>The cell a point lies in, as a key (parts with the same key can share a batch).</summary>
        public long CellOf(Vector3 at) => ((long)CellAlong(at.x) << 32) ^ (uint)CellAlong(at.z);

        int CellAlong(float at) => Mathf.FloorToInt(at / cellSize);

        /// <summary>
        /// Build the batch's meshes and have its collision cooked off the main thread. <paramref name="inPlace"/>
        /// is called in the frame the merged rubble is in the scene: remove the parts it replaces then, not before.
        /// </summary>
        public void Commit(Batch b, Action inPlace)
        {
            using var perf = RupturePerf.Measure("Rubble.Commit");
            b.inPlace = inPlace;
            BuildVisual(b);
            BuildCollision(b);
            var ids = new List<EntityId>();
            foreach (var (_, mesh, _) in b.collision) ids.Add(mesh.GetEntityId());
            b.cooking = ids.Count == 0 ? Task.CompletedTask : Work.Run(() => { foreach (var id in ids) Physics.BakeMesh(id, false); });
            flying.Add(b);
        }

        // With a Rupture World a batch goes in so many steps after it was handed over, however soon its cooking was done:
        // what falls on it later meets it in the same step in every run. Without one it goes in as soon as it is ready.
        const int CookSteps = 10;

        void FixedUpdate()
        {
            if (!RuptureWorld.Repeats) return;
            foreach (var b in flying) b.steps++;
            // (The oldest is always the first that is due.)
            while (flying.Count > 0 && flying[0].steps >= CookSteps)
            {
                var b = flying[0];
                // (Long done, as good as always. A cancelled batch too waits: its meshes may not go under the worker.)
                b.cooking.Wait();
                flying.RemoveAt(0);
                if (b.Cancelled) Discard(b); else Place(b);
            }
            KeepToLimit();
        }

        void Update()
        {
            if (!RuptureWorld.Repeats) { PlaceReady(); KeepToLimit(); }
            Join();
        }

        void PlaceReady()
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var b = flying[i];
                // A cancelled batch too waits for its cooking: its meshes may not be destroyed under the worker.
                if (!b.cooking.IsCompleted) continue;
                flying.RemoveAt(i);
                if (b.Cancelled) Discard(b); else Place(b);
            }
        }

        static void Discard(Batch b)
        {
            Disposal.Destroy(b.visual);
            foreach (var (_, mesh, _) in b.collision) Disposal.Destroy(mesh);
        }

        /// <summary>
        /// Remove all the merged rubble in the scene, and drop what is on its way in: for a level put back as
        /// it started (see <see cref="Baked.BakedBuilding.RestoreAll"/>).
        /// </summary>
        public static void Clear()
        {
            if (!instance) return;
            // A batch still being cooked is discarded when its cooking ends (see Update).
            foreach (var b in instance.flying) b.Cancel();
            instance.RemoveCells();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            foreach (var b in flying)
            {
                try { b.cooking?.Wait(); }
                catch (AggregateException)
                {
                    // Cooked or not, its meshes go.
                }
                Discard(b);
            }
            flying.Clear();
            Disposal.Destroy(rehearsal);
            ForgetCells();
            RubbleGeometry.Clear();
        }
    }
}
