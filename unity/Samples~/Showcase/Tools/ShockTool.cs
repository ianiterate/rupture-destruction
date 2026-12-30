using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A shockwave that starts where the mouse points and runs outward: whatever it passes takes its damage and its push.</summary>
    public sealed class ShockTool : HandTool
    {
        const float Life = 8f;      // s

        RuptureField pattern;

        /// <inheritdoc />
        internal override string Title => "Shockwave";

        /// <inheritdoc />
        internal override string Hint => "Click: a wave runs outward from there";

        /// <inheritdoc />
        private protected override object Works => pattern;

        /// <inheritdoc />
        private protected override string[] First => new[] { "damage", "radius", "lift", "weaken", "waveSpeed", "waveLength", "falloff", "outward", "noise" };

        // (As the ready-made one: near by it takes walls along, far off only glass.)
        void Awake() => pattern = Made.Of<RuptureField>(transform, "Shockwave", default, one =>
        {
            (one.fromStart, one.falloff, one.damage, one.radius) = (false, BlastFalloff.Quick, 160f, 18f);
            (one.waveSpeed, one.waveLength, one.outward, one.lift) = (45f, 3f, 260f, 25f);
        });

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            if (!aim.Met) return;
            var wave = Made.Of<RuptureField>(Thrown.transform, "Shockwave", aim.Point + Vector3.up * 0.8f, Subject.CopyTo);
            var look = Made.Of<Shock>(Thrown.transform, "Look");
            wave.Fire();
            look.At(aim.Point, wave.radius, wave.waveSpeed, wave.delay);
            In.Common.Eye.Shake(0.55f);
            In.Common.Sounds.Play("explosion", aim.Point, 0.4f);
            Destroy(look.gameObject, Life);
            Destroy(wave.gameObject, Life);
        }
    }
}
