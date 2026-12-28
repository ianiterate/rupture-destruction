// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>The energy of blows too weak to break an object, which adds up.</summary>
    sealed class BlowDamage
    {
        readonly BreakableObject target;

        /// <summary>The energy of the blows it has taken without breaking, J.</summary>
        internal float taken;
        Rigidbody lastFrom;
        float lastTime = float.NegativeInfinity;

        /// <summary>Initializes a new instance of the <see cref="BlowDamage"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal BlowDamage(BreakableObject target)
        {
            this.target = target;
        }

        /// <summary>A blow's energy with what earlier ones left, when damage adds up.</summary>
        internal float With(float energy) => target.damageAddsUp ? energy + taken : energy;

        /// <summary>
        /// A blow that broke nothing leaves its energy behind, when damage adds up and it is no mere touch. One striker's blow
        /// counts once: a projectile is asked before it arrives, step after step, and then touches.
        /// </summary>
        internal void Remember(float energy, Rigidbody striker = null)
        {
            if (!target.damageAddsUp || energy <= 0f || energy < target.BreakEnergy * target.ignoreBelow) return;
            if (striker && striker == lastFrom && Time.time - lastTime < 0.5f) return;
            lastFrom = striker; lastTime = Time.time;
            Keep(taken + energy);
        }

        /// <summary>What it has taken by now.</summary>
        internal void Keep(float total)
        {
            taken = total;
            target.TellDamaged();
        }

        /// <summary>It is as good as new.</summary>
        internal void Forget() => taken = 0f;
    }
}
