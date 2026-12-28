using UnityEngine;

namespace Rupture
{
    /// <summary>How short a frame can get here at all: a game held to 30 frames a second, by itself or by the screen, is not slow because of that.</summary>
    static class FramePace
    {
        /// <summary>The shortest a frame can be, ms. 0: nothing is known that holds it back.</summary>
        internal static float ShortestMs
        {
            get
            {
                int waits = QualitySettings.vSyncCount;
                double rate = waits > 0 ? Screen.currentResolution.refreshRateRatio.value / waits : Application.targetFrameRate;
                return rate > 0.0 ? (float)(1000.0 / rate) : 0f;
            }
        }
    }
}
