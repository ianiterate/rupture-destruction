// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    /// <summary>The loose bodies that a field holds still where they are. Each goes on as it went once it is let go.</summary>
    sealed class FieldHold
    {
        // A part of a building is stopped and set going by the building (`use`: it may be another part by then), any other body by itself.
        readonly struct Hung
        {
            internal readonly Rigidbody body;
            internal readonly BakedBody part;
            readonly int use;
            readonly Vector3 velocity, spin;

            internal Hung(Rigidbody body, BakedBody part)
            {
                (this.body, this.part) = (body, part);
                use = part ? part.use : 0;
                (velocity, spin) = (body.linearVelocity, body.angularVelocity);
            }

            // Whether it is still ours to let go: not gone, nor set going by something else.
            internal bool IsHeld => part ? part.active && part.use == use && part.left.Hangs : body && body.isKinematic && body.detectCollisions;

            internal void LetGo()
            {
                if (part) { part.left.GoOn(); return; }
                body.isKinematic = false;
                body.linearVelocity = velocity;
                body.angularVelocity = spin;
            }
        }

        readonly List<Hung> held = new();

        /// <summary>How many it holds.</summary>
        internal int Count => held.Count;

        /// <summary>Holds one more.</summary>
        /// <param name="body">A body that moves, or could.</param>
        internal void Take(Rigidbody body)
        {
            var hung = new Hung(body, body.TryGetComponent<BakedBody>(out var part) ? part : null);
            if (part) part.left.Hang();
            else body.isKinematic = true;
            // (A part that lay still already is settled rubble from now on, and nobody's to let go.)
            if (hung.IsHeld) held.Add(hung);
        }

        /// <summary>Lets go of what the field does not reach any more.</summary>
        internal void Follow(RuptureField field)
        {
            int let = 0;
            for (int i = held.Count - 1; i >= 0; i--)
            {
                bool still = held[i].IsHeld;
                if (still && field.hold && field.Reaches(held[i].body)) continue;
                if (still) { held[i].LetGo(); let++; }
                held.RemoveAt(i);
            }

            if (let > 0) BodyBudget.Keep();
        }

        /// <summary>Lets go of all of it.</summary>
        internal void LetGo()
        {
            if (held.Count == 0) return;
            foreach (var one in held) if (one.IsHeld) one.LetGo();
            held.Clear();
            BodyBudget.Keep();
        }
    }
}
