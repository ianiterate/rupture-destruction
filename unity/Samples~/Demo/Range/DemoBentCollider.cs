using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// A long thing that bends collides as it is bent. A <see cref="DentableObject"/> changes only what is drawn, which is enough
    /// for a car or a drum. A bar that falls over and lies on its bend would sink into the ground with it: here its collider takes
    /// the shape that is drawn.
    /// </summary>
    [DefaultExecutionOrder(100)]        // (once its dents are drawn)
    [RequireComponent(typeof(DentableObject), typeof(MeshFilter), typeof(MeshCollider))]
    public class DemoBentCollider : MonoBehaviour
    {
        MeshFilter drawn;
        MeshCollider solid;
        bool isDented;

        void Awake()
        {
            drawn = GetComponent<MeshFilter>();
            solid = GetComponent<MeshCollider>();
            // (Its new shape may reach into what it stands on: it comes out of there slowly, not with a jump.)
            if (solid.attachedRigidbody) solid.attachedRigidbody.maxDepenetrationVelocity = 1f;
            GetComponent<DentableObject>().Dented += (_, _) => isDented = true;
        }

        void LateUpdate()
        {
            // (Put back, it is drawn with the mesh it was made with again.)
            if (!isDented && solid.sharedMesh == drawn.sharedMesh) return;
            isDented = false;
            solid.sharedMesh = null;        // so that it is made anew, also of a mesh it had before
            solid.sharedMesh = drawn.sharedMesh;
        }
    }
}
