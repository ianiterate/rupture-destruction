using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>The tools, the one that is in hand, and the mouse that uses it.</summary>
public partial class Toolbox : Node3D
{
    readonly HandTool[] all = [new BallTool(), new RifleTool(), new CannonTool(), new GrenadeTool(), new RocketTool(), new LaserTool(), new SawTool(), new FlameTool(), new WindTool(), new TwisterTool(), new ShockTool(), new ChargeTool(), new CarveTool(), new TouchTool(), new TakeTool(), new TruckTool()];
    readonly Thrown thrown = new();
    readonly Held hands = new() { Name = "Held" };
    HandTool[] hand = [];
    bool held;
    Vector3? led;

    /// <summary>Another tool was taken up.</summary>
    internal event Action Changed;

    /// <summary>One is about to be used.</summary>
    internal event Action Used;

    /// <summary>The camera it is used from.</summary>
    internal Eye Eye { get; init; }

    /// <summary>The tools of this chapter.</summary>
    internal IReadOnlyList<HandTool> Hand => hand;

    /// <summary>The one in hand.</summary>
    internal HandTool Now { get; private set; }

    /// <summary>Whether it can be used now.</summary>
    internal bool Usable { get; set; } = true;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(thrown);
        Eye.AddChild(hands);
        foreach (var one in all)
        {
            one.Name = one.Title;
            one.Thrown = thrown;
            AddChild(one);
        }
    }

    /// <summary>Lays out the tools of a chapter.</summary>
    /// <param name="chapter">It.</param>
    internal void Serve(Chapter chapter)
    {
        Let();
        Now?.Away();
        Clear();
        foreach (var one in all) one.In = chapter;
        hand = chapter is null ? [] : chapter.Tools.Select(name => all.First(one => one.Title == name)).ToArray();
        Now = hand.FirstOrDefault();
        Arm();
    }

    /// <summary>Takes one up.</summary>
    /// <param name="which">Its place among those of the chapter.</param>
    internal void Take(int which)
    {
        if (which < 0 || which >= hand.Length || hand[which] == Now) return;
        Let();
        Now?.Away();
        Now = hand[which];
        Arm();
        Changed?.Invoke();
    }

    /// <summary>Takes one up by its name, for a film.</summary>
    internal void Take(string name) => Take(Array.FindIndex(hand, one => one.Title == name));

    /// <summary>Takes up the next one, or the one before.</summary>
    /// <param name="by">1 or -1.</param>
    internal void Next(int by) { if (hand.Length > 0) Take(Mathf.PosMod(Array.IndexOf(hand, Now) + by, hand.Length)); }

    // Whoever walks has it in their hands.
    void Arm()
    {
        var grip = Eye.Walker != null ? Now?.Grip : null;
        foreach (var one in all) one.Held = null;
        if (grip != null) Now.Held = hands;
        hands.Take(grip);
    }

    /// <summary>The left mouse button, and the wheel while it is held.</summary>
    /// <param name="input">What the mouse did.</param>
    /// <returns>Whether that was for the tool.</returns>
    internal bool Use(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel) return Wheel(wheel.ButtonIndex == MouseButton.WheelUp ? 1 : -1);
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button) return false;
        if (button.Pressed) Press();
        else Let();
        return true;
    }

    /// <summary>Presses the button.</summary>
    /// <param name="at">For a film: on this point of the world, not at the mouse.</param>
    internal void Press(Vector3? at = null)
    {
        if (!Usable || Now == null) return;
        Used?.Invoke();
        led = at;
        held = true;
        Now.Press(Aimed());
    }

    /// <summary>For a film: draws the mouse to a point.</summary>
    internal void Lead(Vector3 to) => led = to;

    /// <summary>Turns the one in hand.</summary>
    internal void Turn() => Now?.Turn();

    /// <summary>The wheel turns while the button is held.</summary>
    /// <param name="by">1 away from the hand, -1 towards it.</param>
    /// <returns>Whether the tool had a use for it.</returns>
    internal bool Wheel(int by) => held && Now?.Wheel(by) == true;

    /// <summary>Lets the button go.</summary>
    internal void Let()
    {
        if (held) Now?.Let();
        (held, led) = (false, null);
    }

    /// <summary>Takes away what was thrown and placed.</summary>
    internal void Clear()
    {
        thrown.Clear();
        foreach (var one in all) one.Clear();
    }

    Aim Aimed()
    {
        if (led is { } point) return Aim.At(Eye, point);
        return Eye.Walker != null ? Aim.Ahead(Eye) : Aim.Of(Eye, GetViewport().GetMousePosition());
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (Now == null) return;
        if (!Usable) { Let(); Now.Away(); return; }
        var aim = Aimed();
        Now.Point(aim);
        if (held) Now.Hold(aim, (float)delta);
    }
}
