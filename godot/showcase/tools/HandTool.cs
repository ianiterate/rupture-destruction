using Godot;

namespace Rupture.Showcase;

/// <summary>A tool to break things with. The left mouse button uses it where the mouse points; its options are in the panel.</summary>
public abstract partial class HandTool : Node3D
{
    Subject subject;

    /// <summary>What it is called, on the bar and in the panel.</summary>
    internal abstract string Title { get; }

    /// <summary>How it is used, in a few words.</summary>
    internal abstract string Hint { get; }

    /// <summary>Its options.</summary>
    internal Subject Subject => subject ??= new Subject(Title, [Works], First);

    /// <summary>The node whose options they are: one of Rupture's where the tool is one, else its own.</summary>
    protected virtual GodotObject Works => this;

    /// <summary>The options that come first.</summary>
    protected virtual string[] First => [];

    /// <summary>What it throws and leaves about goes in here.</summary>
    internal Thrown Thrown { get; set; }

    /// <summary>The chapter it is used in.</summary>
    internal Chapter In { get; set; }

    /// <summary>How whoever walks holds it; null: it is not for them.</summary>
    internal virtual Grip Grip => null;

    /// <summary>The hands it is in; null: it is used from the camera.</summary>
    internal Held Held { get; set; }

    /// <summary>A round leaves: from the gun in hand, else from beside the camera.</summary>
    /// <param name="aim">Where it is to go.</param>
    /// <returns>Where it begins.</returns>
    private protected Vector3 Leaves(in Aim aim) => Held?.Fire(aim) ?? aim.From + aim.Way * 1.2f + aim.Right * 0.32f + Vector3.Down * 0.24f;

    /// <summary>Throws something so that it does not strike whoever throws it.</summary>
    /// <param name="what">It.</param>
    /// <param name="at">Where it is let go.</param>
    /// <param name="speed">How fast it goes, m/s.</param>
    /// <param name="life">How long it stays, s.</param>
    private protected void Throw(RigidBody3D what, Vector3 at, Vector3 speed, float life)
    {
        Held?.Spare(what);
        Thrown.Throw(what, at, speed, life);
    }

    /// <summary>The button went down.</summary>
    internal virtual void Press(in Aim aim) { }

    /// <summary>The button is held, a physics step.</summary>
    /// <param name="aim">Where the mouse points.</param>
    /// <param name="step">How long that step is, s.</param>
    internal virtual void Hold(in Aim aim, float step) { }

    /// <summary>The button was let go, or the tool was put away.</summary>
    internal virtual void Let() { }

    /// <summary>The wheel of the mouse while the button is held.</summary>
    /// <param name="by">1 away from the hand, -1 towards it.</param>
    /// <returns>Whether it is for the tool; else it moves the camera.</returns>
    internal virtual bool Wheel(int by) => false;

    /// <summary>It is at hand and points somewhere: a tool that has a shape shows it there.</summary>
    internal virtual void Point(in Aim aim) { }

    /// <summary>The other key of a tool: it is turned, or takes another shape. Its hint says so.</summary>
    internal virtual void Turn() { }

    /// <summary>It is put away.</summary>
    internal virtual void Away() { }

    /// <summary>What it left is taken away.</summary>
    internal virtual void Clear() { }
}
