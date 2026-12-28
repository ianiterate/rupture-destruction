// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>What a <see cref="MeltableObject"/> hangs on while it is soft.</summary>
    public enum MeltHold
    {
        /// <summary>What it touches when it first gets hot: the floor it stands on, the walls a beam lies on.</summary>
        WhatItTouches,
        /// <summary>Its lowest points: it stands on them.</summary>
        Base,
        /// <summary>Both ends of its longest side.</summary>
        Ends,
        /// <summary>The low end of its longest side only, as a bracket in a wall.</summary>
        OneEnd,
    }

    /// <summary>
    /// A mesh that heat makes soft: it sags where it is hot, bends under what lies on it, and in the end melts. It melts from
    /// the side the heat comes from, and what has melted is a liquid: it runs down, pools on the floor and sets there as it
    /// cools. What is still cold stays stiff, and all of it keeps the shape it has when it cools. Put it on any object with
    /// a closed, readable mesh and hold a <see cref="RuptureHeater"/> to it. With a <see cref="BreakableObject"/> on the same
    /// object it also breaks more easily while it is hot, and breaks in the shape it was bent to.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Rupture/Meltable Object")]
    [DefaultExecutionOrder(TurnOrder.Meltable)]
    [HelpURL(Manual.Components + "MeltableObject.md")]
    public partial class MeltableObject : RuptureComponent, IRuptureHeatTarget, ITakesTurns
    {
        /// <inheritdoc />
        public override string Hint
        {
            get
            {
                var limits = Matter.Heat;
                string melts = limits.Melts ? $"melts from {limits.melts:0}" : "never melts";
                return $"{Matter.name}: softens from {limits.softens:0} degrees, {melts}. Its Rupture Material says so.";
            }
        }

        /// <inheritdoc />
        public override string Status => $"{Hottest:0} degrees C at its hottest, {Strength * 100f:0}% of its strength left, {Melted * 100f:0}% melted";

        /// <summary>What it is made of: its weight, and the temperatures at which it softens and melts. Empty: that of the Breakable Object beside it, or else steel.</summary>
        [Tooltip("What it is made of: its weight, and the temperatures at which it softens and melts. Empty: that of the Breakable Object beside it, or else steel.")]
        public RuptureMaterial material;
        /// <summary>What it hangs on while it is soft.</summary>
        [Tooltip("What it hangs on while it is soft.")]
        public MeltHold heldBy = MeltHold.WhatItTouches;
        /// <summary>How finely it bends: cells along its longest side. More: finer, and dearer.</summary>
        [Range(4, 40), Tooltip("How finely it bends: cells along its longest side. More: finer, and dearer.")]
        public int detail = 16;
        /// <summary>How readily it runs when it is hot: 1 as usual, less a stiffer dough, more a thinner one.</summary>
        [Range(0.1f, 4f), Tooltip("How readily it runs when it is hot: 1 as usual, less a stiffer dough, more a thinner one.")]
        public float flow = 1f;
        /// <summary>What it carries besides itself, kg: it is pressed down by that much more. What lies on it in play presses by itself.</summary>
        [Min(0f), Tooltip("What it carries besides itself, kg: it is pressed down by that much more. What lies on it in play presses by itself.")]
        public float load;
        /// <summary>How long it takes to lose two thirds of its heat once nothing heats it, seconds.</summary>
        [Min(0.1f), Tooltip("How long it takes to lose two thirds of its heat once nothing heats it, seconds.")]
        public float coolTime = 12f;
        /// <summary>How finely what melts runs: about how many drops the whole of it makes. More: finer, and dearer.</summary>
        [Range(200, 8000), Tooltip("How finely what melts runs: about how many drops the whole of it makes. More: finer, and dearer.")]
        public int drops = 2500;
        /// <summary>How brightly it glows when it is hot. 0: not at all.</summary>
        [Range(0f, 4f), Tooltip("How brightly it glows when it is hot. 0: not at all.")]
        public float glow = 1f;

        /// <summary>How strongly its glow lights what is round it, with one point light without shadows. 0: not at all.</summary>
        [Range(0f, 4f), Tooltip("How strongly its glow lights what is round it, with one point light without shadows. 0: not at all.")]
        public float glowLight = 1f;

        /// <summary>Raised when it first gives way to its weight: the object.</summary>
        public event System.Action<MeltableObject> Softened;

        /// <summary>Its hottest point, degrees C.</summary>
        public float Hottest => hot?.Hottest ?? HeatLimits.Cold;

        /// <summary>The share of its strength it has left, over all of it: 1 cold.</summary>
        public float Strength => hot?.Lattice.StrengthLeft(Matter.Heat) ?? 1f;

        /// <summary>Whether heat has changed its shape.</summary>
        public bool IsBent { get; private set; }

        static readonly Turns<MeltableObject> turns = new();
        int ITakesTurns.Place { get; set; }
        static RuptureMaterial steel;

        MeshFilter filter;
        MeshRenderer shown;
        Rigidbody body;
        BreakableObject breakable;
        HotMesh hot;
        MadeMeshes meshes;
        Mesh straight;
        bool stale, failed, wasKinematic, tookBody;
        float pressed, sinceShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Disposal.Drop(ref steel);

        /// <summary>What it is made of, whether set here, on its Breakable Object, or nowhere (steel).</summary>
        public RuptureMaterial Matter
        {
            get
            {
                if (material) return material;
                if (TryGetComponent<BreakableObject>(out var b) && b.material) return b.material;
                if (!steel) steel = RuptureMaterial.Create("Steel", 7850f, 250e6f, 250e6f, 150e6f, 4e6f, 1e10f, 5e9f, BreakBehaviour.Ductile, null);
                return steel;
            }
        }

        void Awake()
        {
            filter = GetComponent<MeshFilter>();
            shown = GetComponent<MeshRenderer>();
            body = GetComponent<Rigidbody>();
            breakable = GetComponent<BreakableObject>();
            if (breakable) { breakable.Restored += Whole; breakable.Broken += Broke; }
        }

        void OnEnable() { turns.Add(this); RuptureHeat.Register(this); }

        void OnDisable()
        {
            turns.Remove(this);
            RuptureHeat.Unregister(this);
            OnMoltenDisable();
            // (It sags no further now, and may be a rigid body again. Switched on while it is still hot, it goes on.)
            GiveBody();
        }

        /// <inheritdoc />
        public Bounds WorldBounds
        {
            get
            {
                var bounds = shown ? shown.bounds : new Bounds(transform.position, Vector3.zero);
                if (hot == null || !hot.TryGetPoolBounds(out var pool)) return bounds;
                if (Melted >= 1f) return pool;
                bounds.Encapsulate(pool);
                return bounds;
            }
        }

        /// <inheritdoc />
        public void Heated(Vector3 point, float radius, float temperature, float seconds)
        {
            if ((breakable && breakable.IsBroken) || !Begin()) return;
            hot.Warm(Frame.inverse.MultiplyPoint3x4(point), radius, temperature, seconds, Matter.Heat);
            stale = true;
            Soften();
        }

        /// <inheritdoc />
        public float TemperatureAt(Vector3 point)
        {
            if (hot == null) return HeatLimits.Cold;
            Vector3 own = Frame.inverse.MultiplyPoint3x4(point);
            int nearest = hot.Lattice.Nearest(own, out float warm);
            if (hot.Drops == null || !hot.Drops.TryGetNearest(point, out float far, out float molten)) return warm;
            return nearest < 0 || far < (hot.Lattice.at[nearest] - own).sqrMagnitude ? molten : warm;
        }

        // Its own space at real size.
        Matrix4x4 Frame => Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);

        // The first heat: its mesh is made fine enough to bend and hung in a grid.
        bool Begin()
        {
            if (hot != null) return true;
            if (failed) return false;
            failed = !HotMesh.TryMake(this, out hot);
            if (failed) return false;
            straight = filter.sharedMesh;
            Hold(hot.Lattice, RuptureWorld.Physics);
            hot.Follow();
            filter.sharedMesh = hot.Mesh;
            // (They stay the object's own: taken off it, this leaves it in the shape it has.)
            meshes = MadeMeshes.On(gameObject, hot.Mesh);
            return true;
        }

        internal void Hold(SoftLattice grid, PhysicsScene physics)
        {
            Vector3 up = transform.InverseTransformDirection(Vector3.up);
            switch (heldBy)
            {
                case MeltHold.Base:
                    int axis = Mathf.Abs(up.x) > Mathf.Abs(up.y) && Mathf.Abs(up.x) > Mathf.Abs(up.z) ? 0 : Mathf.Abs(up.y) > Mathf.Abs(up.z) ? 1 : 2;
                    grid.HoldEnds(axis, up[axis] > 0f, up[axis] < 0f, true);
                    break;
                case MeltHold.Ends: grid.HoldEnds(grid.Longest, true, true); break;
                case MeltHold.OneEnd: grid.HoldEnds(grid.Longest, true, false); break;
                default: grid.HoldWhatTouches(physics, Frame, transform); break;
            }
        }

        // Gravity in its own space, and more of it for what presses on it.
        internal Vector3 Weight(SoftLattice grid, float carried) => transform.InverseTransformDirection(Physics.gravity) * (1f + Mathf.Min(6f, carried / grid.Mass));

        void FixedUpdate() => turns.Take();

        void ITakesTurns.TakeTurn()
        {
            if (hot == null || !stale) return;
            // (The step that was begun in the last one is taken now, and the next begun: it is worked out beside the game.)
            hot.Take();
            var lattice = hot.Lattice;
            pressed = Mathf.MoveTowards(pressed, 0f, pressed * 2f * Time.fixedDeltaTime);
            bool broken = breakable && breakable.IsBroken;
            if (lattice.Loose && !tookBody && !broken) TakeBody();
            sinceShown += lattice.Moved;
            if (!IsBent && (sinceShown > 0.002f || Melted > 0.002f)) BeginToBend();
            if (IsBent && !broken) FollowColliders(lattice.Moved);
            changed = true;
            changes++;
            if (IsDone(lattice))
            {
                if (SetHard()) Harden();
                return;
            }
            hot.Step(this, RuptureWorld.Physics, Frame, load + pressed, Time.fixedDeltaTime);
        }

        // It is no longer in the shape it was made in.
        void BeginToBend()
        {
            IsBent = true;
            if (breakable) breakable.Reshaped();
            Softened?.Invoke(this);
        }

        // Cold again, and nothing of it falls any more: there is nothing to do until the next heat.
        bool IsDone(SoftLattice lattice) => Hottest < 40f && !hot.Runs && (!lattice.Loose || lattice.Moved < 1e-4f);

        bool changed;

        void LateUpdate()
        {
            if (hot == null || !shown) return;
            if (changed) { hot.Follow(); changed = false; }
            bool broken = breakable && breakable.IsBroken;
            if (shown.enabled || broken) hot.Draw(transform.localToWorldMatrix, shown, broken, glow);
            shine.Show(shown.enabled || broken ? hot : null, glowLight, name, gameObject.scene);
        }

        // While it is soft it is not a rigid body's to move.
        void TakeBody()
        {
            tookBody = true;
            if (!body) return;
            wasKinematic = body.isKinematic;
            body.isKinematic = true;
        }

        void Harden()
        {
            stale = false;
            if (IsBent && !(breakable && breakable.IsBroken)) { FollowColliders(float.MaxValue); if (breakable) breakable.CutAgain(); }
            GiveBody();
        }

        void GiveBody()
        {
            // (Broken, it has none to give back before it is whole again.)
            if (!tookBody || (breakable && breakable.IsBroken)) return;
            if (body) body.isKinematic = wasKinematic;
            tookBody = false;
        }

        // What lies on it presses it down, for as long as it touches.
        void OnCollisionStay(Collision collision)
        {
            if (hot == null || !stale) return;
            pressed = Mathf.Max(pressed, collision.impulse.magnitude / (Time.fixedDeltaTime * Baked.BakedBuilding.Pull));
        }

        // What was solid is in pieces now. What had melted runs on.
        void Broke(BreakableObject of, Vector3 point)
        {
            hot?.LetGo();
            if (Melted <= 0f) stale = false;
        }

        void Whole(BreakableObject of) => Restore();

        /// <summary>Put it back as it was: straight, cold and stiff.</summary>
        public void Restore()
        {
            if (hot == null) return;
            bool bent = IsBent;
            hot.SetBack();
            changes++;
            stale = IsBent = changed = false;
            pressed = sinceShown = 0f;
            RestoreColliders();
            ForgetMolten();
            GiveBody();
            if (bent && breakable) breakable.Straightened(straight);
        }

        /// <summary>Put every enabled Meltable Object in the loaded scenes back as it was (see <see cref="Restore"/>).</summary>
        /// <returns>How many had been hot.</returns>
        public static int RestoreAll()
        {
            int n = 0;
            foreach (var one in new List<MeltableObject>(turns.All)) if (one.hot != null) { one.Restore(); n++; }
            return n;
        }

        void OnDestroy()
        {
            if (breakable) { breakable.Restored -= Whole; breakable.Broken -= Broke; }
            if (hot == null) return;
            OnMoltenDestroy();
            hot.Dispose();
        }
    }
}
