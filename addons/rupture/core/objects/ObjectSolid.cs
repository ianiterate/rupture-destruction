// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>The solid an object is broken from: its mesh as it is now, in the pose it holds, at its real size and with its holes closed.</summary>
    sealed class ObjectSolid
    {
        readonly BreakableObject target;
        readonly Transform transform;

        /// <summary>What has its mesh. Null: it is a skinned mesh, or has none.</summary>
        internal MeshFilter filter;
        /// <summary>What has its mesh when it is a skinned (animated) one.</summary>
        internal SkinnedMeshRenderer skinned;
        /// <summary>Its mesh without the dents in it, as long as it is drawn with them. Null: it is drawn as it was made.</summary>
        internal Mesh undented;
        /// <summary>A skinned mesh in the pose it held when it was struck.</summary>
        internal Mesh posed;
        /// <summary>Cut in the rest pose: the pieces are in the mesh's own space, and each is carried by one bone.</summary>
        internal bool restCut, skinSized;
        Vector3 skinScale = Vector3.one;
        /// <summary>The volume it was given with its mesh, m3: a part of a cut knows it already. 0: it is worked out.</summary>
        internal float presetVolume;
        /// <summary>Its volume, m3.</summary>
        internal float volume;
        /// <summary>A part made by a slice keeps its solid, so slicing it again reads no mesh.</summary>
        internal MeshSlicer.Part slicedSolid;
        /// <summary>
        /// The solid of a mesh is read once and kept for whoever shares it (a row of columns): reading it costs as much as a cut,
        /// and a slice changes nothing in it. Kept for this play only, and read again if the mesh has changed its size or its count
        /// since.
        /// </summary>
        internal static readonly Dictionary<(EntityId mesh, Vector3 scale, bool close, float sheet, bool shell), (int vertices, Bounds bounds, MeshSlicer.Part solid)> Solids = new();
        const int SolidsKept = 32;

        /// <summary>Initializes a new instance of the <see cref="ObjectSolid"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectSolid(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
        }

        /// <summary>The mesh it is cut from (a posed mesh is baked without its scale, so it is drawn at the object's own).</summary>
        internal Mesh Source
        {
            get
            {
                if (posed) return posed;
                if (target.meltable && target.meltable.Melted > 0f && !target.IsBroken) return target.meltable.Rest;
                if (filter) return undented ? undented : filter.sharedMesh;
                return skinned ? skinned.sharedMesh : null;
            }
        }

        /// <summary>The size it is cut at.</summary>
        internal Vector3 Scale => skinSized && !posed ? skinScale : transform.lossyScale;

        /// <summary>Its mesh, and of a skinned one whether it is cut in its rest pose and at what size.</summary>
        internal void FindMesh()
        {
            filter = target.GetComponent<MeshFilter>();
            skinned = filter ? null : target.GetComponent<SkinnedMeshRenderer>();
            restCut = skinned && target.skinnedCut == SkinnedCut.Ahead && RestPose.Has(skinned);
            if (!restCut) return;
            skinScale = RestPose.Scale(skinned);
            skinSized = true;
        }

        /// <summary>The mesh an object is cut from ahead of any blow, and the size it is cut at. False: it has none.</summary>
        internal bool CutSource(out Mesh mesh, out Vector3 scale)
        {
            scale = transform.lossyScale;
            skinSized = false;
            if (target.TryGetComponent<MeshFilter>(out var f)) { mesh = undented ? undented : f.sharedMesh; return mesh; }
            mesh = null;
            if (target.skinnedCut != SkinnedCut.Ahead || !target.TryGetComponent<SkinnedMeshRenderer>(out var skin) || !RestPose.Has(skin)) return false;
            mesh = skin.sharedMesh;
            scale = skinScale = RestPose.Scale(skin);
            return skinSized = true;
        }

        /// <summary>A skinned mesh that is not cut in its rest pose is cut in the one it holds when struck.</summary>
        internal void Pose()
        {
            posed = new Mesh { name = target.name + " posed" };
            skinned.BakeMesh(posed, true);   // true: in its own space without its scale (Unity names this the other way round)
            volume = MeshSlicer.Volume(posed) * Mathf.Abs(Scale.x * Scale.y * Scale.z);
        }

        /// <summary>The pose it was struck in is not needed any more.</summary>
        internal void ForgetPose() => Disposal.Drop(ref posed);

        /// <summary>Its shape is another from here on: what was read of its mesh is not it any more.</summary>
        internal void ForgetShape()
        {
            Solids.Clear();
            slicedSolid = null;
        }

        /// <summary>The mesh as it is broken: at its real size, its holes filled when asked, and its bounds to match.</summary>
        internal MeshSlicer.Part Of(Mesh mesh, Vector3 scale, out Bounds bounds)
        {
            var part = Scaled(MeshSlicer.FromMesh(mesh), scale);
            bounds = Geometry.Scaled(mesh.bounds, scale);
            if (!target.closeHoles || !MeshSlicer.IsOpen(part)) return part;
            part = MeshSlicer.Closed(part, target.sheetThickness, target.shell);
            bounds = Fracture.BoundsOf(part);
            return part;
        }

        /// <summary>Its solid, shared with every object of the same mesh, size and way of closing it.</summary>
        internal MeshSlicer.Part Shared()
        {
            var mesh = Source;
            var key = (mesh.GetEntityId(), Scale, target.closeHoles, target.sheetThickness, target.shell);
            if (Solids.TryGetValue(key, out var kept) && kept.vertices == mesh.vertexCount && kept.bounds == mesh.bounds) return kept.solid;
            if (Solids.Count >= SolidsKept) Solids.Clear();
            var solid = Of(mesh, Scale, out _);
            // (Whether it is one island is worked out here once, so no cut of it has to look.)
            MeshSlicer.Islands(solid);
            Solids[key] = (mesh.vertexCount, mesh.bounds, solid);
            return solid;
        }

        // A part at its real size: its points scaled, its triangles turned back if the scale mirrors it.
        static MeshSlicer.Part Scaled(MeshSlicer.Part part, Vector3 scale)
        {
            var result = new MeshSlicer.Part();
            bool mirrored = scale.x * scale.y * scale.z < 0f;
            for (int s = 0; s < 2; s++)
            {
                var from = part.tris[s];
                var to = result.tris[s];
                to.Capacity = from.Count;
                for (int i = 0; i + 2 < from.Count; i += 3)
                {
                    Vector3 a = Vector3.Scale(from[i], scale), b = Vector3.Scale(from[i + 1], scale), c = Vector3.Scale(from[i + 2], scale);
                    to.Add(a);
                    if (mirrored) { to.Add(c); to.Add(b); }
                    else { to.Add(b); to.Add(c); }
                }
            }
            return result;
        }

        /// <summary>The space the mesh is cut in: where the object is and how it is turned, at real size.</summary>
        internal Matrix4x4 Frame() => Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
    }
}
