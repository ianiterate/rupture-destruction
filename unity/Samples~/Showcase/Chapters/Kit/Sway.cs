using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A round stone post of five metres that a chain of five bones bends from side to side, in the place of an animation.</summary>
    public sealed class Sway : MonoBehaviour
    {
        const int Bones = 5, Rings = 30, Around = 24;
        const float High = 5f, Foot = 0.42f, Top = 0.3f, Bend = 9f, Period = 2.6f;        // m, m, m, degrees, s

        static Mesh mesh;

        Transform[] bones;

        /// <summary>One that breaks. It waits, switched off, to be put in its place.</summary>
        /// <param name="inside">The look of its broken faces.</param>
        internal static BreakableObject Mast(Material inside)
        {
            var place = new GameObject("Mast");
            place.SetActive(false);
            var bones = new Transform[Bones];
            for (int i = 0; i < Bones; i++)
            {
                bones[i] = Made.Place(i > 0 ? bones[i - 1] : place.transform, $"Bone {i}", i > 0 ? Vector3.up : Vector3.zero);
                var box = bones[i].gameObject.AddComponent<BoxCollider>();
                (box.center, box.size) = (Vector3.up / 2f, new Vector3(0.6f, 1f, 0.6f));
            }

            var skin = place.AddComponent<SkinnedMeshRenderer>();
            (skin.sharedMesh, skin.sharedMaterial, skin.bones, skin.rootBone) = (Post(), Stores.Look("Stone"), bones, bones[0]);
            place.AddComponent<Sway>().bones = bones;
            var made = place.AddComponent<BreakableObject>();
            (made.material, made.inside, made.keepSurface, made.pieces, made.followBones) = (Matters.Named("Concrete"), inside, true, 90, true);
            return made;
        }

        // A point goes with the bones above and below it: half way up a bone's metre with that one alone.
        static Mesh Post()
        {
            if (mesh) return mesh;
            var line = new Vector3[Rings + 3];
            for (int i = 0; i <= Rings; i++) line[i + 1] = new Vector3(High * i / Rings, Mathf.Lerp(Foot, Top, (float)i / Rings));
            line[^1] = new Vector3(High, 0f);
            mesh = new Shape().Turn(Stores.Look("Stone"), line, Around).Make("Mast");
            var weights = System.Array.ConvertAll(mesh.vertices, at =>
            {
                float along = Mathf.Clamp(at.y - 0.5f, 0f, Bones - 1f);
                int low = Mathf.Min((int)along, Bones - 2);
                return new BoneWeight { boneIndex0 = low, weight0 = low + 1 - along, boneIndex1 = low + 1, weight1 = along - low };
            });
            mesh.boneWeights = weights;
            var rest = new Matrix4x4[Bones];
            for (int i = 0; i < Bones; i++) rest[i] = Matrix4x4.Translate(Vector3.down * i);
            mesh.bindposes = rest;
            return mesh;
        }

        void Update()
        {
            float bend = Mathf.Sin(Time.time / Period * Mathf.PI * 2f) * Bend;
            // (The foot stays put.)
            for (int i = 1; i < bones.Length; i++) bones[i].localRotation = Quaternion.AngleAxis(bend, Vector3.forward);
        }
    }
}
