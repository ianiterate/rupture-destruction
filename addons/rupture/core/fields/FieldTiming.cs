// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>When a <see cref="RuptureField"/> acts where: for how long, and how its wave goes through its zone.</summary>
    readonly struct FieldTiming
    {
        readonly float lasts;       // s, 0: until it is stopped
        readonly float speed;       // m/s, 0: everywhere at once
        readonly float length;      // m behind the front that it acts on, 0: on all that is behind it

        /// <summary>Initializes a new instance of the <see cref="FieldTiming"/> struct.</summary>
        /// <param name="lasts">How long the field acts, s. 0: until it is stopped.</param>
        /// <param name="speed">How fast its wave goes, m/s. 0: it acts everywhere at once.</param>
        /// <param name="length">How long the wave is, m. 0: it acts on all that is behind the front.</param>
        internal FieldTiming(float lasts, float speed, float length) => (this.lasts, this.speed, this.length) = (lasts, speed, length);

        /// <summary>
        /// How much of a step the field acts somewhere, 0 to 1. A quick wave passes a place in less than a step: all the steps
        /// together still give it just the time that the wave takes, wherever the steps fall.
        /// </summary>
        /// <param name="way">How far the wave has come when it gets there, m.</param>
        /// <param name="age">How long the field acts already as the step begins, s. Below zero: it waits.</param>
        /// <param name="step">How long the step is, s.</param>
        internal float Share(float way, float age, float step)
        {
            var (from, until) = At(way);
            // (Told apart from a part of a step, for age + step - age is not quite step.)
            return from <= age && until >= age + step ? 1f : Mathf.Clamp01((Mathf.Min(age + step, until) - Mathf.Max(age, from)) / step);
        }

        /// <summary>How long it acts on a place in all, s. Without end: until it is stopped.</summary>
        /// <param name="way">How far the wave has come when it gets there, m.</param>
        internal float Seconds(float way)
        {
            var (from, until) = At(way);
            return Mathf.Max(0f, until - from);
        }

        /// <summary>Whether it may act, within a time, anywhere between two places.</summary>
        /// <param name="nearest">How far the wave has come at the nearer one, m.</param>
        /// <param name="furthest">And at the other.</param>
        /// <param name="age">How long the field acts already, s.</param>
        /// <param name="step">How long that time is, s.</param>
        internal bool IsBetween(float nearest, float furthest, float age, float step) => At(Mathf.Max(0f, nearest)).from < age + step && At(furthest).until > age;

        /// <summary>When it has done all it does, s from its beginning. Without end: when it is stopped.</summary>
        /// <param name="furthest">How far its wave goes, m.</param>
        internal float Ends(float furthest) => At(furthest).until;

        /// <summary>Whether it has done all it does.</summary>
        /// <param name="age">How long it acts already, s.</param>
        /// <param name="furthest">How far its wave goes, m.</param>
        internal bool IsOver(float age, float furthest) => age >= At(furthest).until || (lasts > 0f && age >= lasts);

        // From when until when it acts on a place, s from its beginning.
        (float from, float until) At(float way)
        {
            float from = speed > 0f ? way / speed : 0f;
            float until = speed > 0f && length > 0f ? from + length / speed : float.PositiveInfinity;
            return (from, lasts > 0f ? Mathf.Min(until, lasts) : until);
        }
    }
}
