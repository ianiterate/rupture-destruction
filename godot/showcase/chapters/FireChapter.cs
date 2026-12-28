using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>Heat: a fire under a frame of steel that carries less the hotter it gets, and steel that sags and melts.</summary>
public partial class FireChapter : Chapter
{
    const float Front = 5f;     // m: how far before the frame the single things stand

    readonly List<Torch> torches = new();
    RuptureBuilding frame;
    RuptureMeltable[] steel;
    Torch fire;

    /// <inheritdoc />
    internal override View View => new(new Vector3(1.6f, 5.4f, 1f), -24f, 1f, 31f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Flame", "Laser", "Ball", "Rifle"];

    /// <inheritdoc />
    internal override string Status => $"The frame is {frame.Hottest:0} °C at its hottest, {frame.StandingShare:P0} of it stands";

    /// <inheritdoc />
    protected override void Build()
    {
        frame = (RuptureBuilding)Lend("heat", new Vector3(9f, 0f, -0.6f), "SteelFrame")[0];
        fire = Put(new Torch(3.4f), new Vector3(-1f, 1f, -1.6f), 1150f, 7.5f, 0.8f);
        Offer("Steel frame", frame, "safety", "bending", "bending_safety", "strain", "give_way_time", "show_dents");
        Offer("Fire", fire.Flame, "temperature", "radius", "speed");
        Singles();
        Offer("Light the fire", () => fire.Burns = true);
        Offer("Heat the steel in front", () => { foreach (var one in torches) one.Burns = true; });
        Offer("Put the fires out", PutOut);
    }

    // A beam with a weight on it, a bracket on a wall, a column and a ball, each with a torch.
    void Singles()
    {
        var lent = Lend("heat", new Vector3(-12.4f, 0f, Front), "PostLeft", "PostRight", "Beam", "Weight", "Wall", "Bracket", "Column", "Ball");
        steel = lent.OfType<RuptureMeltable>().ToArray();
        // (The weight is a body of the scene's own: it is changed for one that goes back to where it was.)
        var weight = (RigidBody3D)lent[3];
        var loose = new Loose { Name = "Load", Mass = weight.Mass, Position = weight.Position };
        foreach (var part in weight.GetChildren()) part.Reparent(loose, false);
        weight.QueueFree();
        AddChild(loose);
        foreach (var (at, heat, radius, speed) in new[] { (new Vector3(6f, 2.1f, 0f), 1300f, 2f, 1f), (new Vector3(12.2f, 2.8f, 0f), 1250f, 1.6f, 1f), (new Vector3(16.15f, 0.9f, 0.4f), 2300f, 2.4f, 1.4f), (new Vector3(21.2f, 1.5f, 0.6f), 2300f, 1.9f, 1.4f) })
            torches.Add(Put(new Torch(0.7f), at + new Vector3(-12.4f, 0f, Front), heat, radius, speed));
        Offer("Single steel", steel, "load", "flow", "held_by", "cool_time", "detail", "drops", "glow", "glow_light", "Matter");
        Offer("Torches", torches.Select(one => one.Flame).ToArray(), "temperature", "radius", "speed");
    }

    Torch Put(Torch made, Vector3 at, float temperature, float radius, float speed)
    {
        made.Position = at;
        made.Flame.Set("temperature", temperature);
        made.Flame.Set("radius", radius);
        made.Flame.Set("speed", speed);
        AddChild(made);
        return made;
    }

    void PutOut()
    {
        fire.Burns = false;
        foreach (var one in torches) one.Burns = false;
    }

    /// <inheritdoc />
    internal override void Leave() => PutOut();

    /// <inheritdoc />
    internal override void Restore()
    {
        base.Restore();
        PutOut();
    }
}
