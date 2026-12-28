using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rupture.Showcase
{
    /// <summary>
    /// Someone who walks through the hall and sees it with their own eyes: the mouse turns the head, W, A, S and D walk, Shift runs. It goes by the time
    /// on the wall, so one can walk round in what stands still.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class Walker : MonoBehaviour
    {
        /// <summary>How much the eyes see from top to bottom, and how much when they look closely, degrees.</summary>
        internal const float Wide = 60f, Close = 24f;

        const float Walks = 3.6f, Runs = 7f, Gathers = 40f;         // m/s, m/s, m/s²
        const float Tall = 1.8f, Eyes = 1.68f, Round = 0.32f;       // m
        const float Turns = 0.09f;                                  // degrees a pixel
        const float Stride = 1.5f;                                  // m, walking; longer at a run
        const float Kicks = 60f;                                    // N, on what lies in the way

        CharacterController body;
        Vector3 pace;
        Vector2 looks, kick;        // degrees: to the right, and up
        Vector3? led;
        float since;                // m walked since the last step
        float foot;                 // how high the eyes take the floor to be: a step up does not throw them up at once
        Pose home;
        float sees = Wide;

        /// <summary>Where the eyes are, and which way they look.</summary>
        internal Pose Sight => new(new Vector3(transform.position.x, foot + Eyes, transform.position.z), Quaternion.Euler(-looks.y - kick.y, looks.x + kick.x, 0f));

        /// <summary>How much they see from top to bottom, degrees.</summary>
        internal float Sees => sees;

        /// <summary>Whether they look closely, over the sights of the gun.</summary>
        internal bool Aims { get; set; }

        /// <summary>How fast they go, 0 to 1 for a run.</summary>
        internal float Pace => new Vector2(pace.x, pace.z).magnitude / Runs;

        /// <summary>A foot comes down: how hard, 0 to 1.</summary>
        internal event Action<float> Stepped;

        /// <summary>What bullets must not strike.</summary>
        internal Collider Body => body;

        /// <summary>Puts someone there.</summary>
        /// <param name="under">What they belong to.</param>
        /// <param name="at">Where they stand; they look along its +Z.</param>
        internal static Walker Put(Transform under, Vector3 at)
        {
            var made = Made.Of<Walker>(under, "Walker", at);
            made.home = new Pose(made.transform.position, made.transform.rotation);
            made.Home();
            return made;
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            (body.height, body.radius, body.center) = (Tall, Round, Vector3.up * (Tall / 2f + 0.02f));
            (body.stepOffset, body.slopeLimit, body.skinWidth, body.minMoveDistance) = (0.4f, 55f, 0.03f, 0f);
        }

        /// <summary>Back to where they stood first.</summary>
        internal void Home()
        {
            (pace, kick, led, Aims, sees) = (Vector3.zero, Vector2.zero, null, false, Wide);
            looks = new Vector2(home.rotation.eulerAngles.y, 0f);
            Stand(home.position);
            foot = home.position.y;
        }

        // (A character controller goes nowhere but by its own steps while it is on.)
        void Stand(Vector3 at)
        {
            body.enabled = false;
            transform.position = at;
            body.enabled = true;
        }

        /// <summary>Everything stands again: whoever was where a wall is now goes back to the line.</summary>
        internal void MakeRoom()
        {
            Physics.SyncTransforms();
            Vector3 low = transform.position + Vector3.up * (Round + 0.45f), high = transform.position + Vector3.up * (Tall - Round);
            body.enabled = false;
            bool stuck = Physics.CheckCapsule(low, high, Round * 0.9f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            body.enabled = true;
            if (stuck) Home();
        }

        /// <summary>Turns the head.</summary>
        /// <param name="moved">How far the mouse went, pixels.</param>
        internal void Look(Vector2 moved)
        {
            led = null;
            Turn(moved * (Turns * sees / Wide));
        }

        void Turn(Vector2 by) => looks = new Vector2(looks.x + by.x, Mathf.Clamp(looks.y + by.y, -80f, 80f));

        /// <summary>Has them look at something, for a film.</summary>
        /// <param name="there">What, in the world.</param>
        internal void LookAt(Vector3 there) => led = there;

        /// <summary>Throws the view up, as a gun does. It comes down by itself.</summary>
        /// <param name="degrees">To the right, and up.</param>
        internal void Kick(Vector2 degrees) => kick += degrees;

        void Update()
        {
            float time = Clock.Real;
            if (led is { } there) Lead(there, time);
            kick = Vector2.Lerp(kick, Vector2.zero, 1f - Mathf.Exp(-9f * time));
            sees = Mathf.Lerp(sees, Aims ? Close : Wide, 1f - Mathf.Exp(-14f * time));
            Walk(time);
        }

        void Lead(Vector3 there, float time)
        {
            var way = there - Sight.position;
            var to = new Vector2(Mathf.Atan2(way.x, way.z), Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude)) * Mathf.Rad2Deg;
            Turn(new Vector2(Mathf.DeltaAngle(looks.x, to.x), to.y - looks.y) * (1f - Mathf.Exp(-6f * time)));
        }

        void Walk(float time)
        {
            var way = Keys.Way + new Vector3(Keys.Along(Key.LeftArrow, Key.RightArrow), 0f, Keys.Along(Key.DownArrow, Key.UpArrow));
            var wanted = Quaternion.Euler(0f, looks.x, 0f) * Vector3.ClampMagnitude(way, 1f) * (Keys.Held(Key.LeftShift) > 0f ? Runs : Walks);
            var level = Vector3.MoveTowards(new Vector3(pace.x, 0f, pace.z), wanted, Gathers * time);
            float falls = body.isGrounded ? -2f : pace.y + Physics.gravity.y * time;
            pace = new Vector3(level.x, falls, level.z);
            var was = transform.position;
            body.Move(pace * time);
            float now = transform.position.y;
            foot = Mathf.Clamp(Mathf.Lerp(foot, now, 1f - Mathf.Exp(-16f * time)), now - 0.5f, now + 0.5f);
            since += body.isGrounded ? Vector3.Distance(was, transform.position) : 0f;
            if (since < Stride * (1f + Pace * 0.5f)) return;
            since = 0f;
            Stepped?.Invoke(Pace);
        }

        // Rubble gives way to a foot; what is heavy hardly does.
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.rigidbody && !hit.rigidbody.isKinematic && hit.moveDirection.y > -0.3f) hit.rigidbody.AddForceAtPosition(hit.moveDirection * Kicks, hit.point);
        }
    }
}
