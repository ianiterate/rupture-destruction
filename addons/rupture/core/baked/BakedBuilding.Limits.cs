// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    // What counts for all baked buildings together: how many bodies, how fast, and how long they lie about.
    public partial class BakedBuilding
    {
        /// <summary>
        /// Most bodies all baked buildings together may have loose at once. Past it, the smallest loose piece goes on as visual debris;
        /// parts of more than six pieces always get a body. The <see cref="RuptureManager"/> says how many
        /// (<see cref="RuptureManager.maxBodies"/>, and <see cref="RuptureManager.maxBodiesWebAndPhones"/> on WebGL, iOS and Android)
        /// until a number is set here, which then counts in every scene. Set -1 to leave it to the manager again.
        /// </summary>
        public static int MaxBodies
        {
            get => BodyBudget.Most;
            set => BodyBudget.Most = value;
        }

        /// <summary>Bodies moving right now, over all baked buildings (rubble that has settled and been frozen is not counted).</summary>
        public static int ActiveBodies => BodyBudget.Moving;

        /// <summary>Most pieces of settled rubble kept lying about, over all baked buildings. Past it the oldest out of sight goes first; one in view sinks into the ground. <see cref="RuptureManager.maxSettled"/> until a number is set here, which then counts in every scene. Set -1 to leave it to the manager again.</summary>
        public static int MaxSettled
        {
            get => BodyBudget.MostSettled;
            set => BodyBudget.MostSettled = value;
        }

        /// <summary>Settled (frozen) rubble bodies right now, over all baked buildings.</summary>
        public static int FrozenBodies => BodyBudget.Settled;

        /// <summary>Seconds a settled piece in view takes to sink into the ground when it has to go.</summary>
        public static float SinkTime { get; set; } = UsualSinkTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Tamed = 0;
            SinkTime = UsualSinkTime; CoarseAbove = UsualCoarseAbove; MaxThrow = UsualMaxThrow; MaxThrowMass = UsualMaxThrowMass;
        }

        // What the settings for all buildings are until a game sets them.
        const float UsualSinkTime = 1.5f, UsualMaxThrow = 20f, UsualMaxThrowMass = 3000f;
        const int UsualCoarseAbove = 40;

        /// <summary>A loose part carrying more single pieces than this collides as a few boxes, not as a collider per piece.</summary>
        public static int CoarseAbove { get; set; } = UsualCoarseAbove;
        /// <summary>The fastest a loose part may travel sideways, m/s (upward: 0.6 of it). Falling is not limited.</summary>
        public static float MaxThrow { get; set; } = UsualMaxThrow;
        /// <summary>Parts heavier than this (kg) are not held to <see cref="MaxThrow"/>: the top of a toppling tower really is that fast.</summary>
        public static float MaxThrowMass { get; set; } = UsualMaxThrowMass;
        /// <summary>How many times a part was held to <see cref="MaxThrow"/> since play began (a measure of how violent the rubble is).</summary>
        public static int Tamed { get; internal set; }

        // The number of the physics step, over all rounds.
        static int step;

        /// <summary>The physics step that the buildings are in, counted from the start.</summary>
        internal static int Step => step;

        /// <summary>
        /// Settled rubble is frozen where it lies, so it has to be told when what it lies on goes: every frozen part
        /// (of any baked building) over the place given starts to move again. Called by the library itself whenever
        /// pieces come loose, a part is taken away or a settled part is knocked. Call it yourself after removing
        /// something rubble may be resting on that the library does not know about.
        /// </summary>
        public static void WakeAbove(Vector3 point, float radius)
        {
            if (FrozenBodies <= 0) return;
            foreach (var building in All)
            {
                // (Unfreeze calls back in here for what lies on each part it wakes; a part is woken once, so it ends.)
                for (int i = 0; i < building.bodies.all.Count; i++)
                {
                    var body = building.bodies.all[i];
                    // (What hangs in a field lies on nothing. What came back out of the merged rubble knows what it lies on: see RubbleMemory.)
                    if (!body.active || !body.frozen || body.IsLeaving || body.left.Hangs || body.asMerged) continue;
                    Vector3 c = body.CentreAsItLies(step);
                    if (c.y < point.y - 0.5f) continue;
                    float reach = radius + body.radius + 0.5f;
                    float dx = c.x - point.x, dz = c.z - point.z;
                    if (dx * dx + dz * dz > reach * reach || c.y - point.y > reach + 6f) continue;
                    building.bodies.Unfreeze(body);
                }
            }
        }
    }
}
