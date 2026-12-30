using Godot;

namespace Rupture.Showcase;

/// <summary>How fine the picture is.</summary>
enum Picture
{
    /// <summary>For a laptop without a graphics card of its own.</summary>
    Low,

    /// <summary>Between the two.</summary>
    Medium,

    /// <summary>All of it.</summary>
    High,
}

/// <summary>What the player chose in the menu. It is kept for the next time.</summary>
sealed class Choices : System.IDisposable
{
    const string Remembered = "user://showcase.cfg", Part = "showcase", Fine = "sharpness", Loud = "volume", Filled = "full";     // the file, and the names in it
    const float UsualVolume = 0.8f, Coarsest = 0.4f;       // with a smaller share of the pixels, each way, bricks run together
    static readonly bool Metal = RenderingServer.GetCurrentRenderingDriverName() == "metal";

    readonly ConfigFile kept = new();
    readonly Viewport view;
    readonly Rig rig;
    readonly Environment air;
    readonly bool keeps;

    /// <summary>Initializes a new instance of the <see cref="Choices"/> class, as they were left.</summary>
    /// <param name="view">What is drawn in.</param>
    /// <param name="rig">The light of the hall.</param>
    /// <param name="asked">How fine a film wants the picture; null for as it was left.</param>
    /// <param name="keeps">Reads and writes the file. A film begins the same every time.</param>
    internal Choices(Viewport view, Rig rig, Picture? asked, bool keeps)
    {
        (this.view, this.rig, this.keeps) = (view, rig, keeps);
        air = rig.Air;
        if (keeps) kept.Load(Remembered);
        Picture = asked ?? (!keeps ? Picture.High : (Picture)Mathf.Clamp(Kept(Fine, (int)Picture.Medium).AsInt32(), 0, 2));
        view.SizeChanged += Fit;
        Volume = Kept(Loud, UsualVolume).AsSingle();
        if (keeps && Kept(Filled, false).AsBool()) Full = true;
    }

    Variant Kept(string name, Variant usual) => kept.GetValue(Part, name, usual);

    void Keep(string name, Variant value)
    {
        kept.SetValue(Part, name, value);
        if (keeps) kept.Save(Remembered);
    }

    /// <summary>How fine the picture is.</summary>
    internal Picture Picture
    {
        get => (Picture)Kept(Fine, (int)Picture.Medium).AsInt32();
        set => Draw(value);
    }

    // (What costs most and is missed least goes first: the haze and the bounced light.)
    void Draw(Picture how)
    {
        Keep(Fine, (int)how);
        air.SsaoEnabled = how != Picture.Low;
        air.VolumetricFogEnabled = how != Picture.Low;
        // (At the first start its shaders keep a Mac busy for half a minute, in which nothing moves.)
        rig.Bounces = how == Picture.High;
        RenderingServer.DirectionalSoftShadowFilterSetQuality(how switch { Picture.High => RenderingServer.ShadowQuality.SoftHigh, Picture.Medium => RenderingServer.ShadowQuality.SoftMedium, _ => RenderingServer.ShadowQuality.SoftLow });
        RenderingServer.DirectionalShadowAtlasSetSize(how == Picture.Low ? 2048 : 4096, true);
        view.PositionalShadowAtlasSize = how == Picture.Low ? 2048 : 4096;
        Fit();
    }

    // The light is worked out for every pixel that is drawn, and a 5K screen has five times as many as a 1080p one. So no more are drawn than a graphics
    // card keeps up with, and the rest is made from them. Up to that number High is drawn in full.
    void Fit()
    {
        var how = Picture;
        var size = view.GetVisibleRect().Size * view.GetStretchTransform().Scale;
        var (most, finest) = how switch { Picture.High => (2.8e6f, 1f), Picture.Medium => (1.8e6f, 0.77f), _ => (1.2e6f, 0.59f) };
        float share = Mathf.Clamp(Mathf.Sqrt(most / Mathf.Max(size.X * size.Y, 1f)), Coarsest, finest);
        bool whole = share >= 1f;
        // (Making the rest from the frames before as well takes as long as a quarter of all the light, on a sharp screen: only High does.)
        view.Scaling3DMode = (whole, how == Picture.High, Metal) switch
        {
            (true, _, _) => Viewport.Scaling3DModeEnum.Bilinear,
            (_, true, true) => Viewport.Scaling3DModeEnum.MetalfxTemporal,
            (_, true, false) => Viewport.Scaling3DModeEnum.Fsr2,
            (_, false, true) => Viewport.Scaling3DModeEnum.MetalfxSpatial,
            _ => Viewport.Scaling3DModeEnum.Fsr,
        };
        view.Scaling3DScale = share;
        view.Msaa3D = whole ? Viewport.Msaa.Msaa4X : how == Picture.High ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X;
        view.UseTaa = whole;
        RenderingServer.GISetUseHalfResolution(!whole);
        RenderingServer.PositionalSoftShadowFilterSetQuality(how == Picture.Low ? RenderingServer.ShadowQuality.Hard : whole ? RenderingServer.ShadowQuality.SoftHigh : RenderingServer.ShadowQuality.SoftMedium);
    }

    /// <summary>How loud it is, 0 to 1.</summary>
    internal float Volume
    {
        get => Kept(Loud, UsualVolume).AsSingle();
        set => Sound(value);
    }

    void Sound(float loud)
    {
        Keep(Loud, loud);
        AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Mathf.Max(1e-4f, loud * loud)));
    }

    /// <summary>Whether it fills the screen.</summary>
    internal bool Full
    {
        get => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        set => Fill(value);
    }

    void Fill(bool all)
    {
        Keep(Filled, all);
        if (all != Full) DisplayServer.WindowSetMode(all ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        view.SizeChanged -= Fit;
        kept.Dispose();
    }
}
