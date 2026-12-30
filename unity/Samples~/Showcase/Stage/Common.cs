using System;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What every chapter shares: Rupture's dust, small rubble, bullet marks, limits and recorder, what is heard, and the camera.</summary>
    public sealed class Common : MonoBehaviour
    {
        /// <summary>The camera.</summary>
        internal Eye Eye { get; private set; }

        /// <summary>Something is about to happen by the player's hand.</summary>
        internal event Action Stirred;

        /// <summary>Tells of it.</summary>
        internal void Stir() => Stirred?.Invoke();

        /// <summary>The dust.</summary>
        internal RuptureDust Dust { get; private set; }

        /// <summary>The small rubble.</summary>
        internal RuptureDebris Debris { get; private set; }

        /// <summary>The bullet marks.</summary>
        internal RuptureMarks Marks { get; private set; }

        /// <summary>What is seen where a bullet hits.</summary>
        internal Impacts Impacts { get; private set; }

        /// <summary>How much there may be of it all.</summary>
        internal RuptureManager Limits { get; private set; }

        /// <summary>What is heard.</summary>
        internal Sounds Sounds { get; private set; }

        /// <summary>It records all that happens, for the rewind.</summary>
        internal RuptureRecorder Replay { get; private set; }

        /// <summary>Puts all of it there.</summary>
        /// <param name="under">What it goes under.</param>
        /// <param name="eye">The camera.</param>
        internal static Common Put(Transform under, Eye eye)
        {
            var made = Made.Of<Common>(under, "Common");
            var at = made.transform;
            made.Eye = eye;
            made.Limits = Made.Of<RuptureManager>(at, "Limits");
            made.Dust = Made.Of<RuptureDust>(at, "Dust");
            made.Debris = Made.Of<RuptureDebris>(at, "Small rubble");
            made.Marks = Made.Of<RuptureMarks>(at, "Bullet marks");
            made.Impacts = Made.Of<Impacts>(at, "Impacts");
            made.Sounds = Made.Of<Sounds>(at, "Sounds");
            made.Replay = Made.Of<RuptureRecorder>(at, "Replay", default, one => (one.keepLast, one.longest, one.ignoreTimeScale) = (true, 30f, false));
            return made;
        }
    }
}
