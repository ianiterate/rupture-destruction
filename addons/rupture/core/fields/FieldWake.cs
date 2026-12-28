// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Settled rubble that a field sets moving: so many parts a step, the nearest to the field's middle first. What has to wait
    /// its turn keeps what the field gave it meanwhile, so a quick wave does not lose it.
    /// </summary>
    sealed class FieldWake
    {
        sealed class Waiting
        {
            internal BakedBody part;
            internal int use;
            internal float off;
            internal Vector3 velocity;

            internal bool Lies => part && part.active && part.use == use && part.frozen && !part.IsLeaving;
        }

        readonly List<Waiting> waiting = new();
        readonly Dictionary<BakedBody, Waiting> of = new();

        /// <summary>Whether some wait that may still go.</summary>
        internal bool CanGoOn => waiting.Count > 0 && HasRoom;

        static bool HasRoom => BodyBudget.Moving < Mathf.Min(BodyBudget.Most, RuptureManager.BodyLimit);

        /// <summary>A part is to go along.</summary>
        /// <param name="part">The part.</param>
        /// <param name="off">How far it is from the field's middle, 0 to 1.</param>
        /// <param name="velocity">The speed the field gave it in this step, m/s.</param>
        internal void Add(BakedBody part, float off, Vector3 velocity)
        {
            if (!of.TryGetValue(part, out var one) || one.use != part.use)
            {
                if (one != null) waiting.Remove(one);
                of[part] = one = new Waiting { part = part, use = part.use };
                waiting.Add(one);
            }

            one.off = off;
            one.velocity += velocity;
        }

        /// <summary>Sets those moving whose turn it is.</summary>
        /// <returns>How many.</returns>
        internal int Step()
        {
            if (waiting.Count == 0) return 0;
            waiting.Sort(NearestFirst);
            int woken = 0, done = 0;
            for (; done < waiting.Count; done++)
            {
                var one = waiting[done];
                if (one.Lies)
                {
                    if (!HasRoom || !FieldShare.Take(1)) break;
                    one.part.building.bodies.Unfreeze(one.part);
                    woken++;
                }

                // (One that something else set moving meanwhile, what it lay on for one, goes along as well.)
                if (one.part && one.part.active && one.part.use == one.use && !one.part.frozen) one.part.rb.linearVelocity += one.velocity;
                of.Remove(one.part);
            }

            waiting.RemoveRange(0, done);
            if (woken > 0) BodyBudget.Keep();
            return woken;
        }

        // (Of two as far the one of the older building goes first, and the older of one building's: the same in every round.)
        static int NearestFirst(Waiting a, Waiting b)
        {
            int by = a.off.CompareTo(b.off);
            if (by != 0 || !a.part || !b.part) return by;
            return a.part.building == b.part.building ? a.part.id.CompareTo(b.part.id) : ((ITakesTurns)a.part.building).Place.CompareTo(((ITakesTurns)b.part.building).Place);
        }

        /// <summary>None waits any more.</summary>
        internal void Forget()
        {
            waiting.Clear();
            of.Clear();
        }
    }
}
