// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    // The limit on the moving parts of baked buildings: which one counts here, and how it follows the frame time.
    public partial class RuptureManager
    {
        // A web build has one thread for everything, and a phone little to spare. (The Godot version compiles this file too.)
#if UNITY_WEBGL || UNITY_IOS || UNITY_ANDROID || GODOT_IOS || GODOT_ANDROID
        const bool OneThreadOrPhone = true;
#else
        const bool OneThreadOrPhone = false;
#endif

        // The limits of a manager nobody has set, which also count where there is none.
        const int UsualBodies = 1200, UsualBodiesOnOneThread = 300, UsualSettled = 1500;

        const float WatchedFor = 1f;      // s after the Inspector last asked

        readonly BodyThrottle throttle = new();
        readonly RuptureDrawMeter drawMeter = new();
        RuptureStepMeter meter;
        bool adapting;
        float watchedUntil = -1f, drawMs;

        /// <summary>The limit on moving parts of baked buildings as it is now: <see cref="BakedBuilding.MaxBodies"/>, or less while <see cref="adaptBodies"/> holds it down.</summary>
        public static int BodyLimit => instance && instance.Adapts ? Mathf.Min(instance.throttle.Limit, BakedBuilding.MaxBodies) : BakedBuilding.MaxBodies;

        /// <summary>Whether settled rubble is merged into the <see cref="RubbleField"/> sooner than each building's Merge Settled After says: with <see cref="adaptBodies"/> on, while the limit is as low as it goes and frames are still too long.</summary>
        public static bool MergesSooner => instance && instance.Adapts && instance.throttle.AtTheEnd;

        /// <summary>Draw calls that all baked buildings together made last frame for what is loose or opened up. A shadow draws each again.</summary>
        public static int LooseDraws
        {
            get
            {
                int calls = 0;
                foreach (var building in BakedBuilding.All) calls += building.DrawCalls;
                return calls;
            }
        }

        /// <summary>What the physics took in the frames of late that had a step in them, ms. Measured only while <see cref="adaptBodies"/> is on, or the Inspector shows it.</summary>
        public float PhysicsMs => meter ? throttle.PhysicsMs : 0f;

        /// <summary>What the game's thread took of late to draw a frame, all of the scene, ms. (On the web that is all there is to it but the graphics card's own work; elsewhere another thread may do a part.) Measured only while <see cref="adaptBodies"/> is on, or the Inspector shows it.</summary>
        public float DrawMs => meter ? drawMs : 0f;

        /// <summary>How long the frames of late were from one to the next, ms. Measured only while <see cref="adaptBodies"/> is on, or the Inspector shows it.</summary>
        public float FrameMs => meter ? throttle.FrameMs : 0f;

        // What a frame may take, ms: no less than the game or the screen makes of it anyway.
        internal float FrameMsAllowed => Mathf.Max(1000f / Mathf.Max(1f, frameRateToKeep), FramePace.ShortestMs);

        internal float PhysicsMsAllowed => physicsShare * 1000f / Mathf.Max(1f, frameRateToKeep);

        // What the scene's manager asks for on the platform the game runs on. (Without one, which is only so outside Play, the usual.)
        internal static int BodiesAsked => Instance ? instance.MostBodies : OneThreadOrPhone ? UsualBodiesOnOneThread : UsualBodies;
        internal static int SettledAsked => Instance ? instance.maxSettled : UsualSettled;
        int MostBodies => OneThreadOrPhone ? maxBodiesWebAndPhones : maxBodies;

        // (A level that has to come down the same way every time may not listen to the clock.)
        bool Adapts => adaptBodies && !RuptureWorld.Repeats && adapting;

        /// <summary>The Inspector shows what a frame takes: it is measured for a moment longer, also where the limit does not move.</summary>
        internal void Watch() => watchedUntil = Time.realtimeSinceStartup + WatchedFor;

        void AdaptBodies()
        {
            bool adapts = adaptBodies && !RuptureWorld.Repeats;
            if (adapts != adapting)
            {
                adapting = adapts;
                throttle.Begin(BakedBuilding.MaxBodies);
            }

            if (!adapts && Time.realtimeSinceStartup > watchedUntil)
            {
                StopMeasuring();
                return;
            }

            if (!meter)
            {
                meter = gameObject.AddComponent<RuptureStepMeter>();
                drawMeter.Begin();
                throttle.Begin(BakedBuilding.MaxBodies);
                drawMs = 0f;
            }

            drawMs = Mathf.Lerp(drawMs, drawMeter.Take(), Mathf.Min(1f, Time.unscaledDeltaTime * 4f));
            var load = new BodyThrottle.Load { physicsMs = meter.Take(out int steps), steps = steps, seconds = Time.unscaledDeltaTime, moving = BakedBuilding.ActiveBodies, settled = BakedBuilding.FrozenBodies };
            throttle.Frame(load, new BodyThrottle.Aim { fewest = fewestBodies, most = BakedBuilding.MaxBodies, physicsMs = PhysicsMsAllowed, frameMs = FrameMsAllowed });
        }

        void StopMeasuring()
        {
            if (ReferenceEquals(meter, null)) return;
            drawMeter.End();
            Disposal.Drop(ref meter);
        }
    }
}
