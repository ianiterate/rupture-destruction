using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A whirlwind that stands where the mouse points and goes along with it.</summary>
    public sealed class TwisterTool : HandTool
    {
        const float Follows = 7f;   // m/s

        RuptureVortex vortex;
        TwisterLook look;
        Hum howl;

        /// <inheritdoc />
        internal override string Title => "Twister";

        /// <inheritdoc />
        internal override string Hint => "Hold: a whirlwind that follows the mouse";

        /// <inheritdoc />
        private protected override object Works => vortex;

        /// <inheritdoc />
        private protected override string[] First => new[] { "radius", "height", "swirl", "pull", "lift", "eye", "heaviest" };

        void Awake()
        {
            vortex = Made.Of<RuptureVortex>(transform, "Twister", default, one => one.enabled = false);
            look = Made.Of<TwisterLook>(vortex.transform, "Look");
            howl = Hum.Put(vortex.transform, "wind", 0.8f, 0.8f);
            howl.Pitch = 0.8f;
        }

        static Vector3 Foot(in Aim aim) => new(aim.Point.x, 0f, aim.Point.z);

        /// <inheritdoc />
        internal override void Press(in Aim aim) => vortex.transform.position = Foot(aim);

        /// <inheritdoc />
        internal override void Hold(in Aim aim, float step)
        {
            Blow(true);
            vortex.transform.position = Vector3.MoveTowards(vortex.transform.position, Foot(aim), Follows * step);
            look.Fit(vortex.radius, vortex.height, vortex.swirl);
        }

        /// <inheritdoc />
        internal override void Let() => Blow(false);

        void Blow(bool on) => (vortex.enabled, look.Blows, howl.Strength) = (on, on, on ? 1f : 0f);
    }
}
