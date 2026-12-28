using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A laser: it cuts what it is drawn across, and heats what it rests on.</summary>
    public sealed class LaserTool : HandTool
    {
        const float Least = 0.23f;      // degrees: less is no cut

        /// <summary>How wide its cut is, m.</summary>
        [Range(0.01f, 1f)]
        [Tooltip("How wide the cut through a building is, m. Its pieces were cut beforehand, so at least one layer of them goes.")]
        public float width = 0.06f;
        /// <summary>How hot it is, °C.</summary>
        [Range(0f, 4000f)]
        [Tooltip("How hot it makes what it rests on, °C. Steel softens from 400 and melts from 1400. 0: it only cuts.")]
        public float temperature = 2200f;
        /// <summary>How far round it heats, m.</summary>
        [Range(0.1f, 2f)]
        [Tooltip("How far round the point it meets the heat reaches, m.")]
        public float heatRadius = 0.5f;
        /// <summary>How fast parts come apart, m/s.</summary>
        [Range(0f, 4f)]
        [Tooltip("The speed the two parts of a sliced object are pushed apart with, m/s.")]
        public float apart = 0.5f;

        Beam beam;
        Hum hum;
        BreakableObject on;
        Vector3 first, last;    // the ways it pointed as it came onto the thing it is on, and now
        Vector3 from;
        bool shines;

        /// <inheritdoc />
        internal override string Title => "Laser";

        /// <inheritdoc />
        internal override string Hint => "Hold and draw it across: cut";

        /// <inheritdoc />
        private protected override string[] First => new[] { nameof(width), nameof(temperature), nameof(heatRadius), nameof(apart) };

        void Awake()
        {
            beam = Made.Of<Beam>(transform, "Beam");
            hum = Hum.Put(transform, "laser", 0.5f);
        }

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            (shines, on) = (false, null);
            In.Common.Sounds.Play("laser_start", aim.Point, 0.4f);
        }

        /// <inheritdoc />
        internal override void Hold(in Aim aim, float step)
        {
            // (It comes from beside the camera, and cuts as seen from there.)
            from = aim.From + aim.Right * 0.5f + Vector3.down * 0.4f;
            var way = (aim.Point - from).normalized;
            beam.On(from + way * 1.6f, aim.Point, aim.Side, 0.05f, aim.Met);
            (hum.transform.position, hum.Strength) = (aim.Point, aim.Met ? 1f : 0.55f);
            if (!shines) last = way;
            shines = true;
            float reach = Vector3.Distance(aim.From, aim.Point) + 30f;
            foreach (var one in In.Buildings) one.Slice(from, last, way, reach, width);
            var now = aim.Met ? aim.On.GetComponentInParent<BreakableObject>() : null;
            if (now != on)
            {
                Part(way);
                (on, first) = (now, way);
            }

            last = way;
            if (aim.Met && temperature > 0f) RuptureHeat.At(aim.Point, heatRadius, temperature, step);
        }

        // It has gone across the thing it was on: that is in two now.
        void Part(Vector3 way)
        {
            if (!on || Vector3.Angle(first, way) < Least) return;
            on.SliceSoon(new Plane(Vector3.Cross(first, way).normalized, from), apart);
        }

        /// <inheritdoc />
        internal override void Let()
        {
            if (shines)
            {
                Part(last);
                In.Common.Sounds.Play("laser_stop", hum.transform.position, 0.35f);
            }

            hum.Strength = 0f;
            (shines, on) = (false, null);
            beam.Off();
        }
    }
}
