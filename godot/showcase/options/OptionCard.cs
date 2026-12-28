using Godot;

namespace Rupture.Showcase;

/// <summary>What an option does, on a card beside the panel, level with the option.</summary>
public partial class OptionCard : PanelContainer
{
    const float Wide = 360f;

    readonly Label title = Look.Say("", 25, Look.Cream, true), says = Look.Say("", 20, Look.Faint(0.86f)), usual = Look.Say("", 18, Look.Faint(0.55f)), code = Look.Say("", 18, Look.Orange.Lightened(0.2f));
    Control beside;
    float shown;
    bool wanted;

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Look.Box(Look.Pane, 12, 20f, 16f));
        var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        lines.AddThemeConstantOverride("separation", 6);
        AddChild(lines);
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.CustomMinimumSize = new Vector2(Wide - 40f, 0f);
        foreach (var one in new[] { title, says, usual, code }) lines.AddChild(one);
        Modulate = Colors.Transparent;
    }

    /// <summary>Shows what an option does.</summary>
    /// <param name="row">Its row, which the card stands level with.</param>
    internal void Tell(OptionRow row)
    {
        var of = row.Of;
        beside = row;
        wanted = true;
        title.Text = of.Title;
        says.Text = of.Says;
        usual.Text = $"Default {of.Read(of.Usual)}" + (of.Start.ToString() == of.Usual.ToString() ? "" : $", here {of.Read(of.Start)}");
        code.Text = of.Name;
        Size = Vector2.Zero;
    }

    /// <summary>Goes away.</summary>
    internal void Leave() => wanted = false;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (beside == null || !IsInstanceValid(beside) || !beside.IsVisibleInTree()) wanted = false;
        shown = Mathf.MoveToward(shown, wanted ? 1f : 0f, (float)Clock.Real(delta) * 8f);
        Modulate = new Color(1f, 1f, 1f, shown);
        if (!wanted) return;
        var parent = GetParent<Control>();
        float most = parent.Size.Y - Size.Y - 24f, at = beside.GlobalPosition.Y - parent.GlobalPosition.Y - 14f;
        Position = new Vector2(-Wide - 14f, Mathf.Clamp(at, 0f, Mathf.Max(0f, most)));
    }
}
