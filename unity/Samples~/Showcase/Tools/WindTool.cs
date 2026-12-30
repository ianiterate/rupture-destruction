using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A gale, the way the camera looks: it takes what is loose along.</summary>
    public sealed class WindTool : HandTool
    {
        RuptureWind wind;
        Streaks streaks;
        Hum blows;

        /// <inheritdoc />
        internal override string Title => "Wind";

        /// <inheritdoc />
        internal override string Hint => "Hold: blow. It moves only what is loose";

        /// <inheritdoc />
        private protected override object Works => wind;

        /// <inheritdoc />
        private protected override string[] First => new[] { "strength", "gusts", "size", "heaviest", "gustSize", "gustSpeed", "movesDust" };

        void Awake()
        {
            wind = Made.Of<RuptureWind>(transform, "Wind", default, one => (one.strength, one.size, one.enabled) = (16f, new Vector3(12f, 7f, 16f), false));
            streaks = Streaks.Put(wind.transform, Vector3.back * 8f, new Vector2(6f, 3.5f));
            blows = Hum.Put(wind.transform, "wind", 0.7f, 0.5f);
        }

        /// <inheritdoc />
        internal override void Hold(in Aim aim, float step)
        {
            Blow(true);
            wind.transform.SetPositionAndRotation(new Vector3(aim.Point.x, 3.4f, aim.Point.z), Quaternion.LookRotation(aim.Flat));
        }

        /// <inheritdoc />
        internal override void Let() => Blow(false);

        void Blow(bool on) => (wind.enabled, streaks.Blows, blows.Strength) = (on, on, on ? 1f : 0f);
    }
}
