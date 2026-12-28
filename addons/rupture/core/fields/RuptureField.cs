// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A zone that acts on everything inside it. Pick its shape, how it fades to its edge, when it acts, and what it does: each
    /// effect is a number, and 0 is off. With a wave speed it goes through its zone as a front, as a shockwave does. Several fields
    /// in one place add up.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Field")]
    [DefaultExecutionOrder(TurnOrder.Air)]
    [HelpURL(Manual.Components + "RuptureField.md")]
    public partial class RuptureField : RuptureComponent, IAirflow, ITakesTurns
    {
        static readonly Turns<RuptureField> turns = new();
        int ITakesTurns.Place { get; set; }

        readonly FieldZone zone = new();
        bool fired, justFired;
        int waits, steps;           // physics steps: until it begins, and since then
        // From when until when it blew, for the dust: that goes by frames, and a playback asks for what was.
        float began = float.PositiveInfinity, ended = float.PositiveInfinity;
        int round;
        bool moved;                 // since the last step
        Vector3 wasAt;
        Quaternion wasTurned;

        /// <inheritdoc />
        public override string Hint => shape == FieldShape.Path && transform.childCount == 0
            ? "A path needs points: put empty objects under this one, in the order it should go."
            : fromStart ? "It acts as soon as the scene starts. To set it off yourself, turn From Start off." : "It waits to be set off: by the Fire button here in Play mode, or by Fire() from a script or an event.";

        /// <inheritdoc />
        public override string Status => Acting ? $"Acting on {Moving} loose bodies" : Waiting ? "About to begin" : "Waiting for Fire";

        /// <summary>Whether it acts now.</summary>
        public bool Acting => fired && waits <= 0;

        /// <summary>Whether it was fired, and its <see cref="delay"/> is not over yet.</summary>
        public bool Waiting => fired && waits > 0;

        /// <summary>How many loose bodies it moved, or held, in the last physics step.</summary>
        public int Moving { get; private set; }

        FieldTiming Timing => new(lasts, waveSpeed, waveLength);

        void OnEnable()
        {
            zone.Take(this);
            Airflow.Add(this);
            turns.Add(this);
            RuptureFieldStep.Need();
            round = RuptureWorld.Round;
            Begin();
        }

        void OnDisable()
        {
            Airflow.Remove(this);
            turns.Remove(this);
            Stop();
        }

        void Begin()
        {
            if (fromStart) Fire();
            else Stop();
        }

        /// <summary>
        /// Has it act, after its <see cref="delay"/>: for as long as it <see cref="lasts"/>, or until its wave has gone through its zone.
        /// One that acts already begins anew.
        /// </summary>
        public void Fire()
        {
            fired = justFired = true;
            Firing++;
            steps = 0;
            waits = Mathf.RoundToInt(delay / Time.fixedDeltaTime);
        }

        /// <summary>Has it stop. <see cref="Fire"/> has it act again.</summary>
        public void Stop()
        {
            if (Acting) ended = Time.time;
            fired = false;
            Moving = 0;
            LetGo();
        }

        /// <summary>How strongly it acts on a place in this physics step: 1 is all of what it is set to, 0 nothing. For a game's own things.</summary>
        /// <param name="at">The place, world space.</param>
        public float StrengthAt(Vector3 at) => Acting && zone.Find(at, out var place) ? Strength(at, place, Age, Time.fixedDeltaTime) : 0f;

        // How long it acts already, s. (By its steps, so that it is the same in every round.)
        float Age => steps * Time.fixedDeltaTime;

        float Strength(Vector3 at, in FieldPlace place, float age, float step)
        {
            float share = Timing.Share(place.way, age, step);
            return share > 0f ? share * Fade(at, place, age) : 0f;
        }

        // How strong it is at a place while it acts there.
        float Fade(Vector3 at, in FieldPlace place, float age)
        {
            float strength = FieldFade.Weakened(1f, FieldFade.Closeness(place.off, core), falloff);
            return noise > 0f && strength > 0f ? strength * Mathf.Max(0f, FieldFade.Patch(at / noiseSize, age * noiseSpeed / noiseSize, noise)) : strength;
        }

        void FixedUpdate() => turns.Take();

        void ITakesTurns.TakeTurn()
        {
            zone.Take(this);
            StartAnew();
            // (What is played back is shown as it was: nothing acts on it.)
            if (!fired || RuptureRecorder.AnyPlaying) return;
            if (waits > 0) { waits--; return; }
            if (Timing.IsOver(Age, zone.Length)) { Finish(); return; }
            if (steps == 0) (began, ended) = (Time.time, float.PositiveInfinity);
            FollowPlace();
            Moving = zone.Exists ? Move() : 0;
            if (zone.Exists) Affect();
            steps++;
        }

        void FollowPlace()
        {
            var t = transform;
            moved = steps > 0 && (t.position != wasAt || t.rotation != wasTurned);
            (wasAt, wasTurned) = (t.position, t.rotation);
        }

        // Its time is over: what it set moving in its last steps still goes, and then it stops.
        void Finish()
        {
            waking.Step();
            if (!waking.CanGoOn) Stop();
        }

        // When the level is new again, so is the field. (One that was fired since the last step was fired for the new level.)
        void StartAnew()
        {
            if (round != RuptureWorld.Round && !justFired) Begin();
            round = RuptureWorld.Round;
            justFired = false;
        }

        bool Touches(GameObject one) => string.IsNullOrEmpty(onlyTag) || one.CompareTag(onlyTag);
    }
}
