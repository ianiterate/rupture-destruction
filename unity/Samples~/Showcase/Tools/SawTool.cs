using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A circular saw that goes into what the mouse points at while the button is held.</summary>
    public sealed class SawTool : HandTool
    {
        const float Radius = 1f, Feed = 2.6f, Back = 0.35f, Farthest = 14f;     // m, m/s, m, m

        static readonly float[] tilts = { 38f, 0f, 90f };      // (sloped, what is cut slides off)

        Saw saw;
        Hum spins, cuts;
        Vector3 way, home;
        float into, off;
        int tilt;

        /// <inheritdoc />
        internal override string Title => "Saw";

        /// <inheritdoc />
        internal override string Hint => "Hold: saw in, and move it sideways. E: turn the blade";

        /// <inheritdoc />
        private protected override object Works => saw.Blade;

        /// <inheritdoc />
        private protected override string[] First => new[] { "kerfWidth", "pushApart", "cutOnLeaving", "thinnestPart", "strikeEnergy" };

        void Awake()
        {
            saw = Saw.Put(transform, Radius);
            (spins, cuts) = (Hum.Put(saw.transform, "saw_spin", 0.45f), Hum.Put(saw.transform, "saw_cut", 0.6f));
        }

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            (way, into, home) = (aim.Flat, -Radius - Back, aim.Point);
            off = Vector3.Dot(aim.Point - aim.From, way);
            saw.Set(Place(aim));
            saw.Runs = true;
        }

        /// <inheritdoc />
        internal override void Hold(in Aim aim, float step)
        {
            into = Mathf.Min(into + Feed * step, Farthest);
            bool bites = into > -Radius && aim.Met;
            (spins.Strength, cuts.Strength) = (bites ? 0.3f : 1f, bites ? 1f : 0f);
            saw.Go(Place(aim));
        }

        // Where the mouse points, as far off as what it was pressed on; and from there on inward.
        Pose Place(in Aim aim)
        {
            float forward = Vector3.Dot(aim.Way, way);
            var at = forward > 0.05f ? aim.From + aim.Way * (off / forward) : home;
            at.y = Mathf.Max(at.y, 0.08f);
            return new Pose(at + way * into, Quaternion.AngleAxis(tilts[tilt], way));
        }

        /// <inheritdoc />
        internal override void Turn() => tilt = (tilt + 1) % tilts.Length;

        /// <inheritdoc />
        internal override void Let()
        {
            saw.Runs = false;
            spins.Strength = cuts.Strength = 0f;
        }
    }
}
