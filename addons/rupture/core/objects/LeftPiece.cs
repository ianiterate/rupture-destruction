// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using UnityEngine;

namespace Rupture
{
    /// <summary>A loose piece of a breakable object, or several that fall as one, for <see cref="LeftBehind"/>.</summary>
    sealed class LeftPiece : LeftPart
    {
        readonly Action remove;
        float radius = -1f;

        /// <summary>Initializes a new instance of the <see cref="LeftPiece"/> class.</summary>
        /// <param name="body">What it moves as.</param>
        /// <param name="remove">How it leaves the scene.</param>
        internal LeftPiece(Rigidbody body, Action remove)
            : base(body) => this.remove = remove;

        /// <inheritdoc />
        internal override float Radius
        {
            get
            {
                if (radius >= 0f) return radius;
                radius = 0f;
                foreach (var c in body.GetComponentsInChildren<Collider>())
                    radius = Mathf.Max(radius, (c.bounds.center - body.worldCenterOfMass).magnitude + c.bounds.extents.magnitude);
                return radius;
            }
        }

        /// <inheritdoc />
        internal override bool Lies => body.IsSleeping();

        /// <inheritdoc />
        protected override bool Stop()
        {
            body.isKinematic = true;
            return true;
        }

        /// <inheritdoc />
        protected override void LetGo()
        {
            body.isKinematic = false;
            Resume();
        }

        /// <inheritdoc />
        protected override void Remove() => remove();
    }
}
