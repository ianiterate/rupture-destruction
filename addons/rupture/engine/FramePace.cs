using System;
using Godot;

namespace Rupture;

/// <summary>How short a frame can get here at all: a game held to 30 frames a second, by itself or by the screen, is not slow because of that.</summary>
static class FramePace
{
    static float screens = -1f;     // ms, once asked

    /// <summary>The shortest a frame can be, ms. 0: nothing is known that holds it back.</summary>
    internal static float ShortestMs
    {
        get
        {
            float own = Engine.MaxFps > 0 ? 1000f / Engine.MaxFps : 0f;
            if (DisplayServer.WindowGetVsyncMode() == DisplayServer.VSyncMode.Disabled) return own;
            if (screens < 0f)
            {
                float rate = DisplayServer.ScreenGetRefreshRate();
                screens = rate > 0f ? 1000f / rate : 0f;
            }

            return Math.Max(own, screens);
        }
    }
}
