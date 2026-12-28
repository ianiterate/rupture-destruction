using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A ball that breaks whatever it reaches, with nothing to strike it: how a scripted event brings something down.</summary>
    public sealed class TouchTool : HandTool
    {
        RuptureActivator touch;
        MeshRenderer ball;

        /// <inheritdoc />
        internal override string Title => "Touch";

        /// <inheritdoc />
        internal override string Hint => "Hold: whatever its ball reaches breaks";

        /// <inheritdoc />
        private protected override object Works => touch;

        /// <inheritdoc />
        private protected override string[] First => new[] { "radius", "energy", "push", "every" };

        void Awake()
        {
            touch = Made.Of<RuptureActivator>(transform, "Touch", default, one => (one.radius, one.enabled) = (0.8f, false));
            ball = new Shape().Turn(Stores.Look("Ghost"), Stock.Ball(1f, 24), 48).Under(touch.transform, "Ball", default, false);
            ball.enabled = false;
        }

        /// <inheritdoc />
        internal override void Point(in Aim aim)
        {
            ball.enabled = aim.Met;
            ball.transform.localScale = Vector3.one * touch.radius;
            touch.transform.position = aim.Point;
        }

        /// <inheritdoc />
        internal override void Hold(in Aim aim, float step) => touch.enabled = aim.Met;

        /// <inheritdoc />
        internal override void Let() => touch.enabled = false;

        /// <inheritdoc />
        internal override void Away() => ball.enabled = false;
    }
}
