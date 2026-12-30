// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// A bit of a baked piece that a blade went through, in the building's own space. It never changes: a further cut makes two others of it.
    /// </summary>
    sealed class SawnBit
    {
        const float Near = 0.015f;      // m: closer than this two bits touch

        /// <summary>The element it was cut from, wherever it hangs now.</summary>
        internal readonly int element;
        /// <summary>What is drawn of it.</summary>
        internal readonly List<SawnSkin> skins;
        /// <summary>How large it is, m3.</summary>
        internal readonly float volume;
        /// <summary>Its centre of mass.</summary>
        internal readonly Vector3 centre;
        /// <summary>The box round it.</summary>
        internal readonly Bounds bounds;
        /// <summary>The corners it collides with.</summary>
        internal readonly Vector3[] corners;

        readonly MeshSlicer.Part solid;
        readonly List<Plane> faces;     // those that were sawn, facing away from it
        Mesh hull;

        SawnBit(int element, MeshSlicer.Part solid, List<SawnSkin> skins, List<Plane> faces)
        {
            this.element = element;
            this.solid = solid;
            this.skins = skins;
            this.faces = faces;
            volume = MeshSlicer.Volume(solid);
            centre = MeshSlicer.Centroid(solid);
            corners = solid.ToArrays(Matrix4x4.identity).LightHull();
            bounds = new Bounds(solid.Outside[0], Vector3.zero);
            foreach (var p in solid.Outside) bounds.Encapsulate(p);
        }

        /// <summary>A whole piece, as what a blade is about to cut.</summary>
        /// <param name="element">The element it is of.</param>
        /// <param name="skins">What is drawn of it, closed but for what only lies on it.</param>
        /// <returns>Null: there is nothing of it.</returns>
        internal static SawnBit Of(int element, List<SawnSkin> skins)
        {
            var solid = new MeshSlicer.Part();
            foreach (var skin in skins) if (!skin.lies) foreach (var corner in skin.corners) solid.Outside.Add(corner.at);
            return solid.Outside.Count == 0 ? null : new SawnBit(element, solid, skins, new List<Plane>());
        }

        /// <summary>What it collides as.</summary>
        internal Mesh Hull
        {
            get
            {
                if (hull) return hull;
                hull = MeshSlicer.Part.Arrays.HullMesh("Rupture sawn", corners);
                hull.hideFlags = HideFlags.HideAndDontSave;
                Physics.BakeMesh(hull.GetEntityId(), true, HullBaker.Cooking);
                return hull;
            }
        }

        /// <summary>How far it reaches either side of a plane, m. Below 0: it lies on the other side altogether.</summary>
        /// <param name="plane">The plane.</param>
        internal (float before, float behind) Reach(Plane plane)
        {
            float before = float.MinValue, behind = float.MinValue;
            foreach (var p in solid.Outside)
            {
                float far = plane.GetDistanceToPoint(p);
                before = Mathf.Max(before, far);
                behind = Mathf.Max(behind, -far);
            }

            return (before, behind);
        }

        /// <summary>Saws it in two.</summary>
        /// <param name="plane">The middle of the slot.</param>
        /// <param name="slot">How wide that is, m.</param>
        /// <param name="inside">The material its sawn faces show.</param>
        /// <param name="before">What is left on the side the plane faces,</param>
        /// <param name="behind">and on the other.</param>
        /// <returns>False if it cannot be cut there.</returns>
        internal bool Cut(Plane plane, float slot, int inside, out SawnBit before, out SawnBit behind)
        {
            before = behind = null;
            var over = new Plane(plane.normal, plane.distance - (slot * 0.5f));
            var under = new Plane(-plane.normal, -plane.distance - (slot * 0.5f));
            if (!MeshSlicer.Slice(solid, over, out var top, out _) || !MeshSlicer.Slice(solid, under, out var bottom, out _)) return false;
            before = Side(top, over, inside);
            behind = Side(bottom, under, inside);
            return true;
        }

        /// <summary>Takes off what a slot along its edge leaves no more than a sliver of.</summary>
        /// <param name="edge">The edge of the slot, facing what stays.</param>
        /// <param name="inside">The material its sawn face shows.</param>
        /// <returns>What stays, or null if it cannot be cut there.</returns>
        internal SawnBit Trimmed(Plane edge, int inside) => MeshSlicer.Slice(solid, edge, out var kept, out _) ? Side(kept, edge, inside) : null;

        // (from: the edge of the slot, facing this side of it.)
        SawnBit Side(MeshSlicer.Part cut, Plane from, int inside)
        {
            var kept = new List<SawnSkin>(skins.Count + 1);
            foreach (var skin in skins) if (skin.Before(from) is { } part) kept.Add(part);
            if (cut.Inside.Count > 0) kept.Add(Face(cut.Inside, inside));
            cut.Outside.AddRange(cut.Inside);
            cut.Inside.Clear();
            return new SawnBit(element, cut, kept, new List<Plane>(faces) { new Plane(-from.normal, -from.distance) });
        }

        static SawnSkin Face(List<Vector3> triangles, int material)
        {
            var face = new MeshSlicer.Part();
            face.Inside.AddRange(triangles);
            var arrays = face.ToArrays(Matrix4x4.identity);
            var skin = new SawnSkin(material, false, arrays.vertices.Length);
            for (int i = 0; i < arrays.vertices.Length; i++)
                skin.corners.Add(new SawnSkin.Corner { at = arrays.vertices[i], normal = arrays.normals[i], tangent = arrays.tangents[i], uv = arrays.uvs[i] });
            return skin;
        }

        /// <summary>Whether it touches something else, with no slot between them.</summary>
        /// <param name="box">The box round that,</param>
        /// <param name="its">its corners,</param>
        /// <param name="sawn">and that itself, if it was sawn too.</param>
        internal bool Touches(Bounds box, Vector3[] its, SawnBit sawn)
        {
            box.Expand(2f * Near);
            return box.Intersects(bounds) && !Parted(faces, its) && (sawn == null || !Parted(sawn.faces, corners));
        }

        // Whether a sawn face has all of something before it.
        static bool Parted(List<Plane> faces, Vector3[] corners) => faces.Exists(face => System.Array.TrueForAll(corners, p => face.GetDistanceToPoint(p) > 0f));

        /// <summary>Its hull goes.</summary>
        internal void Forget()
        {
            if (!hull) return;
            RubbleGeometry.Forget(hull);
            Disposal.Destroy(hull);
            hull = null;
        }
    }
}
