// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The scene's destruction settings: which physics layers loose rubble goes on (so light rubble can
    /// skip colliding with itself, or with vehicles) and how many physics steps a frame may run under load.
    /// Made on first use with the defaults; put one in a scene to set its own. The layer switches need layers
    /// named "Rubble", "Debris" and "Vehicle" in the project, or layer numbers set here (a project that names
    /// its vehicles' layer otherwise sets <see cref="VehicleLayerName"/>); without them
    /// every fragment stays on its building's layer and collides with everything.
    /// <para>One counts at a time. With more of them loaded, the next takes over when that one goes.</para>
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Manager")]
    [DisallowMultipleComponent]
    [HelpURL(Manual.Components + "RuptureManager.md")]
    public partial class RuptureManager : MonoBehaviour
    {
        /// <summary>Most physics steps in one frame (0: the project's own setting). When a frame takes longer than this many steps, the game slows down for that moment instead of running more steps to catch up, which is what turns a heavy collapse into a stall.</summary>
        [Header("Under load")]
        [Tooltip("Most physics steps in one frame (0: the project's own setting). When a frame takes longer than this many steps, the game slows down for that moment instead of running more steps to catch up, which is what turns a heavy collapse into a stall.")]
        public int maxStepsPerFrame = 2;
        /// <summary>Most parts of baked buildings that may move at once, over all of them. Past it the smallest loose piece goes on as visual debris, which costs no physics; parts of more than six pieces always move. A loose part costs drawing as well as physics, a draw or more for each and again for its shadow, so this is most of what a collapse costs.</summary>
        [Min(0), Tooltip("Most parts of baked buildings that may move at once, over all of them. Past it the smallest loose piece goes on as visual debris, which costs no physics; parts of more than six pieces always move. A loose part costs drawing as well as physics, a draw or more for each and again for its shadow, so this is most of what a collapse costs.")]
        public int maxBodies = UsualBodies;
        /// <summary>The same on WebGL, iOS and Android, where it counts in place of Max Bodies: a web build has one thread for the physics and for the drawing. In the Editor it counts while one of those is the build target, so that you see what players will.</summary>
        [Min(0), Tooltip("The same on WebGL, iOS and Android, where it counts in place of Max Bodies: a web build has one thread for the physics and for the drawing. In the Editor it counts while one of those is the build target, so that you see what players will.")]
        public int maxBodiesWebAndPhones = UsualBodiesOnOneThread;
        /// <summary>Most pieces of settled rubble kept lying about, over all baked buildings. Past it the oldest out of sight goes first; one in view sinks into the ground.</summary>
        [Min(0), Tooltip("Most pieces of settled rubble kept lying about, over all baked buildings. Past it the oldest out of sight goes first; one in view sinks into the ground.")]
        public int maxSettled = UsualSettled;
        /// <summary>Moves the limit on moving parts with the frame time: down in steps while the physics takes more than its share of a frame, or while parts are loose and whole frames stay longer than Frame Rate To Keep allows, since a loose part costs drawing as well as physics. Slowly up again once there has been time enough for a while. One long frame does nothing. What moves already stays as it is; only what comes loose from then on goes as visual debris. With the limit at its lowest and frames still too long, settled rubble is merged sooner. Off by default. Does nothing in a level with a <see cref="RuptureWorld"/>, whose rounds may not hang on how fast the computer is.</summary>
        [Tooltip("Moves the limit on moving parts with the frame time: down in steps while the physics takes more than its share of a frame, or while parts are loose and whole frames stay longer than Frame Rate To Keep allows, since a loose part costs drawing as well as physics. Slowly up again once there has been time enough for a while. One long frame does nothing. What moves already stays as it is; only what comes loose from then on goes as visual debris. With the limit at its lowest and frames still too long, settled rubble is merged sooner. Off by default. Does nothing in a level with a Rupture World, whose rounds may not hang on how fast the computer is.")]
        public bool adaptBodies;
        /// <summary>The lowest the moving limit goes (with Adapt Bodies on). Lower it for a web build, where each loose part's draws cost the most.</summary>
        [Min(0), Tooltip("The lowest the moving limit goes (with Adapt Bodies on). Lower it for a web build, where each loose part's draws cost the most.")]
        public int fewestBodies = 100;
        /// <summary>How much of a frame the physics may take before the limit goes down, 0 to 1 (with Adapt Bodies on).</summary>
        [Range(0.05f, 1f), Tooltip("How much of a frame the physics may take before the limit goes down, 0 to 1 (with Adapt Bodies on).")]
        public float physicsShare = 0.4f;
        /// <summary>The frame rate to keep: a frame is this many to the second, physics, drawing and all (with Adapt Bodies on). A game that is held to fewer, by its target frame rate or by the screen, is measured by that.</summary>
        [Min(1f), Tooltip("The frame rate to keep: a frame is this many to the second, physics, drawing and all (with Adapt Bodies on). A game that is held to fewer, by its target frame rate or by the screen, is measured by that.")]
        public float frameRateToKeep = 60f;
        float projectMaxDelta = -1f;
        /// <summary>Game time lost to slow motion under load so far, seconds (for reports).</summary>
        public float SlowedSeconds { get; private set; }

        // (The project's own setting is what it is when this one begins to rule, and it is put back when it stops.)
        void ApplyStepCap()
        {
            if (projectMaxDelta < 0f) projectMaxDelta = Time.maximumDeltaTime;
            Time.maximumDeltaTime = maxStepsPerFrame > 0 ? Time.fixedDeltaTime * maxStepsPerFrame + 1e-4f : projectMaxDelta;
            if (Time.timeScale > 0.5f && Time.unscaledDeltaTime < 0.5f) SlowedSeconds += Mathf.Max(0f, Time.unscaledDeltaTime * Time.timeScale - Time.deltaTime);
        }

        void OnEnable()
        {
            if (instance && instance != this && instance.standsIn) Disposal.Destroy(instance.gameObject);
            else if (instance) return;
            instance = this;
        }

        void OnDisable()
        {
            StopMeasuring();
            if (projectMaxDelta < 0f) return;
            Time.maximumDeltaTime = projectMaxDelta;
            projectMaxDelta = -1f;
        }

        static RuptureManager instance;

        // Made before the first blow in a scene that has none, and nothing has asked for it yet: until then it only gets the drawing ready, and one that comes with a
        // scene takes its place.
        bool standsIn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; vehicleLayerName = UsualVehicleLayer; }

        /// <summary>The scene's manager: the one in the scene, or one made with the defaults on first use.</summary>
        public static RuptureManager Instance
        {
            get
            {
                if (instance)
                {
                    instance.standsIn = false;
                    return instance;
                }

                instance = FindAnyObjectByType<RuptureManager>();
                if (!instance && Application.isPlaying) instance = new GameObject("RuptureManager").AddComponent<RuptureManager>();
                return instance;
            }
        }

        /// <summary>
        /// Puts back all that Rupture has broken, cut, heated or melted in the loaded scenes, and clears the rubble and
        /// debris it left: a level restarted without reloading it. The same as RestoreAll on <see cref="BreakableObject"/>,
        /// <see cref="MeltableObject"/>, <see cref="DentableObject"/> and <see cref="Baked.BakedBuilding"/>, one after the other, and Clear on <see cref="RuptureMarks"/> and <see cref="RuptureDust"/>.
        /// </summary>
        /// <returns>How many objects and buildings were put back.</returns>
        public static int RestoreAll()
        {
            int back = BreakableObject.RestoreAll() + MeltableObject.RestoreAll() + DentableObject.RestoreAll();
            RuptureMarks.Clear();
            RuptureDust.Clear();
            // (Last: with a Rupture World this also asks for a new physics world, made of what is where by then.)
            return back + Baked.BakedBuilding.RestoreAll();
        }

        void Update()
        {
            if (!instance || !instance.isActiveAndEnabled) instance = this;
            if (instance != this) return;
#if !GODOT
            if (standsIn)
            {
                FollowMerging();
                return;
            }
#endif

            using var perf = RupturePerf.Measure("Manager.Update");
            ApplyStepCap();
            SetUpLayers();
            UpdatePieces();
            AdaptBodies();
            WatchBehind();
        }
    }
}
