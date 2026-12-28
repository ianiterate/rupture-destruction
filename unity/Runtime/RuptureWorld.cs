using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupture
{
    /// <summary>
    /// The same blows, the same collapse, round after round, for baked buildings. Put one in a level: its solid things
    /// then live in a physics world of their own, and <see cref="Baked.BakedBuilding.RestoreAll"/> gives them a new one.
    /// Without it every round inherits the order in which the last one left the physics engine's lists, and that alone lets a building come
    /// down another way. Repeats are exact on one computer; between kinds of processor small differences remain.
    /// A game with this in its level asks <see cref="Physics"/> for its own rays and overlaps, and hands what it makes
    /// in play to <see cref="Adopt"/>.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture World")]
    [DefaultExecutionOrder(-32000), DisallowMultipleComponent]
    [HelpURL(Manual.Components + "RuptureWorld.md")]
    public class RuptureWorld : MonoBehaviour
    {
        static RuptureWorld instance;
        static int made;
        int steps;
        bool renew;                             // the level was put back since the last step

        Scene world;
        readonly List<GameObject> roots = new();
        readonly List<(Rigidbody body, Vector3 force, Vector3 torque)> pushes = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; made = 0; }

        /// <summary>The physics world the level lives in: this component's, or Unity's own when there is none. Use it for rays and overlaps in place of UnityEngine.Physics.</summary>
        public static PhysicsScene Physics => instance && instance.world.IsValid() ? instance.world.GetPhysicsScene() : UnityEngine.Physics.defaultPhysicsScene;

        // Whether this level asks for repeats: only then does anything keep its time by them.
        internal static bool Repeats => instance;

        // The level's, if it has one.
        internal static RuptureWorld Current => instance;

        // The time by which whatever acts in the physics steps goes: with a Rupture World the time since the level was last
        // new, so that every round compares the same numbers. Without one, the game's.
        internal static float Now => instance ? (float)(instance.steps * (double)Time.fixedDeltaTime) : Time.time;

        // Another number whenever the level is new: what remembers a moment of Now forgets it then.
        internal static int Round => made;

        /// <summary>Puts something made in play into the level's physics world. Does nothing when there is no Rupture World, or when the object hangs under another.</summary>
        /// <param name="made">An object without a parent: it moves with everything under it.</param>
        public static void Adopt(GameObject made)
        {
            if (!instance || !instance.world.IsValid() || !made || made.transform.parent || made.scene == instance.world) return;
            SceneManager.MoveGameObjectToScene(made, instance.world);
        }

        /// <summary>
        /// Gives the level a new physics world, as if it had just been loaded, at the start of the next physics step.
        /// <see cref="Baked.BakedBuilding.RestoreAll"/> does it; call it yourself when a game puts its level back some other
        /// way. Put everything else back (a projectile, a vehicle) before that step, in the same frame: the new world is made of
        /// what is where at that moment, and a round is the same as the last one only if that is.
        /// </summary>
        public static void Renew() { if (instance && instance.isActiveAndEnabled) instance.renew = true; }

        void Awake()
        {
            if (instance) { Debug.LogWarning($"{name}: a level has one Rupture World; this one does nothing.", this); return; }
            instance = this;
            gameObject.AddComponent<RuptureWorldStep>().world = this;
        }

        // For the Inspector: what will move into it on Play, and how many bodies it holds in play.
        internal List<GameObject> Moves() => new List<GameObject>(gameObject.scene.GetRootGameObjects()).FindAll(root => root != gameObject && Solid(root));
        internal static int Bodies => FindObjectsByType<Rigidbody>().Length;

        // Called by the step component, once every other object of the level has started.
        internal void Begin() { if (instance == this) Make(); }

        void Make()
        {
            using var perf = RupturePerf.Measure("World.Renew");
            steps = 0;
            renew = false;
            TakePushes();
            var old = world;
            var next = SceneManager.CreateScene($"Rupture World {++made}", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            Move(gameObject.scene, next);
            if (old.IsValid()) Move(old, next);
            world = next;
            if (old.IsValid()) SceneManager.UnloadSceneAsync(old);
            foreach (var (body, force, torque) in pushes) { body.AddForce(force); body.AddTorque(torque); }
            pushes.Clear();
        }

        // A body keeps its speed when it goes to another physics world, but not what has pushed it since the last step (a
        // projectile that is shot in the same frame as the level is put back).
        void TakePushes()
        {
            pushes.Clear();
            foreach (var body in FindObjectsByType<Rigidbody>())
            {
                // (Only of what moves along: anything in another scene keeps its pushes, and would get them twice.)
                if (body.isKinematic || (body.gameObject.scene != gameObject.scene && body.gameObject.scene != world)) continue;
                Vector3 force = body.GetAccumulatedForce(), torque = body.GetAccumulatedTorque();
                if (force != Vector3.zero || torque != Vector3.zero) pushes.Add((body, force, torque));
            }
        }

        // Every object that takes part in the physics, in the order they stand in the scene.
        void Move(Scene from, Scene to)
        {
            from.GetRootGameObjects(roots);
            foreach (var root in roots)
                if (root != gameObject && (from == world || Solid(root))) SceneManager.MoveGameObjectToScene(root, to);
        }

        static bool Solid(GameObject root) =>
            root.GetComponentInChildren<Collider>(true) || root.GetComponentInChildren<Rigidbody>(true) || root.GetComponentInChildren<ISolidLater>(true) != null;

        bool Stepping => instance == this && world.IsValid() && UnityEngine.Physics.simulationMode == SimulationMode.FixedUpdate;

        // First of all scripts: what was drawn between two steps goes back to where the physics has it. (Unity does this
        // for its own world only. Left out, buildings read the smoothed places, which depend on the frame rate.)
        void FixedUpdate()
        {
            // (What the game moved since the last step is read first, or it would be back where it was.)
            UnityEngine.Physics.SyncTransforms();
            if (Stepping) world.GetPhysicsScene().ResetInterpolationPoses();
            if (renew) Make();
            steps++;
        }

        // Last of all scripts: Unity steps only its own world by itself.
        internal void Step() { if (Stepping) world.GetPhysicsScene().Simulate(Time.fixedDeltaTime); }

        void Update()
        {
            if (Stepping) world.GetPhysicsScene().InterpolateBodies();
        }

        // Ends it before the level does, with everything that is in it: for a benchmark that brought its own.
        internal void Close()
        {
            if (instance != this) return;
            instance = null;
            made++;   // (what remembers a moment of Now forgets it)
            var own = gameObject.scene;
            if (world.IsValid() && world.isLoaded) SceneManager.UnloadSceneAsync(world);
            SceneManager.UnloadSceneAsync(own);
        }

        void OnDestroy() { if (instance == this) instance = null; }
    }
}
