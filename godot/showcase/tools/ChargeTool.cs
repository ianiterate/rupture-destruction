using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>Charges that stick where they are put, and go off together when their fuses are lit.</summary>
public partial class ChargeTool : HandTool
{
    readonly RuptureCharge pattern = new() { Name = "Charge" };
    readonly List<RuptureCharge> placed = new();

    /// <inheritdoc />
    internal override string Title => "Charge";

    /// <inheritdoc />
    internal override string Hint => "Click: put one there, it goes off after its delay";

    /// <inheritdoc />
    protected override GodotObject Works => pattern;

    /// <inheritdoc />
    protected override string[] First => ["energy", "delay", "radius", "chaos", "falloff"];

    /// <inheritdoc />
    public override void _Ready()
    {
        pattern.Set("energy", 8e6f);
        pattern.Set("delay", 1.6f);
        pattern.Set("radius", 4.5f);
        AddChild(pattern);
    }

    /// <inheritdoc />
    internal override void Press(in Aim aim)
    {
        if (!aim.Met) return;
        var charge = new RuptureCharge();
        foreach (var one in Subject.Options.Where(one => one.IsOwn)) charge.Set(one.Name, one.Value);
        charge.AddChild(new ChargeLook());
        Thrown.AddChild(charge);
        charge.GlobalTransform = new Transform3D(Mathf.Abs(aim.Side.Y) > 0.99f ? Basis.Identity : new Basis(new Quaternion(Vector3.Up, aim.Side)), aim.Point);
        placed.Add(charge);
        charge.Exploded += _ => GoesOff(charge);
        charge.Explode();
    }

    void GoesOff(RuptureCharge charge)
    {
        placed.Remove(charge);
        var look = new Explosion();
        Thrown.AddChild(look);
        look.At(charge.GlobalPosition, charge.Radius);
        In.Common.Eye.Shake(0.9f);
        charge.GetChild<Node3D>(0).Visible = false;
        GetTree().CreateTimer(5.0).Timeout += () => { foreach (var one in new Node[] { look, charge }) if (IsInstanceValid(one)) one.QueueFree(); };
    }

    /// <inheritdoc />
    internal override void Clear() => placed.Clear();
}
