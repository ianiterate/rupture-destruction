// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // Small debris goes with the wind (RuptureWind, RuptureVortex): what flies, and what lies if the wind can lift or slide it.
    public partial class RuptureDebris
    {
        // A push along the ground that gets a piece at rest going, m/s2 (it grips the ground by about half its weight).
        const float Slides = 4.5f;

        void Blow(float dt)
        {
            if (!Airflow.Any || dt <= 0f) return;
            float weight = -Physics.gravity.y;
            int n = state.Length;
            for (int i = tail, c = 0; c < alive; c++, i = (i + 1) % n)
            {
                byte s = state[i];
                if ((s != Flying && s != Resting) || !Airflow.At(position[i], velocity[i], out var push)) continue;
                Vector3 v = velocity[i] + push * dt;
                if (s == Resting)
                {
                    var along = new Vector3(push.x, 0f, push.z);
                    if (push.y < weight && along.sqrMagnitude < Slides * Slides) continue;
                    // (Off with a jerk: any slower and it would count as lying still again at once.)
                    v += along.normalized * 0.3f;
                    state[i] = Flying;
                }
                velocity[i] = v;
            }
        }
    }
}
