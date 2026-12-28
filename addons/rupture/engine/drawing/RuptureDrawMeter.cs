using Godot;
using RS = Godot.RenderingServer;

namespace Rupture;

/// <summary>Asks Godot what the processor took to draw the last frame. (In Unity the time is taken with a clock; see its class of this name.)</summary>
sealed class RuptureDrawMeter
{
    Rid view;

    /// <summary>Starts timing.</summary>
    internal void Begin()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        view = tree.Root.GetViewportRid();
        RS.ViewportSetMeasureRenderTime(view, true);
    }

    /// <summary>Stops timing.</summary>
    internal void End()
    {
        if (view.IsValid) RS.ViewportSetMeasureRenderTime(view, false);
        view = default;
    }

    /// <summary>What drawing took in the last frame, ms.</summary>
    internal float Take() => view.IsValid ? (float)(RS.ViewportGetMeasuredRenderTimeCpu(view) + RS.GetFrameSetupTimeCpu()) : 0f;
}
