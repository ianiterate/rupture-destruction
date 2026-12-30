using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// The bright streak of a bullet. It flies straight from the muzzle to the first thing on its way and ends there, where the hit is seen.
    /// Where a bullet goes after it was turned aside is not shown: a streak that lies across the target would look like a shot from the side.
    /// </summary>
    public sealed class Tracer : MonoBehaviour
    {
        const float Longest = 5f, Far = 150f, Beyond = 0.1f, Straight = 0.998f, Slowest = 40f;       // m, m, m, the cosine of the most it may turn, m/s

        Rigidbody body;
        MeshRenderer streak;
        Impacts impacts;
        Vector3 begun, way;
        RaycastHit met;
        float speed, gone, end;
        bool meets;

        /// <summary>Gives a bullet its streak.</summary>
        /// <param name="of">The bullet, where it is fired from.</param>
        /// <param name="speed">The way it goes and how fast, m/s.</param>
        /// <param name="impacts">What shows its hits.</param>
        internal static void Give(Rigidbody of, Vector3 speed, Impacts impacts)
        {
            var made = Made.Of<Tracer>(of.transform, "Tracer");
            made.streak = Streak(made.gameObject);
            (made.body, made.impacts, made.begun, made.speed, made.way, made.streak.enabled) = (of, impacts, of.transform.position, speed.magnitude, speed.normalized, false);
            made.Look(0f);
        }

        static MeshRenderer Streak(GameObject on) => new Shape().Turn(Paints.Light(new Color(1f, 0.78f, 0.52f), 14f), new Vector3[] { new(-0.5f, 0.002f), new(0.5f, 0.012f) }, 6).On(on, false);

        /// <summary>Has its look ready before the first shot: one too small to see is there for a moment.</summary>
        /// <param name="under">The eyes it is in sight of.</param>
        internal static void Ready(Transform under)
        {
            var speck = Made.Place(under, "Speck");
            (speck.localPosition, speck.localScale) = (Vector3.forward, Vector3.one * 0.0005f);
            Streak(speck.gameObject);
            Destroy(speck.gameObject, 3f);
        }

        // What it meets next, from so far on.
        void Look(float from)
        {
            meets = Physics.Raycast(begun + way * from, way, out met, Far - from, ~Impacts.Unseen, QueryTriggerInteraction.Ignore);
            end = meets ? from + met.distance : Far;
        }

        void LateUpdate()
        {
            gone += speed * Time.deltaTime;
            while (gone >= end && meets)
            {
                impacts.At(met);
                if (!GoesOn()) { Spent(); return; }
                Look(end + Beyond);
            }

            if (gone >= Far) { Spent(); return; }
            float length = Mathf.Min(Longest, gone);
            streak.enabled = length > 0.3f && speed > Slowest;
            if (!streak.enabled) return;
            transform.SetPositionAndRotation(begun + way * (gone - length / 2f), Quaternion.FromToRotation(Vector3.up, way));
            var parent = transform.parent.lossyScale;
            transform.localScale = new Vector3(1f / parent.x, length / parent.y, 1f / parent.z);
        }

        // Only if what it met has given way, and it flies on as it came.
        bool GoesOn()
        {
            bool gaveWay = !met.collider || !met.collider.enabled || !met.collider.gameObject.activeInHierarchy;
            var now = body.linearVelocity;
            return gaveWay && now.magnitude > Slowest && Vector3.Dot(now.normalized, way) > Straight;
        }

        void Spent() => streak.enabled = enabled = false;
    }
}
