using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Charges that stick where they are put, and go off when their fuses have burnt.</summary>
    public sealed class ChargeTool : HandTool
    {
        const float Smokes = 5f;    // s

        RuptureBomb pattern;

        /// <inheritdoc />
        internal override string Title => "Charge";

        /// <inheritdoc />
        internal override string Hint => "Click: put one there, it goes off after its delay";

        /// <inheritdoc />
        private protected override object Works => pattern;

        /// <inheritdoc />
        private protected override string[] First => new[] { "energy", "delay", "options.radius", "options.chaos", "options.falloff" };

        void Awake() => pattern = Made.Of<RuptureBomb>(transform, "Charge", default, one => (one.energy, one.delay, one.options.radius) = (8e6f, 1.6f, 4.5f));

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            if (!aim.Met) return;
            var charge = Made.Of<RuptureBomb>(Thrown.transform, "Charge", default, Subject.CopyTo);
            charge.transform.SetPositionAndRotation(aim.Point, aim.Upright);
            var look = Made.Of<ChargeLook>(charge.transform, "Look");
            charge.Exploded += (_, _) => GoesOff(charge, look);
            charge.Explode();
        }

        void GoesOff(RuptureBomb charge, ChargeLook of)
        {
            of.gameObject.SetActive(false);
            var look = Made.Of<Explosion>(Thrown.transform, "Explosion");
            look.At(charge.transform.position, charge.Radius);
            In.Common.Eye.Shake(0.9f);
            Destroy(look.gameObject, Smokes);
            Destroy(charge.gameObject, Smokes);
        }
    }
}
