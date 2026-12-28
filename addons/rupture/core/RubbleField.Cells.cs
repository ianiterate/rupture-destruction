// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    // The merged rubble that is in the scene, by the cell of ground it lies in.
    public partial class RubbleField
    {
        const float JoinAfter = 2f;       // seconds a cell is left alone before what lies in it is joined
        const float JoinAgain = 0.3f;     // and between one join and the next in the same cell

        // What one batch put there, or several since joined: what is drawn, and what is solid.
        sealed class Chunk
        {
            public Mesh mesh;             // (none: nothing of it is drawn)
            public MeshFilter filter;
            public MeshRenderer renderer;
            public int triangles, order;
            public readonly List<(GameObject host, Mesh mesh)> solid = new();
        }

        sealed class Cell
        {
            public Transform root;
            public readonly List<Chunk> chunks = new();
            public readonly List<(MeshRenderer renderer, float since)> onTape = new();
            public float touched;
        }

        readonly Dictionary<long, Cell> cells = new();
        readonly List<Chunk> joining = new();
        int order;

        void Place(Batch b)
        {
            using var perf = RupturePerf.Measure("Rubble.Place");
            if (!cells.TryGetValue(b.cell, out var cell))
            {
                cells[b.cell] = cell = new Cell { root = Child(transform, "Rubble cell").transform };
                cell.root.position = b.origin;
            }
            cell.touched = Time.time;
            var chunk = new Chunk { order = order++ };
            if (b.visual) Show(chunk, b, cell);
            foreach (var (layer, mesh) in b.collision)
            {
                var host = Child(cell.root, "Rubble collision");
                host.layer = layer;
                host.AddComponent<MeshCollider>().sharedMesh = mesh;
                chunk.solid.Add((host, mesh));
            }
            cell.chunks.Add(chunk);
            b.InPlace = true;
            b.inPlace?.Invoke();
        }

        static GameObject Child(Transform of, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(of, false);
            return go;
        }

        void Show(Chunk chunk, Batch b, Cell cell)
        {
            var go = Child(cell.root, "Rubble");
            chunk.mesh = b.visual;
            chunk.filter = go.AddComponent<MeshFilter>();
            chunk.filter.sharedMesh = b.visual;
            chunk.renderer = go.AddComponent<MeshRenderer>();
            chunk.renderer.sharedMaterials = b.looks;
            chunk.renderer.shadowCastingMode = shadows;
            chunk.renderer.lightProbeUsage = LightProbeUsage.Off;   // no probe is looked up per renderer: ambient is the scene's own, shared
            for (int s = 0; s < b.visual.subMeshCount; s++) chunk.triangles += (int)(b.visual.GetIndexCount(s) / 3);
            if (b.onTape) cell.onTape.Add((chunk.renderer, Time.time));
            triangles += chunk.triangles;
            renderers++;
        }

        // A cell that has gathered several batches and been left alone has them joined into one mesh: one renderer per cell.
        void Join()
        {
            float now = Time.time;
            foreach (var cell in cells.Values)
            {
                if (!MayJoin(cell, now)) continue;
                using var perf = RupturePerf.Measure("Rubble.Join");
                PickToJoin(cell);
                // (Nothing in it is small enough: it is not looked at again until more comes.)
                if (joining.Count < 2) { cell.touched = now + 1e6f; continue; }
                JoinPicked(cell);
                cell.touched = now - JoinAfter + JoinAgain;   // the next join of this cell, if it still has too many, a few frames on
                return;                                       // one join a frame
            }
        }

        bool MayJoin(Cell cell, float now)
        {
            if (cell.onTape.Count > 0)
            {
                // (Joined, what was merged since a recording began could not be told from what was there before.)
                float recorded = RuptureRecorder.Earliest;
                cell.onTape.RemoveAll(t => t.since < recorded || !t.renderer);
                if (cell.onTape.Count > 0) return false;
            }
            if (cell.chunks.Count <= joinAbove || now - cell.touched < JoinAfter) return false;
            int drawn = 0;
            foreach (var chunk in cell.chunks) if (chunk.mesh) drawn++;
            return drawn > joinAbove;
        }

        // Joining copies every vertex, on the main thread: only as much at a time as a frame can spare.
        // The smallest batches go together first; a cell of a great heap ends as a few large meshes.
        void PickToJoin(Cell cell)
        {
            joining.Clear();
            cell.chunks.Sort((x, y) => x.triangles != y.triangles ? x.triangles.CompareTo(y.triangles) : x.order.CompareTo(y.order));
            int sum = 0;
            foreach (var chunk in cell.chunks)
            {
                if (!chunk.mesh) continue;
                sum += chunk.triangles;
                if (sum > joinTriangles) break;
                joining.Add(chunk);
            }
        }

        // The first of them takes in the others.
        void JoinPicked(Cell cell)
        {
            var into = joining[0];
            var joined = JoinedMesh(out var worn);
            Destroy(into.mesh);
            into.mesh = into.filter.sharedMesh = joined;
            into.renderer.sharedMaterials = worn;
            for (int i = 1; i < joining.Count; i++)
            {
                var other = joining[i];
                into.triangles += other.triangles;
                into.order = Mathf.Max(into.order, other.order);
                into.solid.AddRange(other.solid);
                Destroy(other.mesh);
                Destroy(other.filter.gameObject);
                cell.chunks.Remove(other);
                renderers--;
            }
            joining.Clear();
        }

        // One mesh of all that is picked, with a sub-mesh for each material.
        Mesh JoinedMesh(out Material[] worn)
        {
            var found = new List<Material>();
            var parts = new List<List<CombineInstance>>();
            foreach (var chunk in joining)
            {
                var own = chunk.renderer.sharedMaterials;
                for (int s = 0; s < own.Length; s++)
                {
                    int slot = found.IndexOf(own[s]);
                    if (slot < 0) { slot = found.Count; found.Add(own[s]); parts.Add(new List<CombineInstance>()); }
                    parts[slot].Add(new CombineInstance { mesh = chunk.mesh, subMeshIndex = s, transform = Matrix4x4.identity });
                }
            }
            var ofMaterial = new CombineInstance[parts.Count];
            for (int s = 0; s < ofMaterial.Length; s++)
            {
                var one = NewMesh("Rubble of one material");
                one.CombineMeshes(parts[s].ToArray(), true, false);
                ofMaterial[s] = new CombineInstance { mesh = one, transform = Matrix4x4.identity };
            }
            var joined = NewMesh("Rubble");
            joined.CombineMeshes(ofMaterial, false, false);
            joined.RecalculateBounds();
            foreach (var one in ofMaterial) Destroy(one.mesh);
            worn = found.ToArray();
            return joined;
        }

        // Past the limit the oldest go, one after another.
        void KeepToLimit()
        {
            while (triangles > maxTriangles && DropOldest())
            {
                // Each pass drops one.
            }
        }

        bool DropOldest()
        {
            Cell from = null;
            Chunk oldest = null;
            foreach (var cell in cells.Values)
                foreach (var chunk in cell.chunks)
                    if (oldest == null || chunk.order < oldest.order) { oldest = chunk; from = cell; }
            if (oldest == null) return false;
            from.chunks.Remove(oldest);
            // (What is solid of it goes with what is seen: nothing stands on rubble that is not there.)
            if (oldest.filter) TakeOut(oldest.filter.gameObject);
            foreach (var (host, _) in oldest.solid) TakeOut(host);
            DestroyMeshes(oldest);
            return true;
        }

        void RemoveCells()
        {
            foreach (var cell in cells.Values) if (cell.root) TakeOut(cell.root.gameObject);
            ForgetCells();
        }

        // (Out of the scene now, not at the end of the frame.)
        static void TakeOut(GameObject go)
        {
            go.SetActive(false);
            Destroy(go);
        }

        void ForgetCells()
        {
            foreach (var cell in cells.Values)
                foreach (var chunk in cell.chunks) DestroyMeshes(chunk);
            cells.Clear();
        }

        // The rubble's meshes are hidden from Unity's own clean-up between scenes: they go with what they are the mesh of.
        void DestroyMeshes(Chunk chunk)
        {
            if (chunk.mesh)
            {
                triangles -= chunk.triangles;
                renderers--;
                Destroy(chunk.mesh);
            }
            foreach (var (_, mesh) in chunk.solid) Destroy(mesh);
        }

        // While a recording is played back, the rubble that was merged since it began is drawn by the buildings.
        internal static void HideFrom(float time)
        {
            if (!instance) return;
            foreach (var cell in instance.cells.Values)
                foreach (var (renderer, since) in cell.onTape) if (renderer) renderer.enabled = since < time;
        }
    }
}
