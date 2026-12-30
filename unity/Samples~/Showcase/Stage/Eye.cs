using UnityEngine;
using UnityEngine.InputSystem;

namespace Rupture.Showcase
{
    /// <summary>
    /// The camera. It circles a point of the bay it is at: the right mouse button turns it, the wheel brings it nearer, and W, A, S and D or the
    /// middle button move the point along the floor. From one bay to the next it flies.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(900)]
    public sealed class Eye : MonoBehaviour
    {
        const float Turn = 0.22f, Walk = 0.55f, Smooth = 9f, Flight = 1.7f;     // degrees a pixel, distances a second, a second, s
        const float Lowest = 0.35f, Nearest = 2.2f, Farthest = 38f;             // m
        const float Sees = 40f;                                                 // degrees, from top to bottom

        const float Down = -12f, Up = 84f;                                      // degrees: how far it looks up from below, and down from above
        const float Step = 0.9f;                                                // of how far off it is, for each notch of the wheel
        const float Aside = 12f, Behind = -16f, Before = 14f;                   // m from the middle of its bay: no farther along the floor

        View home, want, now;
        Pose place = Pose.identity, left;
        float flown = 1f, shake, clock;

        /// <summary>Whether the keys and the mouse move it.</summary>
        internal bool Follows { get; set; } = true;

        /// <summary>The drives of the title; null: it is with a chapter.</summary>
        internal Stroll Strolls { get; set; }

        /// <summary>What it goes behind, with +Z as its front; null: it stays in its bay.</summary>
        internal Transform Rides { get; set; }

        /// <summary>Whoever walks through the hall sees with it; null: nobody does.</summary>
        internal Walker Walker { get; set; }

        /// <summary>Whether it is on its way to another bay.</summary>
        internal bool Flies => flown < 1f;

        /// <summary>How it looks at the bay now.</summary>
        internal View Now => now;

        /// <summary>The camera itself.</summary>
        internal Camera Camera { get; private set; }

        void Awake()
        {
            Camera = GetComponent<Camera>();
            (Camera.fieldOfView, Camera.nearClipPlane, Camera.farClipPlane, Camera.clearFlags) = (Sees, 0.05f, 400f, CameraClearFlags.Skybox);
        }

        /// <summary>Goes to a bay.</summary>
        /// <param name="bay">Where that is.</param>
        /// <param name="view">How it is looked at.</param>
        /// <param name="fly">Flies there; else it is there at once.</param>
        internal void Go(Pose bay, View view, bool fly)
        {
            left = new Pose(transform.position, transform.rotation);
            (place, home, want, now) = (bay, view, view, view);
            flown = fly ? 0f : 1f;
        }

        /// <summary>Back to how the chapter shows it.</summary>
        internal void Home()
        {
            want = home;
            if (Walker) Walker.Home();
        }

        /// <summary>Looks at the bay another way.</summary>
        internal void Look(View view) => want = view;

        /// <summary>Something heavy came down, or went off: it shakes.</summary>
        /// <param name="how">0 not at all, 1 as hard as it does.</param>
        internal void Shake(float how) => shake = Mathf.Min(1f, shake + how);

        /// <summary>Turns, or brings nearer: what the mouse does in this frame.</summary>
        internal void Take(Mouse mouse)
        {
            if (!Follows || Walker) return;
            var moved = mouse.delta.ReadValue();
            float wheel = mouse.scroll.ReadValue().y;
            if (mouse.rightButton.isPressed) want = want.From(want.Yaw - moved.x * Turn, Mathf.Clamp(want.Pitch - moved.y * Turn, Down, Up));
            else if (mouse.middleButton.isPressed) Move(new Vector3(-moved.x, 0f, -moved.y) * (want.Distance * 0.0011f));
            if (wheel != 0f) Nearer(wheel > 0f ? Step : 1f / Step);
        }

