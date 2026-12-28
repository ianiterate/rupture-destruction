// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Whether the whole frame takes too long, told with patience: one long frame says nothing, and what went down for the
    /// frames' sake waits before it goes up again, longer each time that turns out to be too soon.
    /// </summary>
    sealed class FrameWatch
    {
        const float Every = 0.5f;           // s of frames between looks
        const float MostOfOne = 4f;         // times the time allowed: a longer frame counts for no more than this
        const float TooLong = 1.15f;        // times the time allowed. (A screen that shows a frame every 16.7 ms gives now and then a longer one.)
        const float Fits = 1.05f;           // and up to this there is time enough
        const int Patience = 2;             // looks in a row that found it too long
        const float FirstWait = 3f, LongestWait = 24f;      // s with frames that fit, before it may go up

        float seconds, wait = FirstWait, fitting;
        int frames, slow;
        bool rose, wasLoose;

        /// <summary>How long a frame was on average at the last look, ms.</summary>
        internal float Ms { get; private set; }

        /// <summary>Whether the frames have fitted for long enough to try more. True as long as they were never too long.</summary>
        internal bool MayRise { get; private set; } = true;

        /// <summary>Starts with nothing seen yet.</summary>
        internal void Begin()
        {
            seconds = fitting = Ms = 0f;
            wait = FirstWait;
            frames = slow = 0;
            rose = wasLoose = false;
            MayRise = true;
        }

        /// <summary>One frame of the game.</summary>
        /// <param name="took">How long it was, s.</param>
        /// <param name="allowed">How long it may be, s.</param>
        /// <param name="loose">Whether parts of buildings are loose: without them a long frame is not theirs.</param>
        /// <returns>True at each look that finds the frames too long, once it is certain.</returns>
        internal bool Frame(float took, float allowed, bool loose)
        {
            if (loose && !wasLoose)
            {
                // (What came before is not theirs.)
                seconds = 0f;
                frames = slow = 0;
            }

            wasLoose = loose;
            seconds += Mathf.Min(took, allowed * MostOfOne);
            frames++;
            if (seconds < Mathf.Max(Every, allowed)) return false;
            float each = seconds / frames;
            Ms = each * 1000f;
            float looked = seconds;
            seconds = 0f;
            frames = 0;
            if (each > allowed * TooLong) return Long(loose);
            slow = 0;
            if (each > allowed * Fits) return false;
            fitting += looked;
            MayRise |= fitting >= wait;
            return false;
        }

        /// <summary>The limit goes up: if that is too much again, the next wait is longer.</summary>
        internal void Rises() => rose = true;

        /// <summary>The limit is all the way up, and the frames fit: what went before is forgotten.</summary>
        internal void AtTheTop() => wait = FirstWait;

        bool Long(bool loose)
        {
            if (!loose)
            {
                slow = 0;
                return false;
            }

            if (++slow < Patience) return false;
            if (rose) wait = Mathf.Min(LongestWait, wait * 2f);
            rose = MayRise = false;
            fitting = 0f;
            return true;
        }
    }
}
