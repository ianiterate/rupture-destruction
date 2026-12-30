using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// A circular saw. It is shown before what the mouse points at; held, it goes in there and follows the mouse, turned the way it is drawn,
    /// and always as deep. The wheel sets how deep.
    /// </summary>
    public sealed class SawTool : HandTool
    {
        const float Radius = 1f, Before = -Radius - 0.12f;                              // m; the middle of the blade, from the surface inward
        const float Bite = 0.25f, Notch = 0.35f, Out = -0.7f, Deepest = 8f;           // m
        const float Feed = 3.2f, Follows = 9f, Fastest = 5f, Turns = 260f;              // m/s, a second, m/s, degrees a second
        const float Corner = 0.15f, Waits = 0.5f;                                       // s
        const float Trail = 0.35f, Straight = 7f;                                       // m, degrees

        static readonly float[] tilts = { 38f, 0f, 90f };      // (sloped, what is cut slides off)

        readonly Collider[] near = new Collider[64];
        Saw saw;
        Hum spins, cuts;
        Vector3 way, spot, at;      // the way in; the surface where it was pressed; where the blade is on that surface
        float into, deep, angle, other;     // (other: for how long the mouse has been on a wall that faces another way, s)
        int tilt;
        Vector3 behind;             // a little way back along the line that is drawn
        float held;                 // how long it has been in there without being drawn along, s
        bool runs, found;           // (found: it was pressed on, or drawn over, something it can cut)

        /// <inheritdoc />
        internal override string Title => "Saw";

        /// <inheritdoc />
        internal override string Hint => "Hold and draw the cut. Wheel while you hold: deeper or less deep. E: turn the blade";

        /// <inheritdoc />
        private protected override object Works => saw.Blade;

        /// <inheritdoc />
        private protected override string[] First => new[] { "kerfWidth", "pushApart", "cutOnLeaving", "thinnestPart", "strikeEnergy", "wholePieces" };

        void Awake()
        {
            saw = Saw.Put(transform, Radius);
            (spins, cuts) = (Hum.Put(saw.transform, "saw_spin", 0.45f), Hum.Put(saw.transform, "saw_cut", 0.6f));
        }

        /// <inheritdoc />
        internal override void Point(in Aim aim)
        {
            if (runs) return;
            saw.Seen = aim.Met;
            Lay(aim);
            saw.Set(Place());
        }

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            Lay(aim);
            deep = Bite;
            found = Cuts(aim);
            saw.Set(Place());
            runs = saw.Runs = true;
            (behind, held) = (at, 0f);
            saw.Cuts = false;
        }

        // Before what the mouse points at, square to a wall, else to the view.
        void Lay(in Aim aim)
        {
            (way, spot, other) = (Wall(aim) ?? aim.Flat, aim.Point, 0f);
            // Beside what stands here it is no farther off than that, and not at the back of the hall.
            float forward = Vector3.Dot(aim.Way, way), far = Vector3.Dot(In.transform.position - aim.From, way) / forward;
            if (!Cuts(aim) && far > 0f && far < Vector3.Distance(aim.Point, aim.From)) spot = aim.From + aim.Way * far;
            at = spot;
            (into, angle) = (Before, tilts[tilt]);
        }

        // The way into the wall the mouse points at. Null: it is on no wall, or sees it too much from the side.
        static Vector3? Wall(in Aim aim)
        {
            var inward = new Vector3(-aim.Side.x, 0f, -aim.Side.z);
            return Cuts(aim) && inward.magnitude > 0.8f && Vector3.Dot(inward.normalized, aim.Way) > 0.4f ? inward.normalized : null;
        }

        static bool Cuts(in Aim aim) => aim.Met && Cuts(aim.On);

        static bool Cuts(Collider one) => one.GetComponentInParent<IRuptureBladeTarget>() != null;

        // Whether it has left the wall it was in. (In a hole it made there is still wall round it.)
        bool Hangs()
        {
            int many = Physics.OverlapSphereNonAlloc(at, Radius * 0.9f, near, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < many; i++) if (Cuts(near[i])) return false;
            return true;
        }

        /// <inheritdoc />
        internal override void Hold(in Aim aim, float step)
        {
            // Pressed beside something, it goes in there once it is drawn over it. Drawn round a corner, it goes into the next wall.
            other = Wall(aim) is { } next && Vector3.Dot(next, way) < 0.5f ? other + step : 0f;
            if ((!found && Cuts(aim)) || (other > Corner && Hangs()))
            {
                float was = angle;
                var from = at;
                bool corner = found;
                Lay(aim);
                (found, angle) = (true, was);
                if (corner) at = from + way * Vector3.Dot(spot - from, way);        // (it begins at the corner, and leaves nothing out)
                saw.Set(Place());
                behind = at;
            }

            // It comes after the mouse, no faster than it can cut.
            float forward = Vector3.Dot(aim.Way, way);
            var to = forward > 0.1f ? aim.From + aim.Way * (Vector3.Dot(spot - aim.From, way) / forward) : at;
            var moved = Vector3.ClampMagnitude((to - at) * (1f - Mathf.Exp(-Follows * step)), Fastest * step);
            at += moved;
            into = Mathf.MoveTowards(into, deep, Feed * step);
            Lean(moved, step);
            bool bites = into > -Radius && aim.Met;
            (spins.Strength, cuts.Strength) = (bites ? 0.3f : 1f, bites ? 1f : 0f);
            saw.Go(Place());
        }

        // The blade turns the way it is drawn: a saw cuts along itself. (Either way round is the same.) It cuts once it is turned so, or
        // when it is only held there, so that the first cut is on the line as well.
        void Lean(Vector3 moved, float step)
        {
            var drawn = at - behind;
            if (drawn.magnitude > Trail) behind = at - drawn.normalized * Trail;
            float left = 0f;
            if (drawn.magnitude > 0.05f)
            {
                float along = Vector3.SignedAngle(Vector3.Cross(Vector3.up, way), drawn, way);
                left = Mathf.Repeat(along - angle + 90f, 180f) - 90f;
                angle += Mathf.Clamp(left, -Turns * step, Turns * step);
            }

            held = moved.magnitude < 0.1f * step ? held + step : 0f;
            saw.Cuts |= held > Waits || (drawn.magnitude > 0.1f && Mathf.Abs(left) < Straight);
        }

        Pose Place()
        {
            var middle = at + way * into;
            middle.y = Mathf.Max(middle.y, 0.08f);
            return new Pose(middle, Quaternion.AngleAxis(angle, way));
        }

        /// <inheritdoc />
        internal override bool Wheel(int by)
        {
            deep = Mathf.Clamp(deep + by * Notch, Out, Deepest);
            return true;
        }

        /// <inheritdoc />
        internal override void Turn() => tilt = (tilt + 1) % tilts.Length;

        /// <inheritdoc />
        internal override void Let()
        {
            runs = saw.Runs = false;
            spins.Strength = cuts.Strength = 0f;
        }

        /// <inheritdoc />
        internal override void Away() => saw.Seen = false;
    }
}
