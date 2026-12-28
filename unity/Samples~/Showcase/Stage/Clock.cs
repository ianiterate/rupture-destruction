using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The time on the wall, which goes on as fast when the scene runs in slow motion or stands still: what is on screen moves by it.</summary>
    static class Clock
    {
        const float Longest = 0.1f;

        /// <summary>How long the last frame took on the wall, s. In a film: how long it is shown.</summary>
        internal static float Real => Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, Longest);
    }
}
