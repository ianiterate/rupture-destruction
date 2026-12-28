// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Added at run time to a <see cref="RuptureProjectile"/> as small as a bullet: it leaves a mark where it strikes, one each time it is fired. Not meant to be added by hand.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    sealed class ProjectileMarks : MonoBehaviour, IStruck
    {
        const float AsFast = 0.99f;     // of the speed it struck with: what bounces off or slides on is slower

        RuptureProjectile projectile;
        float struckAt;             // how fast it struck what stopped it, m/s; 0: nothing did yet

        void Awake() => projectile = GetComponent<RuptureProjectile>();

        void OnEnable() => struckAt = 0f;

        // (What it broke out of its way just before is not struck any more: this is what stopped it.)
        void OnCollisionEnter(Collision collision) => NearMiss.Tell(this, collision);

        /// <inheritdoc />
        void IStruck.Struck(in Meeting blow)
        {
            if (!projectile || !projectile.leavesMarks) return;
            float speed = blow.closing.magnitude;
            // What stopped it bears its mark. From there it bounces and tumbles on, and would leave one wherever it touches: only one that
            // comes as fast again has been fired anew.
            if (speed < struckAt * AsFast) return;
            struckAt = speed;
            Vector3 way = speed > 1e-3f ? blow.closing / speed : blow.normal;
            RuptureMarks.Struck(blow.theirs, blow.point, blow.normal, projectile.Reach(way), speed);
        }
    }
}
