// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Reads what an object is drawn from, to press marks onto it.</summary>
    static class MarkedMesh
    {
        const int MostPoints = 40000;       // a mesh of more is not read for a mark: that would be felt
        const float Near = 0.5f;            // m: what is under a collider and farther from the point than this was not hit

        // Kept for the next mark, so that a burst of them on one wall reads it once. (Not longer than a frame: a mesh can change.)
        static readonly List<Vector3> read = new();
        static Mesh posed, last;
        static int readIn = -1;
        static Vector3[] points;
        static int[] triangles;

        /// <summary>Told before it is looked for what a collider is drawn as: for an engine in which that has to be made ready first. Null: nobody is.</summary>
        internal static System.Action<Collider, Vector3> Seeking { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Disposal.Drop(ref posed);
            Forget();
        }

        /// <summary>What was read is let go of.</summary>
        internal static void Forget()
        {
            last = null; points = null; triangles = null;
            readIn = -1;
        }

        /// <summary>
        /// What a collider is drawn as: what is on its own object, or what the breakable object it is of shows, or the nearest above it.
        /// With none of those, what is under it: a car's body and its wheels, the nearest to the point first.
        /// </summary>
        /// <param name="on">The collider.</param>
        /// <param name="point">Where it is struck, in the world.</param>
        /// <param name="into">Filled with it. Empty: nothing draws it.</param>
        internal static void Shown(Collider on, Vector3 point, List<Renderer> into)
        {
            into.Clear();
            Seeking?.Invoke(on, point);
            if (TryOne(on, out var one)) { into.Add(one); return; }
            foreach (var r in on.GetComponentsInChildren<Renderer>()) if (Draws(r, out one)) into.Add(one);
            into.Sort((a, b) => AwayFrom(a, point).CompareTo(AwayFrom(b, point)));
            for (int i = into.Count - 1; i > 0 && into[i].bounds.SqrDistance(point) > Near * Near; i--) into.RemoveAt(i);
        }

        static bool TryOne(Collider on, out Renderer one)
        {
            if (Draws(on, out one)) return true;
            var breakable = on.GetComponentInParent<BreakableObject>();
            if (breakable && breakable.Sources.shown) { one = breakable.Sources.shown; return true; }
            for (var t = on.transform.parent; t; t = t.parent) if (Draws(t, out one)) return true;
            return false;
        }

        // (Of two that are both round the point, the smaller is the nearer.)
        static float AwayFrom(Renderer one, Vector3 point) => one.bounds.SqrDistance(point) + (one.bounds.size.sqrMagnitude * 1e-6f);

        static bool Draws(Component one, out Renderer by) => one.TryGetComponent(out by) && (by is SkinnedMeshRenderer || (by is MeshRenderer && one.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh));

        /// <summary>The points and triangles something is drawn from now.</summary>
        /// <param name="by">What draws it.</param>
        /// <param name="at">Its points, in its own space.</param>
        /// <param name="corners">Its triangles, three corners each.</param>
        /// <returns>False if it cannot be read, or is too large to.</returns>
        internal static bool Read(Renderer by, out Vector3[] at, out int[] corners)
        {
            at = null; corners = null;
            Mesh mesh;
            if (by is SkinnedMeshRenderer skin)
            {
                if (!skin.sharedMesh || skin.sharedMesh.vertexCount > MostPoints) return false;
                if (!posed) posed = new Mesh { name = "Marks (pose)", hideFlags = HideFlags.HideAndDontSave };
                skin.BakeMesh(posed, true);
                mesh = posed;
            }
            else mesh = by.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
            if (!mesh || !mesh.isReadable || mesh.vertexCount > MostPoints) return false;
            if (mesh != last || mesh == posed || readIn != Time.frameCount)
            {
                mesh.GetVertices(read);
                points = read.ToArray();
                triangles = MeshTriangles.Of(mesh);
                last = mesh;
                readIn = Time.frameCount;
            }

            at = points;
            corners = triangles;
            return true;
        }

        /// <summary>The bone that carries a skinned mesh nearest to a point, and the point's place in the mesh does not matter: a mark is small.</summary>
        /// <param name="skin">What draws it.</param>
        /// <param name="at">Its points as it stands now, in its own space.</param>
        /// <param name="point">The point, in the same space.</param>
        /// <returns>The bone, or the renderer's own transform when there is none.</returns>
        internal static Transform BoneAt(SkinnedMeshRenderer skin, Vector3[] at, Vector3 point)
        {
            int nearest = -1;
            float best = float.PositiveInfinity;
            for (int i = 0; i < at.Length; i++)
            {
                float d = (at[i] - point).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                nearest = i;
            }

            var weights = skin.sharedMesh.boneWeights;
            var bones = skin.bones;
            if (nearest < 0 || nearest >= weights.Length || weights[nearest].boneIndex0 >= bones.Length) return skin.transform;
            var bone = bones[weights[nearest].boneIndex0];
            return bone ? bone : skin.transform;
        }
    }
}
