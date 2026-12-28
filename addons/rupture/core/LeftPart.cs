// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>What <see cref="LeftBehind"/> knows of one loose part: how long it has been out of view, and how it moved when it was stopped.</summary>
    abstract class LeftPart
    {
        internal readonly Rigidbody body;
        internal float outFor;              // s
        internal bool held;                 // stopped in the middle of its fall: it goes on when the camera comes near again
        bool byField;
        Vector3 velocity, spin;

        /// <summary>Initializes a new instance of the <see cref="LeftPart"/> class.</summary>
        /// <param name="body">What the part moves as.</param>
        protected LeftPart(Rigidbody body) => this.body = body;

        /// <summary>From its middle to its furthest corner, m.</summary>
        internal abstract float Radius { get; }

        /// <summary>Whether it has come to rest.</summary>
        internal abstract bool Lies { get; }

        /// <summary>Whether something far heavier touches it: then it stays free to be shoved.</summary>
        internal virtual bool IsPushed => false;

        /// <summary>Whether a field holds it where it is (see <see cref="FieldHold"/>): it is not put down, and no camera lets it go.</summary>
        internal bool Hangs => held && byField;

        /// <summary>Forgets what it knew: a pooled body is another part now.</summary>
        internal void Renew(float outAlready)
        {
            outFor = outAlready;
            held = false;
        }

        /// <summary>Stops it where it is.</summary>
        internal void Hold()
        {
            velocity = body.linearVelocity;
            spin = body.angularVelocity;
            byField = false;
            held = Stop();
        }

        /// <summary>A field stops it where it is, and is the one to let it go on.</summary>
        internal void Hang()
        {
            Hold();
            byField = true;
        }

        /// <summary>It goes on as it went when it was stopped.</summary>
        internal void GoOn()
        {
            if (held) LetGo();
        }

        /// <summary>Its body moves again: as fast as it did.</summary>
        internal void Resume()
        {
            if (!held) return;
            held = false;
            body.linearVelocity = velocity;
            body.angularVelocity = spin;
        }

        /// <summary>Takes it out of the scene.</summary>
        internal void TakeAway()
        {
            held = false;
            Remove();
        }

        /// <summary>Stops its body.</summary>
        /// <returns>Whether that was in the middle of its fall.</returns>
        protected abstract bool Stop();

        /// <summary>Has its body move again, and calls <see cref="Resume"/>.</summary>
        protected abstract void LetGo();

        /// <summary>Takes its body out of the scene.</summary>
        protected abstract void Remove();
    }
}
