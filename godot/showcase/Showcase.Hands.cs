using Godot;

namespace Rupture.Showcase;

/// <content>The mouse of whoever walks: it turns their head, and what they hold is used where they look.</content>
public partial class Showcase
{
    bool caught;

    /// <summary>Whether the mouse turns the head of whoever walks.</summary>
    internal bool Caught => caught;

    // A click takes hold of the mouse, and fires nothing. From then on it turns the head, until Escape, or until the window loses it.
    // Returns whether that was for whoever walks.
    bool Aim(InputEvent input, Walker who)
    {
        if (input is not InputEventMouse || take != null) return false;     // (a film has its own hands)
        if (eye.Flies) return true;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }: tools.Let(); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left }:
                if (caught) tools.Press();
                else Catch(true);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } sights: who.Aims = caught && sights.Pressed; break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } when caught: tools.Next(-1); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } when caught: tools.Next(1); break;
            case InputEventMouseMotion moved when caught: who.Look(moved.ScreenRelative); break;
            default: break;
        }

        return true;
    }

    /// <summary>Takes hold of the mouse for whoever walks, or lets it go.</summary>
    /// <param name="on">Which.</param>
    internal void Catch(bool on)
    {
        if (on == caught) return;
        caught = on;
        GetViewport().GuiReleaseFocus();
        screen.Aims = on;
        if (!on) tools.Let();
        if (!on && eye.Walker != null) eye.Walker.Aims = false;
        Tell();
        if (take == null) Input.MouseMode = on ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;      // (A film needs no mouse.)
    }

    // (The window is no longer in front. A film goes on.)
    void LetGo() { if (take == null) Catch(false); }

    // How the tool in hand is used.
    void Tell()
    {
        string hint = tools.Now?.Hint ?? "";
        if (eye.Walker != null) hint = caught ? $"{hint}  /  Right button: look closely  /  W A S D: walk, Shift: run  /  Esc: let go of the mouse" : "Click into the range to take aim";
        screen.Tools.Tell(hint);
    }
}
