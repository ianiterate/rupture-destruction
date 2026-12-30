// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// How many parts of baked buildings may move and lie about, over all buildings together, and how many do. A part is
    /// counted here as it comes, stops, goes on and goes, and nowhere else, so that the numbers stay those of what is there.
    /// </summary>
    static class BodyBudget
    {
        static readonly List<BakedBody> small = new();

        // -1: what the scene's manager says.
        static int ownMost = -1, ownMostSettled = -1;

        /// <summary>The most that may move (see <see cref="BakedBuilding.MaxBodies"/>).</summary>
        internal static int Most
        {
            get => ownMost >= 0 ? ownMost : RuptureManager.BodiesAsked;
            set => ownMost = value;
        }

        /// <summary>The most that may lie about (see <see cref="BakedBuilding.MaxSettled"/>).</summary>
        internal static int MostSettled
        {
            get => ownMostSettled >= 0 ? ownMostSettled : RuptureManager.SettledAsked;
            set => ownMostSettled = value;
        }

        /// <summary>Whether a script has set the most that may move, so that the manager's does not count.</summary>
        internal static bool MostIsOwn => ownMost >= 0;

        /// <summary>The same for the most that may lie about.</summary>
        internal static bool MostSettledIsOwn => ownMostSettled >= 0;

        /// <summary>How many move.</summary>
        internal static int Moving { get; private set; }

        /// <summary>How many lie still.</summary>
        internal static int Settled { get; private set; }

        /// <summary>The part that comes apart just now: it is not the one to make room for what comes off it.</summary>
        internal static BakedBody ComingApart { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ownMost = ownMostSettled = -1;
            Moving = Settled = 0;
            ComingApart = null;
        }

        /// <summary>One more moves.</summary>
        internal static void Comes() => Moving++;

        /// <summary>One that moved lies still.</summary>
        internal static void Stops()
        {
            Moving--;
            Settled++;
        }

        /// <summary>One that lay still moves again.</summary>
        internal static void GoesOn()
        {
            Settled--;
            Moving++;
        }

        /// <summary>One is gone.</summary>
        /// <param name="lay">Whether it lay still.</param>
        internal static void Goes(bool lay)
        {
            if (lay) Settled--;
            else Moving--;
        }

        /// <summary>
        /// Whether one more may move. At the limit the smallest piece of loose rubble anywhere gives up its body for it (it
        /// goes on as visual debris).
        /// </summary>
        /// <param name="must">A large part: it always may, for the limit is for rubble, and a falling storey is the collapse itself.</param>
        /// <returns>False: it goes without a body.</returns>
        internal static bool HasRoom(bool must)
        {
            int most = Most, limit = RuptureManager.BodyLimit;
            // (Held down for the frame time: what moves already stays, and only what comes now does without.)
            if (!must && limit < most && Moving >= limit) return false;
            return Moving < most || GiveUpOne() || must;
        }

        static bool GiveUpOne()
        {
            BakedBody least = null;
            float mass = float.MaxValue;
            foreach (var building in BakedBuilding.All)
            {
                var all = building.bodies.all;
                var weights = building.bodies.weights;
                for (int i = 0; i < all.Count; i++)
                    if (weights[i] < mass && IsCrumb(all[i]))
                    {
                        mass = weights[i];
                        least = all[i];
                    }
            }

            if (least == null) return false;
            least.building.connectivity.Crumble(least);
            return true;
        }

        static bool IsCrumb(BakedBody b) => b.active && !b.frozen && b != ComingApart && b.elements.Count == 0 && b.pieces.Count <= 2;

        /// <summary>
        /// More can move than the limit allows without anything new coming loose: settled rubble that is knocked moves again,
        /// and a large part, which always gets a body, comes apart into small ones. The lightest of the small ones then crumble.
        /// </summary>
        internal static void Keep()
        {
            int over = Moving - Most;
            if (over <= 0) return;
            small.Clear();
            foreach (var building in BakedBuilding.All)
            {
                if (building.IsReplayed) continue;
                foreach (var b in building.bodies.all) if (b.active && !b.frozen && !b.Large) small.Add(b);
            }

            if (small.Count > over) small.Sort(LightestFirst);
            for (int i = 0; i < small.Count && Moving > Most; i++) if (small[i].active) small[i].building.connectivity.Crumble(small[i]);
            small.Clear();
        }

        static float WeightOf(BakedBody b) => b.building.bodies.weights[b.id];

        // (Of two as heavy the older building's goes first, and the older of one building's: never the order Unity has them in.)
        static int LightestFirst(BakedBody a, BakedBody b)
        {
            int by = WeightOf(a).CompareTo(WeightOf(b));
            if (by != 0) return by;
            return a.building == b.building ? a.id.CompareTo(b.id) : ((ITakesTurns)a.building).Place.CompareTo(((ITakesTurns)b.building).Place);
        }
    }
}
