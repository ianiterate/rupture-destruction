// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// What strikes an object, by a collision, a blast, a tool or a game's own damage: whether it is enough to break it, and
    /// what it leaves when it is not.
    /// </summary>
    sealed class ObjectBlows
    {
        readonly BreakableObject target;
        readonly PieceMaker maker;
        readonly HeldPieces held;
        readonly BlowCosts costs;
        readonly BlowDamage blowDamage;
        readonly ObjectCracks cracks;
        readonly ObjectDents dents;
        readonly ObjectBreaking breaking;
        readonly WaitingBlow waiting;

        // How large what strikes it is taken to be, m, for the dent it leaves; and how much of a blast does.
        const float Tool = 0.1f, Blast = 0.6f, IntoIt = 0.1f;

        // The last body whose blow a held piece passed on, and when.
        Rigidbody lastStriker;
        float lastStrikeTime = float.NegativeInfinity;

        /// <summary>Initializes a new instance of the <see cref="ObjectBlows"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectBlows(BreakableObject target)
        {
            this.target = target;
            maker = target.Maker;
            held = target.Held;
            costs = target.Costs;
            blowDamage = target.BlowDamage;
            cracks = target.Cracks;
            dents = target.Dents;
            breaking = target.Breaking;
            waiting = target.Waiting;
        }

        /// <summary>Whether something on this layer may break it by striking it.</summary>
        internal bool BrokenBy(Component other) => !other || (target.brokenBy.value & (1 << other.gameObject.layer)) != 0;

        // The energy two bodies can spend on each other in a blow: half the reduced mass times the closing speed
        // squared. Something with no body (the ground, a wall) counts as immovable.
        float BlowEnergy(Rigidbody other, float speed) => BlowEnergy(target.body, other, speed);

        /// <summary>The same for any two bodies (null or kinematic: immovable).</summary>
        internal static float BlowEnergy(Rigidbody a, Rigidbody b, float speed)
        {
            float mine = a && !a.isKinematic ? a.mass : float.PositiveInfinity;
            float theirs = b && !b.isKinematic ? b.mass : float.PositiveInfinity;
            float reduced = float.IsInfinity(mine) ? theirs : float.IsInfinity(theirs) ? mine : mine * theirs / (mine + theirs);
            return float.IsInfinity(reduced) ? 0f : 0.5f * reduced * speed * speed;
        }

        /// <summary>The energy of a blow on one of its pieces, J: of a coat that is still on its wall no more than its share (see <see cref="BlowCosts.OfCoat"/>).</summary>
        internal float OnAPiece(Rigidbody piece, Rigidbody striker, float speed)
        {
            float energy = BlowEnergy(piece, striker, speed);
            return piece && !piece.isKinematic ? energy : costs.OfCoat(energy);
        }

        /// <summary>A collision breaks it if it brings enough, with what earlier blows left.</summary>
        internal void Collided(in Meeting met)
        {
            if (!target.breakOnCollision || target.IsBroken || Time.time < target.quietUntil || !BrokenBy(met.theirs)) return;
            var striker = met.Striker;
            float blow = costs.OfCoat(BlowEnergy(striker, met.closing.magnitude)), energy = blowDamage.With(blow);
            if (!costs.Enough(met.point, energy))
            {
                TooWeak(met.point, blow, energy, striker);
                dents.Struck(met.point, met.normal, blow, Colliders.RadiusOf(met.theirs));
                return;
            }

            waiting.BreakSoon(met.point, striker ? striker.linearVelocity : Vector3.zero, energy);
        }

        /// <summary>Something is about to arrive: whether it breaks it.</summary>
        internal bool Met(Rigidbody striker, Vector3 point, float closingSpeed)
        {
            if (target.IsBroken || !BrokenBy(striker)) return false;
            float blow = costs.OfCoat(BlowEnergy(striker, closingSpeed)), energy = blowDamage.With(blow);
            if (!costs.Enough(point, energy)) { TooWeak(point, blow, energy, striker); return false; }
            // A real striker: the pieces are freed just before it arrives and it meets them by contact.
            waiting.BreakSoon(point, Vector3.zero, energy);
            return target.IsBroken;
        }

        // It breaks nothing: it cracks what it hit, and leaves its energy when damage adds up.
        void TooWeak(Vector3 point, float blow, float total, Rigidbody striker)
        {
            cracks.Struck(point, total, costs.Least);
            blowDamage.Remember(blow, striker);
        }

        /// <summary>A blow with what earlier ones left: too weak even so, it leaves its own.</summary>
        internal bool Strike(Vector3 point, Vector3 velocity, float energy)
        {
            float total = blowDamage.With(energy);
            if (!breaking.Strike(point, velocity, total))
            {
                TooWeak(point, energy, total, null);
                dents.Struck(point, velocity, energy, Tool);
                return false;
            }

            blowDamage.Forget();
            return true;
        }

        /// <summary>Damage of a game's own: it breaks once this and what earlier blows left are enough.</summary>
        internal bool Hurt(float energy, Vector3 point, Vector3 velocity, bool dent = true)
        {
            if (energy <= 0f) return false;
            float total = energy + blowDamage.taken;
            bool broke;
            if (held.objects != null) broke = breaking.Strike(point, velocity, total);
            else if (target.IsBroken) return false;
            else
            {
                broke = costs.Enough(point, total);
                if (broke) waiting.BreakSoon(point, velocity, total);
            }
            if (broke) blowDamage.Forget();
            else
            {
                cracks.Struck(point, total, costs.Least);
                if (dent) dents.Struck(point, velocity, energy, Tool);
                blowDamage.Keep(total);
            }

            return broke;
        }

        /// <summary>A blast: the mass it broke off, kg.</summary>
        internal float Blasted(Vector3 point, float energy, float radius, List<Rigidbody> thrown)
        {
            if (held.objects != null) return BlastHeld(point, energy, radius, thrown);
            if (target.IsBroken) return 0f;
            // Its share of the blast is what reaches its nearest surface.
            float away = Colliders.Nearest(target, point, out var at);
            if (away > radius) return 0f;
            float share = costs.OfCoat(RuptureBlast.Share(energy, away, radius));
            if (!costs.Enough(at, share))
            {
                cracks.Struck(at, share, costs.Least);
                dents.Struck(at, at - point, share * IntoIt, Blast);
                return 0f;
            }

            target.Break(at, Vector3.zero, share);
            thrown.AddRange(target.Pieces);
            return target.holdTogether ? maker.FreedMass(0) : target.Mass;
        }

        // A blast on the pieces that hold together: its share where it reaches the nearest of them.
        float BlastHeld(Vector3 point, float energy, float radius, List<Rigidbody> thrown)
        {
            float away = held.Nearest(point, out var at);
            if (away > radius) return 0f;
            int before = maker.spawned.Count;
            Strike(at, Vector3.zero, costs.OfCoat(RuptureBlast.Share(energy, away, radius)));
            for (int i = before; i < maker.spawned.Count; i++) thrown.Add(maker.spawned[i]);
            return maker.FreedMass(before);
        }

        /// <summary>An activator's ball reaches it: the mass that came loose, kg.</summary>
        internal float Reached(Vector3 point, float radius, Vector3 velocity, float energy)
        {
            if (target.IsBroken && held.objects == null) return 0f;
            // Where the ball is nearest to it: a held piece's middle, or its surface.
            float away = held.objects != null ? held.Nearest(point, out var at) : Colliders.Nearest(target, point, out at);
            if (away > radius) return 0f;
            int before = maker.spawned.Count;
            if (!Hurt(energy, at, velocity)) return 0f;
            // Holding together it loses what the blow freed; otherwise all of it breaks (at once, or when its cut is done).
            return held.objects != null ? maker.FreedMass(before) : target.Mass;
        }

        /// <summary>
        /// Whether a body's blow on one of its pieces is one that counted already: a striker sweeping through touches many pieces,
        /// and again next step.
        /// </summary>
        internal bool Counted(Rigidbody striker)
        {
            if (striker && lastStriker == striker && Time.time - lastStrikeTime < Time.fixedDeltaTime * 2.5f) return true;
            lastStriker = striker;
            lastStrikeTime = Time.time;
            return false;
        }

        /// <summary>No blow on its pieces is remembered.</summary>
        internal void Forget()
        {
            lastStriker = null;
            lastStrikeTime = float.NegativeInfinity;
        }
    }
}
