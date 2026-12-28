using UnityEngine;

namespace Rupture
{
    // Dust and chips go with the wind (RuptureWind, RuptureVortex).
    public partial class RuptureDust
    {
        static ParticleSystem.Particle[] blown = new ParticleSystem.Particle[512];

        // (After a playback has set how fast the dust goes.)
        void LateUpdate()
        {
            if (!Airflow.Any) return;
            foreach (var ps in Systems()) Blow(ps);
        }

        static void Blow(ParticleSystem ps)
        {
            int n = ps.particleCount;
            if (n == 0) return;
            if (blown.Length < n) blown = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(n)];
            n = ps.GetParticles(blown);
            var main = ps.main;
            float dt = (main.useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) * main.simulationSpeed;
            // (Yours may live in its own space.)
            var space = main.simulationSpace switch
            {
                ParticleSystemSimulationSpace.Local => ps.transform,
                ParticleSystemSimulationSpace.Custom => main.customSimulationSpace,
                _ => null,
            };
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                Vector3 at = blown[i].position, velocity = blown[i].velocity;
                if (space) { at = space.TransformPoint(at); velocity = space.TransformVector(velocity); }
                if (!Airflow.At(at, velocity, out var push)) continue;
                velocity += push * dt;
                blown[i].velocity = space ? space.InverseTransformVector(velocity) : velocity;
                any = true;
            }
            if (any) ps.SetParticles(blown, n);
        }
    }
}
