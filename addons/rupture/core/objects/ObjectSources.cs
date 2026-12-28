// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>All that breaks with an object as one body: its own mesh, the renderers it is cut together with, and the decoration on it.</summary>
    sealed class ObjectSources
    {
        readonly BreakableObject target;
        readonly Transform transform;
        readonly ObjectSolid solid;

        /// <summary>Something drawn that breaks along: the object's own mesh, one it is cut together with, or decoration.</summary>
        internal struct Drawn
        {
            public Renderer renderer;
            public Mesh mesh;
            public BreakableDecoration mark;
            public bool own;
        }

        /// <summary>What draws it while it is whole.</summary>
        internal Renderer shown;
        /// <summary>A piece that can break again, and a part of a slice, are cut from what the cut before left of the solids.</summary>
        internal CutBody inherited;

        /// <summary>Initializes a new instance of the <see cref="ObjectSources"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectSources(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            solid = target.Solid;
        }

        /// <summary>Whether its pieces keep the look of what they were cut from. (Several meshes cut together always do.)</summary>
        internal bool KeepsSurface => target.keepSurface || target.cutTogether.Exists(Usable);

        /// <summary>Finds what draws it.</summary>
        internal void FindRenderer() => shown = solid.skinned ? solid.skinned : target.GetComponent<MeshRenderer>();

        bool Usable(Renderer r) => r && r.gameObject != target.gameObject && r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh;

        /// <summary>All that breaks with it, the object's own mesh first. (On a skinned mesh, only that.)</summary>
        internal List<Drawn> All(Mesh mesh)
        {
            var sources = new List<Drawn> { new() { renderer = target.GetComponent<Renderer>(), mesh = mesh, own = true } };
            if (!target.TryGetComponent<MeshFilter>(out _)) return sources;
            var had = new HashSet<Renderer> { sources[0].renderer };
            foreach (var r in target.cutTogether)
                if (Usable(r) && r.GetComponent<MeshFilter>().sharedMesh.isReadable && had.Add(r))
                    sources.Add(new Drawn { renderer = r, mesh = r.GetComponent<MeshFilter>().sharedMesh });
            foreach (var mark in target.GetComponentsInChildren<BreakableDecoration>(true))
                foreach (var f in mark.GetComponentsInChildren<MeshFilter>(true))
                    if (Decorates(f, mark, out var r) && had.Add(r)) sources.Add(new Drawn { renderer = r, mesh = f.sharedMesh, mark = mark });
            return sources;
        }

        // Whether a mesh is drawn, and is decoration of this object by this very mark.
        // (The object may be switched off itself while its cut is saved: only what is off below it is left out.)
        bool Decorates(MeshFilter f, BreakableDecoration mark, out MeshRenderer drawn)
        {
            drawn = null;
            return SwitchedOn.Below(transform, f.transform) && f.sharedMesh && f.sharedMesh.isReadable && f.TryGetComponent(out drawn) && drawn.enabled
                && f.GetComponentInParent<BreakableDecoration>(true) == mark && f.GetComponentInParent<BreakableObject>(true) == target;
        }

        /// <summary>The renderers that break along with its own: those cut together with it, and its decoration.</summary>
        internal List<Renderer> Along()
        {
            var list = new List<Renderer>();
            foreach (Drawn s in All(null)) if (!s.own) list.Add(s.renderer);
            return list;
        }

        /// <summary>What it is cut from: the mesh at its real size, and all that breaks along with it.</summary>
        internal CutBody Body(Mesh mesh, Vector3 scale)
        {
            if (inherited != null) return inherited;
            var cut = new CutBody();
            var sources = All(mesh);
            var map = KeepsSurface ? new SurfaceMap.Builder() : null;
            if (map == null)
            {
                cut.solids.Add(new CutBody.Solid { part = solid.Of(mesh, scale, out var bounds) });
                cut.bounds = bounds;
            }
            var toCut = solid.Frame().inverse;
            int count = 0;
            foreach (Drawn s in sources)
            {
                var place = s.own ? Matrix4x4.Scale(scale) : toCut * s.renderer.localToWorldMatrix;
                if (s.mark)
                {
                    int first = count;
                    cut.trims.Add(new CutBody.Trim { triangles = DecorationCutter.Read(s.mesh, place, sub => first + sub), wholeBelow = s.mark.wholeBelow });
                }
                else if (map != null)
                {
                    var placed = new PlacedMesh(s.mesh, place);
                    map.Add(placed, count, AddSolids(cut, placed, count));
                }
                count += s.mesh.subMeshCount;
            }
            for (int i = 0; i < cut.solids.Count; i++) cut.numbers.Add(i);
            if (map != null) LaySurface(cut, map);
            cut.again = target.breakAgain > 0 && cut.Layered;
            return cut;
        }

        // What the pieces take their looks from, and the box round all of its solids.
        void LaySurface(CutBody cut, SurfaceMap.Builder map)
        {
            cut.surface = map.Build((target.closeHoles ? target.sheetThickness : 0f) + Mathf.Max(0f, target.crackWidth));
            cut.bounds = Fracture.BoundsOf(cut.solids[0].part);
            foreach (var each in cut.solids) cut.bounds.Encapsulate(Fracture.BoundsOf(each.part));
        }

        // A mesh's solids: each sub-mesh that is closed by itself, and the rest of them together. Says which each sub-mesh is in.
        int[] AddSolids(CutBody body, PlacedMesh mesh, int firstMaterial)
        {
            var solidOf = new int[mesh.Subs];
            var rest = new MeshSlicer.Part();
            int restAt = -1;
            for (int sub = 0; sub < solidOf.Length; sub++)
            {
                solidOf[sub] = -1;
                var part = new MeshSlicer.Part();
                foreach (int corner in mesh.Triangles(sub)) part.Outside.Add(mesh.Position(corner));
                if (part.Empty) continue;
                if (solidOf.Length > 1 && !MeshSlicer.HasHoles(part)) { solidOf[sub] = Add(part, sub); continue; }
                if (restAt < 0) restAt = Add(rest, sub);
                rest.Outside.AddRange(part.Outside);
                solidOf[sub] = restAt;
            }
            if (restAt >= 0 && target.closeHoles && MeshSlicer.IsOpen(rest)) body.solids[restAt].part = MeshSlicer.Closed(rest, target.sheetThickness, target.shell);
            return solidOf;

            int Add(MeshSlicer.Part part, int sub)
            {
                body.solids.Add(new CutBody.Solid { part = part, material = firstMaterial + sub });
                return body.solids.Count - 1;
            }
        }

        /// <summary>Of the solid it is cut from: an open sheet has its thickness by then.</summary>
        internal float VolumeOf(Mesh mesh) => mesh.isReadable ? MeshSlicer.Volume(solid.skinned ? solid.Of(mesh, solid.Scale, out _) : solid.Shared()) + TogetherVolume() : 0f;

        // The volume of what is cut together with it, m3.
        float TogetherVolume()
        {
            float volume = 0f;
            foreach (var r in target.cutTogether)
            {
                if (!Usable(r)) continue;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (mesh.isReadable) volume += MeshSlicer.Volume(mesh) * Mathf.Abs(r.localToWorldMatrix.determinant);
                else Debug.LogWarning($"{target.name}: the mesh {mesh.name} of {r.name}, in its Cut Together, is not readable, so it does not break along. Tick Read/Write in the mesh's import settings.", target);
            }
            return volume;
        }

        /// <summary>The box round it and all that is cut together with it, in the world.</summary>
        internal Bounds ShownBounds()
        {
            if (!shown) return new Bounds(transform.position, Vector3.zero);
            var bounds = shown.bounds;
            foreach (var r in target.cutTogether) if (Usable(r)) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        /// <summary>
        /// What the look of its pieces and all that breaks along depend on, for the fingerprint of a saved cut. (Nothing when there
        /// is none of it, so cuts saved before there was stay up to date.)
        /// </summary>
        internal void AppendSurface(System.Text.StringBuilder text)
        {
            if (target.keepSurface) text.Append("|surface");
            var toCut = solid.Frame().inverse;
            foreach (Drawn s in All(ShownMesh.OrSkin(target.gameObject)))
            {
                if (s.own) continue;
                text.Append(s.mark ? "|on " : "|with ").Append(s.mesh.name).Append(s.mesh.vertexCount).Append(s.mesh.bounds.ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
                if (s.mark) text.Append(s.mark.wholeBelow.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                text.Append((toCut * s.renderer.localToWorldMatrix).ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
            }
        }
    }
}