        /// <summary>Brings it nearer or farther.</summary>
        /// <param name="share">Of how far off it is.</param>
        internal void Nearer(float share) => want = want.Off(Mathf.Clamp(want.Distance * share, Nearest, Farthest));

        // Along the floor, as the camera is turned. It keeps to its bay.
        void Move(Vector3 by)
        {
            var at = want.At + Quaternion.Euler(0f, -want.Yaw, 0f) * by;
            want = want.To(new Vector3(Mathf.Clamp(at.x, -Aside, Aside), at.y, Mathf.Clamp(at.z, Behind, Before)));
        }

        void LateUpdate()
        {
            float time = Clock.Real;
            clock += time;
            var there = Goes(time);
            shake = Mathf.MoveTowards(shake, 0f, time * 1.6f);
            transform.SetPositionAndRotation(there.position, there.rotation * (Strolls == null ? Shaken() : Quaternion.identity));
            // (Whoever walks sees more to the sides.)
            float sees = Walker && Strolls == null ? Walker.Sees : Sees;
            Camera.fieldOfView = Flies ? Mathf.Lerp(Camera.fieldOfView, sees, flown * flown) : sees;
        }

        Pose Goes(float time)
        {
            if (Strolls != null) return Strolls.Eye;
            if (Walker && !Flies) return Walker.Sight;
            if (Rides) Trail(time);
            else if (Follows) Walks(time);
            now = View.Between(now, want, 1f - Mathf.Exp(-Smooth * time));
            var there = Walker ? Walker.Sight : Placed(now);
            if (!Flies) return there;
            flown = Mathf.Min(1f, flown + time / Flight);
            return Route.Between(left, there, flown * flown * flown * (flown * (flown * 6f - 15f) + 10f));
        }

        // Behind what is driven, and a little to where it turns.
        void Trail(float time)
        {
            var ahead = Quaternion.Inverse(place.rotation) * Rides.forward;
            float turn = Mathf.DeltaAngle(want.Yaw, Mathf.Atan2(-ahead.x, ahead.z) * Mathf.Rad2Deg);
            want = new View(place.In(Rides.position) + Vector3.up * 1.9f, want.Yaw + turn * (1f - Mathf.Exp(-2.6f * time)), Mathf.Clamp(want.Pitch, 6f, 50f), Mathf.Clamp(want.Distance, 7f, 15f));
        }

        void Walks(float time)
        {
            var way = Keys.Way;
            if (way != Vector3.zero) Move(way.normalized * (want.Distance * Walk * time));
            float turn = Keys.Along(Key.LeftArrow, Key.RightArrow), tilt = Keys.Along(Key.DownArrow, Key.UpArrow);
            if (turn != 0f || tilt != 0f) want = want.From(want.Yaw + turn * 70f * time, Mathf.Clamp(want.Pitch + tilt * 40f * time, Down, Up));
        }

        // It stays in the hall and over its floor.
        Pose Placed(View view)
        {
            const float room = 1.2f;
            Vector3 from = place.At(view.Eye), to = place.At(view.At);
            var (west, east) = Hall.Room(place.position.x);
            from = new Vector3(Mathf.Clamp(from.x, west + room, east - room), Mathf.Clamp(from.y, Lowest, Hall.High - 3.6f), Mathf.Clamp(from.z, -Hall.Deep / 2f + room, Hall.Deep / 2f - room));
            return new Pose(from, (to - from).sqrMagnitude < 1e-6f ? place.rotation : Quaternion.LookRotation(to - from));
        }

        Quaternion Shaken()
        {
            float how = shake * shake * 0.012f * Mathf.Rad2Deg, t = clock;
            return Quaternion.Euler(new Vector3(Mathf.Sin(t * 47f) + Mathf.Sin(t * 31f), Mathf.Sin(t * 41f) + Mathf.Sin(t * 27f), 0.5f * Mathf.Sin(t * 37f)) * how);
        }
    }
}
