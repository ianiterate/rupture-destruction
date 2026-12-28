// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>The bones of a skinned mesh that carry the pieces it was cut into, and how they move.</summary>
    sealed class PieceBones
    {
        readonly ObjectSolid solid;
        readonly ObjectCutting cutting;

        Transform[] bones;
        Matrix4x4[] bind;
        // Where the bones were at the last two frames' ends: what a piece is thrown with.
        Vector3[] at, was;
        Quaternion[] turn, turned;
        float time, timeWas;

        /// <summary>Initializes a new instance of the <see cref="PieceBones"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal PieceBones(BreakableObject target)
        {
            solid = target.Solid;
            cutting = target.Cutting;
        }

        /// <summary>Finds the bones of an object that is cut in its rest pose.</summary>
        internal void SetUp()
        {
            if (!solid.restCut) return;
            bones = solid.skinned.bones;
            bind = solid.skinned.sharedMesh.bindposes;
            int n = bones.Length;
            at = new Vector3[n]; was = new Vector3[n]; turn = new Quaternion[n]; turned = new Quaternion[n];
            Read(); Read();
        }

        /// <summary>Notes where the bones are now, and keeps where they were before.</summary>
        internal void Read()
        {
            (at, was) = (was, at);
            (turn, turned) = (turned, turn);
            timeWas = time; time = Time.time;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i]) bones[i].GetPositionAndRotation(out at[i], out turn[i]);
        }

        /// <summary>Per piece: the bone that carries it.</summary>
        internal int[] OfPieces()
        {
            if (cutting.bones != null && cutting.bones.Length == cutting.arrays.Count) return cutting.bones;
            var mesh = solid.skinned.sharedMesh;
            return cutting.bones = RestPose.BonesOf(cutting.arrays, (solid.posed ? solid.posed : mesh).vertices, mesh.boneWeights, solid.Scale);
        }

        int BoneOf(int piece)
        {
            int b = OfPieces()[piece];
            return b >= 0 && b < bones.Length && bones[b] ? b : 0;
        }

        /// <summary>A piece cut in the rest pose goes where its bone has the mesh now.</summary>
        internal void OntoPose(GameObject go, int piece)
        {
            if (!solid.restCut) return;
            int b = BoneOf(piece);
            var m = bones[b].localToWorldMatrix * bind[b];
            go.transform.SetPositionAndRotation(m.GetPosition(), m.rotation);
        }

        /// <summary>What its bone moves a piece with: the bone's own velocity and turning, at the piece's middle (world space).</summary>
        internal void Motion(int piece, Vector3 centre, out Vector3 velocity, out Vector3 spin)
        {
            velocity = spin = Vector3.zero;
            float dt = time - timeWas;
            if (!solid.restCut || dt <= 1e-5f) return;
            int b = BoneOf(piece);
            (turn[b] * Quaternion.Inverse(turned[b])).ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (!float.IsFinite(axis.x)) axis = Vector3.up;
            spin = axis * (angle * Mathf.Deg2Rad / dt);
            velocity = (at[b] - was[b]) / dt + Vector3.Cross(spin, centre - at[b]);
        }

        /// <summary>
        /// With pieces on their bones, what holds the rest up: the pieces on the bone nearest the skeleton's root. What a blow cuts
        /// off from them falls, as it would from a base.
        /// </summary>
        internal bool[] RootPieces(int n)
        {
            var of = OfPieces();
            var skinBones = solid.skinned.bones;
            var depth = new int[n];
            int least = int.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var bone = of[i] >= 0 && of[i] < skinBones.Length ? skinBones[of[i]] : null;
                for (var up = bone; up; up = up.parent) depth[i]++;
                if (bone) least = Mathf.Min(least, depth[i]);
            }
            var result = new bool[n];
            for (int i = 0; i < n; i++) result[i] = depth[i] == least;
            return result;
        }
    }
}
