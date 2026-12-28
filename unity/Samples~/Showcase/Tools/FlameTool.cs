using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A burner: a fire where the mouse points, for as long as the button is held.</summary>
    public sealed class FlameTool : HandTool
    {
        Torch torch;

        /// <inheritdoc />
        internal override string Title => "Flame";

        /// <inheritdoc />
        internal override string Hint => "Hold: heat it";

        /// <inheritdoc />
        private protected override object Works => torch.Heat;

        /// <inheritdoc />
        private protected override string[] First => new[] { "temperature", "radius", "speed" };

        void Awake()
        {
            torch = Torch.Put(transform, default, 1.1f, 0.12f);
            (torch.Heat.temperature, torch.Heat.radius, torch.Heat.speed) = (1500f, 2f, 2f);
        }

        /// <inheritdoc />
        internal override void Hold(in Aim aim, float step)
        {
            torch.transform.position = aim.Point + aim.Side * 0.1f;
            torch.Burns = aim.Met;
        }

        /// <inheritdoc />
        internal override void Let() => torch.Burns = false;
    }
}
