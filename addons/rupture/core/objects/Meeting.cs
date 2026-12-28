// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>What hears of a collision, and wants to know only of what really strikes it.</summary>
    interface IStruck
    {
        /// <summary>Something has met it.</summary>
        /// <param name="blow">How.</param>
        void Struck(in Meeting blow);
    }

    /// <summary>How two things met.</summary>
    readonly struct Meeting
    {
        /// <summary>The collider of who is told, and the other one.</summary>
        internal readonly Collider mine, theirs;

        /// <summary>Where they met, the way from the other one to this one, and how fast they closed in, m/s.</summary>
        internal readonly Vector3 point, normal, closing;

        /// <summary>Initializes a new instance of the <see cref="Meeting"/> struct.</summary>
        internal Meeting(Collider mine, Collider theirs, Vector3 point, Vector3 normal, Vector3 closing)
        {
            this.mine = mine;
            this.theirs = theirs;
            this.point = point;
            this.normal = normal;
            this.closing = closing;
        }

        /// <summary>Initializes a new instance of the <see cref="Meeting"/> struct, as Unity told of it.</summary>
        /// <param name="collision">With a contact.</param>
        internal Meeting(Collision collision)
        {
            var contact = collision.GetContact(0);
            mine = contact.thisCollider;
            theirs = collision.collider;
            point = contact.point;
            normal = contact.normal;
            closing = collision.relativeVelocity;
        }

        /// <summary>The other one's body. Null: it has none.</summary>
        internal Rigidbody Striker => theirs ? theirs.attachedRigidbody : null;

        /// <summary>This one's body. Null: it has none.</summary>
        internal Rigidbody Body => mine ? mine.attachedRigidbody : null;
    }
}
