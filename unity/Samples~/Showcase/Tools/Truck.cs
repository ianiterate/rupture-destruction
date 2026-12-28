using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A wheel dozer that is driven with the keys. It breaks what it runs into by its own weight and speed. Its front is +Z.</summary>
    public sealed class Truck : MonoBehaviour
    {
        const float Sharpest = 30f, Radius = 0.66f, Travel = 0.25f, Settle = 0.62f;       // degrees, m, m, of the way a second

        static readonly Vector3[] corners = { new(-1.12f, 0f, 1.45f), new(1.12f, 0f, 1.45f), new(-1.12f, 0f, -1.45f), new(1.12f, 0f, -1.45f) };

        readonly WheelCollider[] wheels = new WheelCollider[corners.Length];
        readonly Transform[] seen = new Transform[corners.Length];
        readonly float[] rolled = new float[corners.Length];
        TruckTool by;
        Rigidbody body;
        Hum idles, pulls;
        float turned;

        /// <summary>Puts one there.</summary>
        /// <param name="under">What it goes under.</param>
        /// <param name="by">What it is set to.</param>
        /// <param name="at">Where it stands, in the world.</param>
        internal static Truck Put(Transform under, TruckTool by, Pose at)
        {
            var place = Made.Place(under, "Truck").gameObject;
            place.SetActive(false);
            place.transform.SetPositionAndRotation(at.position, at.rotation);
            var made = place.AddComponent<Truck>();
            made.by = by;
            made.Build();
            place.SetActive(true);
            made.body.centerOfMass = new Vector3(0f, 0.75f, 0f);
            return made;
        }

        void Build()
        {
            body = gameObject.AddComponent<Rigidbody>();
            (body.mass, body.interpolation) = (by.mass, RigidbodyInterpolation.Interpolate);
            Hull(new Vector3(0f, 1.25f, -0.35f), new Vector3(2f, 1.2f, 4.2f));
            Hull(new Vector3(0f, 2.25f, 0.1f), new Vector3(1.7f, 1.1f, 1.4f));
            Hull(new Vector3(0f, 0.85f, 2.6f), new Vector3(2.9f, 1.2f, 0.35f));
            TruckLook.Dress(transform);
            for (int i = 0; i < corners.Length; i++) Roll(i);
            var strikes = gameObject.AddComponent<RuptureProjectile>();
            (strikes.vehicle, strikes.drivesOver, strikes.headroom) = (true, by.drivesOver, by.headroom);
            (idles, pulls) = (Hum.Put(transform, "engine_idle", 0.4f), Hum.Put(transform, "engine_drive", 0.55f, 0.35f));
        }

        void Hull(Vector3 at, Vector3 size)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            (box.center, box.size) = (at, size);
        }

        void Roll(int which)
        {
            var wheel = Made.Of<WheelCollider>(transform, "Wheel", corners[which] + Vector3.up * (Radius + Travel / 2f));
            (wheel.radius, wheel.suspensionDistance, wheel.mass, wheel.forceAppPointDistance) = (Radius, Travel, by.mass * 0.012f, 0.3f);
            wheel.suspensionSpring = new JointSpring { spring = by.mass * 28f, damper = by.mass * 3.7f, targetPosition = 0.5f };
            WheelFrictionCurve along = wheel.forwardFriction, aside = wheel.sidewaysFriction;
            (along.stiffness, aside.stiffness) = (2f, 1.6f);
            (wheel.forwardFriction, wheel.sidewaysFriction) = (along, aside);
            (wheels[which], seen[which]) = (wheel, TruckWheel.Put(transform, Radius, corners[which].x < 0f));
        }

        /// <summary>It is left: its engine stops.</summary>
        internal void Park()
        {
            Drive(0f, 0f, 1f);
            idles.Strength = pulls.Strength = 0f;
        }

        /// <summary>Drives it, a physics step.</summary>
        /// <param name="ahead">1 full ahead, -1 back.</param>
        /// <param name="aside">1 to its right, -1 to its left.</param>
        /// <param name="step">How long that step is, s.</param>
        internal void Drive(float ahead, float aside, float step)
        {
            float pace = Vector3.Dot(body.linearVelocity, transform.forward), pull = Mathf.Abs(ahead), fast = Mathf.Abs(pace) / by.topSpeed;
            (idles.Strength, pulls.Strength) = (1f - 0.6f * pull, Mathf.Max(pull * 0.8f, Mathf.Min(1f, fast) * 0.6f));
            pulls.Pitch = Mathf.MoveTowards(pulls.Pitch, 0.8f + 0.45f * Mathf.Min(1f, fast), step);
            bool against = ahead * pace < 0f && Mathf.Abs(pace) > 1f;
            turned = Mathf.MoveTowards(turned, aside * Sharpest * Mathf.Lerp(1f, 0.35f, fast), 92f * step);
            float force = against ? 0f : ahead * by.power * 1000f * Mathf.Clamp01(1.2f - fast) / wheels.Length;
            float brake = against ? by.mass * 1.6f : ahead == 0f ? by.mass * 0.25f : 0f;
            for (int i = 0; i < wheels.Length; i++)
            {
                var wheel = wheels[i];
                (wheel.motorTorque, wheel.brakeTorque, wheel.steerAngle) = (force * Radius, brake, i < 2 ? turned : 0f);
            }

            // (It stays on its wheels: rubble under one side does not roll it over.)
            var upright = Vector3.Cross(transform.up, Vector3.up);
            body.AddTorque((upright * 9f - new Vector3(body.angularVelocity.x, 0f, body.angularVelocity.z) * 2f) * (by.mass * Settle));
        }

        // The wheels as they are seen: as high as their springs let them, turned as they are steered and rolled.
        void Update()
        {
            for (int i = 0; i < wheels.Length; i++)
            {
                wheels[i].GetWorldPose(out var at, out _);
                float high = Vector3.Dot(at - body.position, body.rotation * Vector3.up);
                rolled[i] = Mathf.Repeat(rolled[i] + wheels[i].rpm * 6f * Time.deltaTime, 360f);
                var there = new Vector3(corners[i].x, Mathf.Lerp(seen[i].localPosition.y, high, 1f - Mathf.Exp(-30f * Time.deltaTime)), corners[i].z);
                seen[i].SetLocalPositionAndRotation(there, Quaternion.Euler(0f, wheels[i].steerAngle, 0f) * Quaternion.Euler(rolled[i], 0f, 0f));
            }
        }
    }
}
