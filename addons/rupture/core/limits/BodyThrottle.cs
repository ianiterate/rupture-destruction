// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A limit on moving parts that goes down in steps while the physics or the whole frame takes too long, and slowly up again.
    /// Every loose part is something to draw as well as something to move, so either can be what is too much.
    /// </summary>
    sealed class BodyThrottle
    {
        const float Every = 0.25f;      // s between looks at the physics: one slow frame is not a slow game
        const float Down = 0.8f;        // of what moves, at each step down
        const float FurthestDown = 0.6f;    // the same, when the frames are far too long
        const float Up = 0.02f;         // of the most, at each step up: from nothing to all of it in about 12 s
        const float Easy = 0.7f;        // of the time allowed: only under this does it go up, so that it does not swing to and fro

        readonly FrameWatch watch = new();
        float limit, ms, seconds;
        int frames;

        /// <summary>What one frame of the game was like.</summary>
        internal struct Load
        {
            /// <summary>What its physics steps took together, ms, and how many there were. A frame without one says nothing of the physics.</summary>
            public float physicsMs;
            public int steps;

            /// <summary>How long the whole frame was, s.</summary>
            public float seconds;

            /// <summary>How many parts move now, and how many lie still but are not merged yet: those are drawn too.</summary>
            public int moving, settled;
        }

        /// <summary>What is asked for.</summary>
        internal struct Aim
        {
            /// <summary>The lowest and the highest the limit may be.</summary>
            public int fewest, most;

            /// <summary>What the physics of a frame may take, and the whole frame, ms.</summary>
            public float physicsMs, frameMs;
        }

        /// <summary>The limit now.</summary>
        internal int Limit => Mathf.RoundToInt(limit);

        /// <summary>What the physics took on average in a frame that had a step, ms, at the last look.</summary>
        internal float PhysicsMs { get; private set; }

        /// <summary>How long the frames were on average, ms, at the last look. (One very long frame does not count for all of its length.)</summary>
        internal float FrameMs => watch.Ms;

        /// <summary>Whether the frames are still too long with as few parts moving as may be: what lies still has to go too.</summary>
        internal bool AtTheEnd { get; private set; }

        /// <summary>Starts at the top, with nothing measured yet.</summary>
        internal void Begin(int most)
        {
            limit = most;
            ms = seconds = PhysicsMs = 0f;
            frames = 0;
            AtTheEnd = false;
            watch.Begin();
        }

        /// <summary>One frame of the game.</summary>
        /// <param name="load">What it was like.</param>
        /// <param name="aim">What is asked for.</param>
        internal void Frame(Load load, Aim aim)
        {
            limit = Mathf.Min(limit, aim.most);
            aim.fewest = Mathf.Min(aim.fewest, aim.most);
            LookAtFrames(load, aim);
            LookAtPhysics(load, aim);
        }

        void LookAtFrames(Load load, Aim aim)
        {
            float allowed = aim.frameMs * 0.001f;
            if (watch.Frame(load.seconds, allowed, load.moving + load.settled > 0))
            {
                AtTheEnd = Mathf.Min(limit, load.moving) <= aim.fewest;
                GoDown(load.moving, aim.fewest, Mathf.Clamp(aim.frameMs / watch.Ms, FurthestDown, Down));
            }
            else if (watch.MayRise || load.moving + load.settled == 0) AtTheEnd = false;
        }

        void LookAtPhysics(Load load, Aim aim)
        {
            seconds += load.seconds;
            if (load.steps > 0) { ms += load.physicsMs; frames++; }
            if (seconds < Every || frames == 0) return;
            PhysicsMs = ms / frames;
            ms = seconds = 0f;
            frames = 0;
            if (PhysicsMs > aim.physicsMs) GoDown(load.moving, aim.fewest, Down);
            else if (PhysicsMs < aim.physicsMs * Easy && watch.MayRise) GoUp(aim.most);
        }

        // (From what moves, not from a limit far above it, which would take many steps to be felt. With hardly anything
        // moving it is something else that takes the time, and a lower limit would not help.)
        void GoDown(int moving, int lowest, float by)
        {
            if (moving > lowest) limit = Mathf.Max(lowest, Mathf.Min(limit, moving) * by);
        }

        void GoUp(int most)
        {
            if (limit >= most) { watch.AtTheTop(); return; }
            limit = Mathf.Min(most, limit + Mathf.Max(1f, most * Up));
            watch.Rises();
        }
    }
}
