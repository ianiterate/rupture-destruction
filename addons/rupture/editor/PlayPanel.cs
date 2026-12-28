#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>On top of a node in the inspector: what it is for, and while the game runs what it is doing, with buttons to try it at once.</summary>
[Tool]
public partial class PlayPanel : VBoxContainer
{
    const double AsksEvery = 0.3;       // s

    readonly Label says = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    readonly HFlowContainer buttons = new();
    double since = AsksEvery;

    /// <summary>The node it is about: one that is <see cref="IPlayed"/>.</summary>
    public Node About { get; set; }

    /// <summary>The line to the game.</summary>
    public PlayLink Game { get; set; }

    /// <summary>What it says now.</summary>
    public string Says => says.Text;

    /// <inheritdoc />
    public override void _Ready()
    {
        foreach (var one in ((IPlayed)About).Buttons)
        {
            var button = new Button { Text = one.Name, TooltipText = one.Says };
            button.Pressed += () => Game.Have(About, one.Method);
            buttons.AddChild(button);
        }

        AddChild(says);
        AddChild(buttons);
        Say();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        since += delta;
        if (since < AsksEvery || !IsInstanceValid(About) || !About.IsInsideTree()) return;
        since = 0;
        Say();
    }

    void Say()
    {
        bool plays = Game.IsPlaying;
        says.Text = plays ? Game.Doing(About) ?? "" : ToolWords.Of(About);
        says.Visible = says.Text.Length > 0;
        buttons.Visible = plays && says.Visible && buttons.GetChildCount() > 0;
        Visible = says.Visible;
    }
}
#endif
