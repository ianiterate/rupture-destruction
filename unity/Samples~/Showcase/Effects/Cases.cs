using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The empty cases that a gun throws out: they tumble, hop on the floor and lie there for a moment. All of them are one cloud of particles.</summary>
    public sealed class Cases : MonoBehaviour
    {
        const float Life = 3f;      // s

        ParticleSystem all;

        /// <summary>Puts them there.</summary>
        /// <param name="under">The gun.</param>
        /// <param name="floor">Something whose foot is on the floor they fall on.</param>
        internal static Cases Put(Transform under, Transform floor)
        {
            var made = Made.Of<Cases>(under, "Cases");
            // (Up, and a little to the right.)
            made.transform.localRotation = Quaternion.LookRotation(new Vector3(0.75f, 1f, -0.12f));
            made.all = Puffs.Make(made.transform, "Cases", new Cloud { Count = 60, Life = Life, Spread = 12f, Speed = (1.5f, 2.4f), Rises = -9.8f, Size = (0.5f, 0.56f), Stays = true });
            made.Dress(floor);
            return made;
        }

        void Dress(Transform floor)
        {
            var drawn = all.GetComponent<ParticleSystemRenderer>();
            var brass = Paints.Steel(new Color(0.86f, 0.62f, 0.27f), 0.32f);
            var shape = new Shape().Turn(brass, new Vector3[] { new(-0.02f, 0.0055f), new(0.012f, 0.0055f), new(0.015f, 0.0038f), new(0.021f, 0.0038f) }, 10);
            (drawn.renderMode, drawn.mesh, drawn.sharedMaterial, drawn.alignment) = (ParticleSystemRenderMode.Mesh, shape.Make("Case"), brass, ParticleSystemRenderSpace.World);
            var comes = all.emission;
            comes.enabled = false;
            var colours = all.colorOverLifetime;
            colours.enabled = false;
            var main = all.main;
            (main.startRotation3D, main.startRotationX, main.startRotationY, main.startRotationZ) = (true, new(0f, 6.28f), new(0f, 6.28f), new(0f, 6.28f));
            var turns = all.rotationOverLifetime;
            (turns.enabled, turns.separateAxes, turns.x, turns.y, turns.z) = (true, true, new(-14f, 14f), new(-9f, 9f), new(-14f, 14f));
            var hops = all.collision;
            (hops.enabled, hops.type, hops.bounce, hops.dampen, hops.radiusScale) = (true, ParticleSystemCollisionType.Planes, 0.35f, 0.4f, 0.006f);
            hops.AddPlane(floor);
        }

        /// <summary>Has their look ready before the first one comes out.</summary>
        /// <param name="at">A point in sight.</param>
        internal void Ready(Vector3 at) => all.Ready(at);

        /// <summary>One comes out.</summary>
        internal void One() => all.Emit(1);
    }
}
