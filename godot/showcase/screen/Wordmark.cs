using Godot;

namespace Rupture.Showcase;

/// <summary>The name, with an orange bar under it.</summary>
public partial class Wordmark : Control
{
    /// <summary>How large its letters are.</summary>
    internal int High { get; init; } = 60;

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(Look.Heavy.GetStringSize("RUPTURE", HorizontalAlignment.Left, -1f, High).X, High * 1.36f);
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        DrawString(Look.Heavy, new Vector2(0f, High), "RUPTURE", HorizontalAlignment.Left, -1f, High, Look.Cream);
        DrawRect(new Rect2(High * 0.03f, High * 1.23f, High * 1.03f, High * 0.1f), Look.Orange);
    }
}
