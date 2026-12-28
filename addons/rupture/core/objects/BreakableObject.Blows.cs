// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // What strikes it: a collision, a blast, a tool, a blade, or a game's own damage.
    public partial class BreakableObject : IRuptureBladeTarget, IRuptureActivatorTarget, IRuptureFieldTarget, IStruck
    {
        /// <summary>The energy of the blows it has taken without breaking, J (see <see cref="damageAddsUp"/>). Back to zero when it breaks or is restored.</summary>
        public float Damage => BlowDamage.taken;

        /// <summary>The damage it has taken as a share of what breaks it: 0 untouched, 1 about to break.</summary>
        public float DamageShare => BreakEnergy > 0f ? Mathf.Clamp01(BlowDamage.taken / BreakEnergy) : 0f;

        /// <summary>Raised when a blow left damage without breaking anything: the object and its damage so far, J.</summary>
        public event System.Action<BreakableObject, float> Damaged;

        internal void TellDamaged() => Damaged?.Invoke(this, BlowDamage.taken);

        /// <summary>
        /// A blow on the pieces that still hold together (after the first break, with <see cref="holdTogether"/>
        /// on): frees the piece it lands on, if its energy is enough for that one, then the others it can around the
        /// point, and lets whatever no longer rests on the base fall. A piece costs its share of <see cref="BreakEnergy"/>,
        /// more the further from the blow it lies. An object still whole that the blow is too weak for stays whole. <paramref name="energy"/> is the blow's energy, J; <paramref name="velocity"/> what the freed
        /// pieces near the point are thrown with (zero when a real body strikes them by contact).
        /// </summary>
        /// <param name="point">Where it was struck, world space.</param>
        /// <param name="velocity">The velocity the freed pieces near the point are thrown with.</param>
        /// <param name="energy">The blow's energy, J.</param>
        /// <returns>True if any piece came loose.</returns>
        public bool Strike(Vector3 point, Vector3 velocity, float energy) => Blows.Strike(point, velocity, energy);

        /// <summary>
        /// Hurt it by <paramref name="energy"/> joules at a point, from a game's own weapon: a bullet, a tool, a
        /// spell. The energy is added to what earlier blows left; when the total is enough it breaks (or, holding
        /// together, loses the pieces that much energy frees) and the damage starts again from zero. Works
        /// whether or not <see cref="damageAddsUp"/> is on, which only decides what collisions do.
        /// </summary>
        /// <param name="energy">The blow's energy, J.</param>
        /// <param name="point">Where it lands, world space.</param>
        /// <param name="velocity">What the freed pieces near the point are thrown with.</param>
        /// <returns>True if anything broke.</returns>
        public bool ApplyDamage(float energy, Vector3 point, Vector3 velocity = default) => Blows.Hurt(energy, point, velocity);

        void OnCollisionEnter(Collision collision)
        {
            if (breakOnCollision && !IsBroken) NearMiss.Tell(this, collision);
        }

        /// <inheritdoc />
        void IStruck.Struck(in Meeting blow) => Blows.Collided(blow);

        /// <inheritdoc />
        public bool StruckBy(Rigidbody striker, Vector3 point, Vector3 normal, float closingSpeed, float strikerRadius) => Blows.Met(striker, point, closingSpeed);

        /// <inheritdoc />
        Bounds IRuptureBlastTarget.WorldBounds => BoundsNow;

        /// <inheritdoc />
        Bounds IRuptureFieldTarget.WorldBounds => BoundsNow;

        Bounds BoundsNow => Held.objects != null ? Held.Box() : Sources.ShownBounds();

        /// <inheritdoc />
        void IRuptureFieldTarget.InField(RuptureField field) => InField.Take(field, BoundsNow);

        /// <inheritdoc />
        float IRuptureBlastTarget.Blasted(Vector3 point, float energy, float radius, List<Rigidbody> thrown) => Blows.Blasted(point, energy, radius, thrown);

        /// <inheritdoc />
        bool IRuptureBladeTarget.CutBy(in BladeCut cut) => Slicing.CutBy(cut);

        /// <inheritdoc />
        float IRuptureActivatorTarget.Reached(Vector3 point, float radius, Vector3 velocity, float energy) => Blows.Reached(point, radius, velocity, energy);
    }
}
