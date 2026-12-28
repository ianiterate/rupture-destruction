namespace Rupture.Demo;

/// <summary>
/// Forces on what is loose: columns are broken, then a <see cref="RuptureWindBox"/> blows the rubble along or a <see cref="RuptureTwister"/>
/// draws it in and lifts it. Both only move bodies that are loose.
/// </summary>
public partial class ForcesDemo : DemoStage
{
    RuptureWindBox wind;
    RuptureTwister vortex;

    /// <inheritdoc />
    protected override string Keys => "1  Break the columns\n2  Wind on and off\n3  Vortex on and off\n4  Put everything back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => $"Wind: {(wind.Enabled ? $"on, pushing {wind.Pushing} bodies" : "off")}\nVortex: {(vortex.Enabled ? $"on, holding {vortex.Holding} bodies" : "off")}";

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        wind = Thing<RuptureWindBox>();
        vortex = Thing<RuptureTwister>();
    }

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) foreach (var one in Things<RuptureObject>()) one.Break(MiddleOf(one));
        if (key == 2) wind.Enabled = !wind.Enabled;
        if (key == 3) vortex.Enabled = !vortex.Enabled;
        if (key == 4) RuptureObject.RestoreAll();
    }
}
