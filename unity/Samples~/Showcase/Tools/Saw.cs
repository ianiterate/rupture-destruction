using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A disc that spins and cuts: Rupture's blade, and what it looks like. It lies flat, and is moved by whoever has it.</summary>
    public sealed class Saw : MonoBehaviour
    {
        const float Spins = 2180f;      // degrees a second

        Rigidbody body;
        Collider edge;
        Transform disc;
        MeshRenderer drawn;

        /// <summary>What cuts.</summary>
        internal RuptureBlade Blade { get; private set; }

        /// <summary>Whether it is there and spins.</summary>
        internal bool Runs
        {
            get => Blade.enabled;
            set => Blade.enabled = edge.enabled = drawn.enabled = value;
        }

        /// <summary>Whether what it touches is cut. (It may spin and wait.)</summary>
        internal bool Cuts { get => edge.enabled; set => edge.enabled = value; }

        /// <summary>Whether it can be seen; it may stand still then.</summary>
        internal bool Seen { get => drawn.enabled; set => drawn.enabled = value; }

        /// <summary>Puts one there. It does not run yet.</summary>
        /// <param name="under">What it goes under.</param>
        /// <param name="radius">m.</param>
        internal static Saw Put(Transform under, float radius)
        {
            var made = Made.Of<Saw>(under, "Saw");
            made.body = made.gameObject.AddComponent<Rigidbody>();
            (made.body.isKinematic, made.body.useGravity, made.body.interpolation) = (true, false, RigidbodyInterpolation.Interpolate);
            var box = made.gameObject.AddComponent<BoxCollider>();
            (box.isTrigger, box.size, made.edge) = (true, new Vector3(2f * radius, 0.03f, 2f * radius), box);
            made.Blade = made.gameObject.AddComponent<RuptureBlade>();
            (made.Blade.planeAxis, made.Blade.kerfWidth) = (BladeAxis.Y, 0.05f);
            made.drawn = SawMesh.Make(radius, 0.024f).Under(made.transform, "Disc");
            made.disc = made.drawn.transform;
            made.Runs = false;
            return made;
        }

        /// <summary>It is there at once.</summary>
        /// <param name="at">Where, in the world.</param>
        internal void Set(Pose at)
        {
            transform.SetPositionAndRotation(at.position, at.rotation);
            (body.position, body.rotation) = (at.position, at.rotation);
        }

        /// <summary>It goes there in this physics step, and cuts what is on its way.</summary>
        /// <param name="at">Where, in the world.</param>
        internal void Go(Pose at)
        {
            body.MovePosition(at.position);
            body.MoveRotation(at.rotation);
        }

        void Update() { if (Runs) disc.Rotate(0f, Spins * Time.deltaTime, 0f); }
    }
}
