using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What the mouse points at.</summary>
    readonly struct Aim
    {
        const float Far = 60f, Reach = 150f;

        /// <summary>Where the camera is.</summary>
        internal readonly Vector3 From;

        /// <summary>The way from it through the mouse.</summary>
        internal readonly Vector3 Way;

        /// <summary>What it meets, or a point far off.</summary>
        internal readonly Vector3 Point;

        /// <summary>The way the surface there faces.</summary>
        internal readonly Vector3 Side;

        /// <summary>What it is; null: it meets nothing.</summary>
        internal readonly Collider On;

        // (Every layer: thin loose pieces and dents are on layers of Rupture's own.)
        Aim(Ray ray)
        {
            (From, Way) = (ray.origin, ray.direction);
            bool met = Physics.Raycast(ray, out var hit, Reach, ~0, QueryTriggerInteraction.Ignore);
            (Point, Side, On) = met ? (hit.point, hit.normal, hit.collider) : (From + Way * Far, -Way, null);
        }

        /// <summary>Reads it.</summary>
        /// <param name="eye">The camera.</param>
        /// <param name="mouse">Where the mouse is on screen.</param>
        internal static Aim Of(Camera eye, Vector2 mouse) => new(eye.ScreenPointToRay(mouse));

        /// <summary>The same for the middle of the view.</summary>
        internal static Aim Ahead(Camera eye) => new(new Ray(eye.transform.position, eye.transform.forward));

        /// <summary>The same from the camera to a point, for a film.</summary>
        internal static Aim At(Camera eye, Vector3 point) => new(new Ray(eye.transform.position, point - eye.transform.position));

        /// <summary>Whether it meets anything.</summary>
        internal bool Met => On;

        /// <summary>To the right, along the floor.</summary>
        internal Vector3 Right => Vector3.Cross(Vector3.up, Way).normalized;

        /// <summary>The way it looks, along the floor.</summary>
        internal Vector3 Flat => new Vector3(Way.x, 0f, Way.z) is { sqrMagnitude: > 1e-6f } flat ? flat.normalized : Vector3.forward;

        /// <summary>How something stands on the surface there.</summary>
        internal Quaternion Upright => Mathf.Abs(Side.y) > 0.99f ? Quaternion.identity : Quaternion.FromToRotation(Vector3.up, Side);
    }
}
