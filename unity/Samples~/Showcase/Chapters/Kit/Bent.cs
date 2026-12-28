using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// A long thing that bends is also struck as it is bent. Rupture changes only what is drawn of a dentable object, which is enough for a drum. A post
    /// that falls over and lies on its bend would sink into the floor with it: here its collider takes the shape that is seen.
    /// </summary>
    [DefaultExecutionOrder(100)]        // (once its dents are drawn)
    [RequireComponent(typeof(DentableObject), typeof(MeshFilter), typeof(MeshCollider))]
    public sealed class Bent : MonoBehaviour
    {
        MeshFilter drawn;
        MeshCollider solid;
        bool dented;

        void Awake()
        {
            drawn = GetComponent<MeshFilter>();
            solid = GetComponent<MeshCollider>();
            // (Its new shape may reach into what it stands on: it comes out of there slowly, not with a jump.)
            if (solid.attachedRigidbody) solid.attachedRigidbody.maxDepenetrationVelocity = 1f;
            GetComponent<DentableObject>().Dented += (_, _) => dented = true;
        }

        void LateUpdate()
        {
            // (Put back, it is drawn with the mesh it was made with again.)
            if (!dented && solid.sharedMesh == drawn.sharedMesh) return;
            dented = false;
            solid.sharedMesh = null;        // so that it is made anew, also of a mesh it had before
            solid.sharedMesh = drawn.sharedMesh;
        }
    }
}
