using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A light cannon for whoever walks: the rifle's bullet, thirty times as heavy. It breaks pieces out of walls and bends steel.</summary>
    public sealed class CannonTool : RifleTool
    {
        /// <inheritdoc />
        internal override string Title => "Cannon";

        /// <inheritdoc />
        private protected override Grip Holds() => new()
        {
            Model = "Cannon", Looks = new[] { Paints.Gun, Paints.Rubber, Stores.Look("Orange") },
            At = new Vector3(0.17f, -0.215f, 0.36f), Muzzle = new Vector3(0f, 0.036f, 0.81f), Port = new Vector3(0.015f, 0.06f, 0.05f), Kick = 1.6f, Push = 0.075f, Flare = 0.8f,
        };

        /// <inheritdoc />
        private protected override (string Clip, float Loud) Sound => ("cannon", 0.55f);

        /// <inheritdoc />
        private protected override void Awake()
        {
            base.Awake();
            (calibre, bulletMass, muzzleSpeed, roundsPerMinute, spread) = (0.035f, 0.6f, 420f, 190f, 0.25f);
        }
    }
}
