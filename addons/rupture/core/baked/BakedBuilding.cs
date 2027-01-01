// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// A destructible building played from a <see cref="BakedStructure"/>. Add it to an empty object, give it
    /// the baked asset, and it stands: each section one mesh and no bodies. Weapons act through
    /// <see cref="Break"/> (free what a blow reaches, at once) and <see cref="Remove"/> (take it away);
    /// a <see cref="RuptureProjectile"/> on a wrecking ball or a hull does that by itself. What loses its support
    /// falls as one body per connected part and breaks up again where it lands. Nothing is cut or cooked
    /// while it plays: pieces, hulls and links all come from the asset, and bodies from a fixed pool.
    /// </summary>
    [AddComponentMenu("Rupture/Baked Building")]
    [DefaultExecutionOrder(TurnOrder.Building)]
    [HelpURL(Manual.Components + "BakedBuilding.md")]
    [DisallowMultipleComponent]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "A component: its merged drawings are let go in OnDestroy, as Unity ends its life.")]
    public partial class BakedBuilding : MonoBehaviour, IRuptureTarget, IRuptureBlastTarget, ITakesTurns
    {
        /// <summary>Every baked building in the scene that is enabled, in the order in which they have their turn in a physics step: as they stand in the scene, later ones after them.</summary>
        public static IReadOnlyList<BakedBuilding> All => inTurn.All;
        static readonly Turns<BakedBuilding> inTurn = new();
        int ITakesTurns.Place { get; set; }

        /// <summary>Pieces still standing with the building.</summary>
        public int StandingPieces => IsReady ? pieces.StandingCount : 0;
        /// <summary>Pieces in the building as baked.</summary>
        public int PieceCount => structure ? structure.pieceCount : 0;
        /// <summary>Share of the building's mass still standing, 0 to 1.</summary>
        public float StandingShare
        {
            get
            {
                if (!IsReady || structure.totalMass <= 0f || pieces.StandingCount == 0) return 0f;
                // (Whole is exactly 1: thousands of masses added up are a hair more or less than their total.)
                return pieces.StandingCount == structure.pieceCount ? 1f : Mathf.Clamp01(pieces.standingMass / structure.totalMass);
            }
        }

        /// <summary>The building's bounds in the world (as baked; it does not shrink as it breaks, and goes along when the game moves the building).</summary>
        public Bounds WorldBounds => sections == null ? default : sections.Box();
        /// <summary>Draw calls this building made last frame for what is loose or opened up (its whole sections are drawn by their own renderers).</summary>
        public int DrawCalls => IsReady ? drawing.DrawCalls : 0;
        /// <summary>Called when pieces come loose: how many and where.</summary>
        public event System.Action<int, Vector3> Broke;

        internal void TellBroke(int count, Vector3 at) => Broke?.Invoke(count, at);

        /// <summary>A line of counts for diagnosis: pieces standing, riding bodies and gone, and the bodies' sizes.</summary>
        public string Census()
        {
            if (!IsReady) return "not standing";
            int standing = 0, riding = 0, gone = 0, whole = 0, big = 0, live = 0, frozen = 0;
            foreach (int b in pieces.state) { if (b == Standing) standing++; else if (b == Gone) gone++; else riding++; }
            float heaviest = 0f;
            foreach (var body in bodies.all)
            {
                if (!body.active) continue;
                live++; if (body.frozen) frozen++;
                whole += body.elements.Count;
                if (body.elements.Count + body.pieces.Count > 20) big++;
                heaviest = Mathf.Max(heaviest, body.rb.mass);
            }
            return $"standing {standing}, riding {riding}, gone {gone}; bodies {live} ({frozen} frozen, {big} big, {whole} whole elements), heaviest {heaviest / 1000f:F0} t";
        }

        internal BakedCommon common;            // what it shares with the other buildings of the same bake

        // Its own random numbers. (As it is put back it starts them again: the same blows, the same cracks.)
        const uint FirstCrack = 12345;
        internal readonly Dice cracks = new(FirstCrack);

        // The building's own time, s: it runs from the first blow, not from the start of the game. So a round played
        // an hour later compares the very same numbers as the first one, and comes down the same way. (Only in a level with a
        // Rupture World: elsewhere the game's time, as it always was.)
        double clock;
        internal float Clock => RuptureWorld.Repeats ? (float)clock : Time.time;

        // Whether it has been stood up: before its Awake, and without a structure, there is nothing of it.
        internal bool IsReady => pieces != null;

        void OnEnable() { inTurn.Add(this); RuptureBlast.Register(this); RuptureHeat.Register(this); RuptureField.Register(this); }
        void OnDisable() { inTurn.Remove(this); RuptureBlast.Unregister(this); RuptureHeat.Unregister(this); RuptureField.Unregister(this); }

        // The rubble field shows the scene its first new mesh a moment after loading, not at the first merge
        // (see RubbleField.Rehearse): each building offers one of its materials for that.
        System.Collections.IEnumerator Start()
        {
            if (mergeSettledAfter <= 0f || common == null || structure.materials.Length == 0) yield break;
            for (float until = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < until;) yield return null;
            RubbleField.Rehearse(structure.materials[0], transform.TransformPoint(structure.bounds.center.x, structure.bounds.min.y, structure.bounds.center.z));
        }

        void Awake()
        {
            if (!structure) { enabled = false; return; }
            MakeWorkings();
            pieces.FindMatter();
            Stand();
            _ = RuptureDebris.Instance;   // made now, not at the first blow
            common = BakedCommon.Take(structure);
            if (mergeSettledAfter > 0f) common.ReadForRubble();
            if (showCracks) MarkDrawing.Prepare();
        }

        // Everything stands: every piece with the building, every link whole, one mesh and its boxes per section.
        void Stand()
        {
            StandWhole();
            sections.Stand();
        }

        // The same without anything in the scene: the pieces, what holds what, and what stands on what.
        void StandWhole()
        {
            pieces.Stand();
            links.Build();
            brickRest.Stand();
            levels.Build();
        }

        void FixedUpdate()
        {
            if (!inTurn.Take()) return;
            step++;
            BodyBudget.Keep();
        }

        void ITakesTurns.TakeTurn()
        {
            if (replay != null) return;
            if (HasBegun) clock += Time.fixedDeltaTime;
            // What is cut off falls; then what is left is checked for carrying what stands on it, level by level,
            // and where it cannot, it gives way (and the next step finds what that cut off).
            if (collapse.collapsing != null || collapseBelow > 0f) collapse.Step();
            if (givingWay.failing.Count > 0) givingWay.Step();
            bool lost = heater.Step();
            if (fields.Step() || lost)
            {
                strainer.dirty |= strain;
                pieces.supportDirty = true;
            }

            if (strain) strainer.Step();
            bool pushed = pushes.Step();
            if (sway.Step() || pushed) pieces.supportDirty = true;
            if (pieces.supportDirty) FollowSupport();
            if (strain) strainer.Follow();
            StepLoose();
        }

        // Whether anything has happened to it since it stood whole.
        bool HasBegun => pieces.StandingCount < structure.pieceCount || sawn.Any || collapse.collapsing != null || pushes.pressed.Count > 0 || pushes.all.Count > 0 || givingWay.failing.Count > 0 || heat.of != null || fields.HasBegun || !sway.IsStill;

        void FollowSupport()
        {
            pieces.supportDirty = false;
            strainer.dirty = strain;
            connectivity.Solve();
            if (storeys.Solve()) pieces.supportDirty = true;
        }

        // Its loose bodies, what strikes it and what was spared. (An untouched building has none of them: nothing to do.)
        void StepLoose()
        {
            if (bodies.all.Count == 0 && landings.impacts.Count == 0 && bodies.spared.Count == 0) return;
            landings.Run();
            rubble.FreezeSettled();
            leaving.Step();
            rubble.RetireSettled();
            air.Step();
            rubble.MergeSettled();
            if (bodies.spared.Count > 0) bodies.EndSparing();
        }

        void LateUpdate() => drawing.Draw();

        void OnDestroy()
        {
            if (!IsReady) return;
            bodies.DestroyAll();
            memory.Forget();
            BakedCommon.Give(common);
            common = null;
            hotLook.Forget();
            bendLook.Dispose();
            sawnLook.Dispose();
            sawn.Forget();
            marks.Forget();
            crackLook.Dispose();
            drawing.Dispose();
            strainer.Dispose();
        }

        /// <summary>The baked building a collider belongs to (its standing structure or one of its falling parts), or null.</summary>
        public static BakedBuilding Of(Collider c)
        {
            if (!c) return null;
            var standing = c.GetComponentInParent<BakedBuilding>();
            if (standing) return standing;
            var body = c.GetComponentInParent<BakedBody>();
            return body ? body.building : null;
        }
    }
}
