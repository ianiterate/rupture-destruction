// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// When Rupture's own parts have their turn in a physics step: after a game's scripts (which are at 0 unless they say
    /// otherwise), so that what those do counts in the same step, and always in this order.
    /// </summary>
    static class TurnOrder
    {
        internal const int Air = 100, AfterAir = 101, Heater = 105, Activator = 110, Bomb = 115, Projectile = 120, Meltable = 125, Building = 130, Behind = 140;
    }

    /// <summary>Something that acts once every physics step, in one fixed place among its like.</summary>
    interface ITakesTurns
    {
        /// <summary>Its place, from 1 on. 0: it has none yet.</summary>
        int Place { get; set; }

        /// <summary>What it does in one physics step.</summary>
        void TakeTurn();
    }

    /// <summary>What the lists of all kinds have in common: they begin empty in every play, also where the Editor keeps what is static.</summary>
    abstract class Turns
    {
        static readonly List<Turns> kinds = new();

        /// <summary>Initializes a new instance of the <see cref="Turns"/> class: the list of one kind.</summary>
        protected Turns() => kinds.Add(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            foreach (var kind in kinds) kind.Clear();
        }

        /// <summary>Forgets all of them.</summary>
        protected abstract void Clear();
    }

    /// <summary>
    /// All enabled components of one kind, in the order they stand in the scene; those that come later follow. Unity calls
    /// components of one kind in any order it likes, and in another one after they moved to a new scene or were switched off and on.
    /// So the first that Unity calls in a step has all of them take their turn, in this order.
    /// </summary>
    /// <typeparam name="T">The kind of component.</typeparam>
    sealed class Turns<T> : Turns
        where T : MonoBehaviour, ITakesTurns
    {
        readonly List<T> here = new();
        readonly List<T> acting = new();
        readonly List<int> pathA = new(), pathB = new();
        int places;
        double taken = double.NegativeInfinity;

        /// <summary>All that are enabled.</summary>
        internal IReadOnlyList<T> All => here;

        internal void Add(T one)
        {
            // (Switched off and on again it has its old place back.)
            int at = here.Count;
            if (one.Place > 0) while (at > 0 && (here[at - 1].Place == 0 || here[at - 1].Place > one.Place)) at--;
            here.Insert(at, one);
        }

        internal void Remove(T one) => here.Remove(one);

        /// <inheritdoc />
        protected override void Clear()
        {
            here.Clear();
            acting.Clear();
            places = 0;
            taken = double.NegativeInfinity;
        }

        /// <summary>Called by each of them in its FixedUpdate.</summary>
        /// <returns>True for the first call in a step: all of them have had their turn.</returns>
        internal bool Take()
        {
            double now = Time.fixedTimeAsDouble;
            if (now <= taken) return false;
            taken = now;
            GivePlaces();
            acting.Clear();
            acting.AddRange(here);
            foreach (var one in acting)
            {
                // (One before it may have switched it off or taken it away.)
                if (!one || !one.isActiveAndEnabled) continue;
                try { one.TakeTurn(); }
#pragma warning disable CA1031 // As Unity does it: what goes wrong in one does not keep the others from their turn.
                catch (System.Exception e) { Debug.LogException(e, one); }
#pragma warning restore CA1031
            }

            return true;
        }

        // Those that came since the last step get their places in the order they stand in the scene.
        void GivePlaces()
        {
            int first = here.Count;
            while (first > 0 && here[first - 1].Place == 0) first--;
            if (first == here.Count) return;
            // (A stable sort, by insertion: what the scene does not tell apart stays in the order it came.)
            for (int i = first + 1; i < here.Count; i++)
            {
                T one = here[i];
                int at = i;
                for (; at > first && Before(one, here[at - 1]); at--) here[at] = here[at - 1];
                here[at] = one;
            }

            for (int i = first; i < here.Count; i++) here[i].Place = ++places;
        }

        bool Before(T a, T b)
        {
            if (a.gameObject.scene != b.gameObject.scene) return false;
            PathOf(a.transform, pathA);
            PathOf(b.transform, pathB);
            for (int i = 1; i <= pathA.Count && i <= pathB.Count; i++)
            {
                int byIndex = pathA[^i].CompareTo(pathB[^i]);
                if (byIndex != 0) return byIndex < 0;
            }
            return pathA.Count < pathB.Count;
        }

        // From the thing itself up to its root: where each stands among its brothers.
        static void PathOf(Transform t, List<int> path)
        {
            path.Clear();
            for (; t; t = t.parent) path.Add(t.GetSiblingIndex());
        }
    }
}
