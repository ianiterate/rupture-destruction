// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Added at run time to the pieces of a <see cref="BreakableObject"/> that hold together (see
    /// <see cref="BreakableObject.holdTogether"/>), and to each part that falls as one: a blow on it, by a
    /// collision or a <see cref="RuptureProjectile"/>, breaks off more pieces through
    /// <see cref="BreakableObject.Strike"/>. Not meant to be added by hand.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public class RupturePiece : MonoBehaviour, IRuptureTarget, IRuptureBladeTarget, IStruck
    {
        /// <summary>The object the piece was broken from.</summary>
        public BreakableObject owner;

        // In which order they were made: that is the same with every run, and what the engine numbers them by is not.
        static int made;
        int number;

        void Awake() => number = Next();

        static int Next() => ++made;

        /// <inheritdoc />
        public bool StruckBy(Rigidbody striker, Vector3 point, Vector3 normal, float closingSpeed, float strikerRadius)
        {
            if (!owner || !owner.Blows.BrokenBy(striker) || owner.Blows.Counted(striker)) return false;
            var mine = GetComponentInParent<Rigidbody>();
            return owner.Strike(point, Vector3.zero, owner.Blows.OnAPiece(mine, striker, closingSpeed));
        }

        /// <inheritdoc />
        public bool CutBy(in BladeCut cut) =>
            owner && cut.Blade.strikeEnergy > 0f && owner.Strike(cut.Point, Vector3.zero, cut.Blade.strikeEnergy);

        void OnCollisionEnter(Collision collision)
        {
            if (!owner || !owner.breakOnCollision || !owner.Blows.BrokenBy(collision.collider)) return;
            // A Rupture Projectile has had its say just before contact.
            if (collision.rigidbody && collision.rigidbody.TryGetComponent<RuptureProjectile>(out _)) return;
            if (!IsTheirs(collision, GetComponentInParent<Rigidbody>())) NearMiss.Tell(this, collision);
        }

        /// <inheritdoc />
        void IStruck.Struck(in Meeting blow)
        {
            if (owner) owner.Strike(blow.point, Vector3.zero, owner.Blows.OnAPiece(GetComponentInParent<Rigidbody>(), blow.Striker, blow.closing.magnitude));
        }

        // Two parts of the same object meeting both hear of it: only one of them strikes, the moving one first. Whether that is the other one.
        bool IsTheirs(Collision collision, Rigidbody mine)
        {
            var theirs = collision.collider.GetComponentInParent<RupturePiece>();
            if (!theirs || theirs == this || theirs.owner != owner) return false;
            bool moving = mine && !mine.isKinematic, theirsMoving = collision.rigidbody && !collision.rigidbody.isKinematic;
            return moving == theirsMoving ? number > theirs.number : theirsMoving;
        }
    }
}
