using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Moving air: thin streaks that go forward from here. Only its look.</summary>
    public sealed class Streaks : MonoBehaviour
    {
        ParticleSystem all;

        /// <summary>Whether it blows.</summary>
        internal bool Blows { get => all.isEmitting; set => all.Run(value); }

        /// <summary>Puts them there.</summary>
        /// <param name="under">What they belong to.</param>
        /// <param name="at">Where, as seen from it.</param>
        /// <param name="half">Half as wide and half as high as the air that moves, m.</param>
        internal static Streaks Put(Transform under, Vector3 at, Vector2 half)
        {
            var made = Made.Of<Streaks>(under, "Streaks", at);
            made.all = Puffs.Make(made.transform, "Air", new Cloud
            {
                Look = "Mist", Count = 160, Burst = false, Life = 0.9f, Speed = (16f, 26f), Size = (0.012f, 0.02f), Stays = true,
                Colours = new Color[] { new(1f, 0.97f, 0.92f, 0f), new(1f, 0.97f, 0.92f, 0.32f), new(1f, 0.97f, 0.92f, 0f) },
            });
            var box = made.all.shape;
            (box.shapeType, box.scale, box.randomDirectionAmount) = (ParticleSystemShapeType.Box, new Vector3(2f * half.x, 2f * half.y, 2f), 0.02f);
            var drawn = made.all.GetComponent<ParticleSystemRenderer>();
            (drawn.renderMode, drawn.lengthScale, drawn.velocityScale) = (ParticleSystemRenderMode.Stretch, 1f, 0.055f);
            return made;
        }
    }
}
