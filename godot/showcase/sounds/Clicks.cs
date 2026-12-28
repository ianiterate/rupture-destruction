using Godot;

namespace Rupture.Showcase;

/// <summary>The sound of the buttons: put under a part of the screen, it plays for every one that is in there, or comes to be.</summary>
public partial class Clicks : Node
{
    readonly AudioStreamPlayer over = new() { Bus = Clips.Interface, VolumeDb = -20f }, press = new() { Bus = Clips.Interface, VolumeDb = -9f };

    /// <inheritdoc />
    public override void _EnterTree()
    {
        Clips.Buses();
        ProcessMode = ProcessModeEnum.Always;
        (over.Stream, press.Stream) = (Clips.One("over"), Clips.One("press"));
        AddChild(over);
        AddChild(press);
        GetTree().NodeAdded += Came;
    }

    /// <inheritdoc />
    public override void _ExitTree() => GetTree().NodeAdded -= Came;

    void Came(Node one)
    {
        if (one is not BaseButton button || !GetParent().IsAncestorOf(button)) return;
        button.MouseEntered += () => { if (!button.Disabled) over.Play(); };
        button.Pressed += () => press.Play();
    }
}
