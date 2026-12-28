using System.Collections.Generic;
using System.Linq;
using Godot;
using Rupture.Demo;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>Single things that break: a column that takes three blows, a vase, crates, a sign that hangs, and a mast that sways on its bones.</summary>
public partial class BreakChapter : Chapter
{
    const float Floor = 0.35f, Push = 5f;       // m, m/s

    /// <inheritdoc />
    internal override View View => new(new Vector3(-0.8f, 2.3f, 0f), -8f, 4.5f, 20.5f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Ball", "Rifle", "Rocket", "Laser", "Saw", "Charge", "Touch"];

    // (Of its own, so that nothing else in the hall changes with it.)
    readonly RuptureMatter stone = Stone();

    IEnumerable<RuptureObject> Things => GetChildren().OfType<Recut>().SelectMany(one => one.All);

    /// <inheritdoc />
    internal override string Status
    {
        get
        {
            int whole = Things.Count(one => !one.IsBroken), all = Things.Count();
            var column = (RuptureObject)Subjects[0].Of;
            return $"{whole} of {all} whole" + (column is { IsBroken: false, DamageShare: > 0f } ? $", the column {column.DamageShare:P0} damaged" : "");
        }
    }

    /// <inheritdoc />
    protected override void Build()
    {
        Stock.Plinth(this, Vector3.Zero, new Vector3(15.6f, Floor, 5f));
        var column = Breaks("Column", Column, new Vector3(-6.2f, Floor, 0f), "pieces", "damage_adds_up", "toughness", "break_again", "piece_life", "piece_end", "seed");
        Offer("Its material", column, _ => stone, "density", "tensile", "shatter_energy", "pattern", "cell_size");
        Stock.Plinth(this, new Vector3(-3.9f, Floor, 0.3f), new Vector3(0.9f, 1f, 0.9f), "Vase");
        Breaks("Vase", Vase, new Vector3(-3.9f, Floor + 1f, 0.3f), "pieces", "hold_together", "pattern", "open_speed", "unevenness", "seed");
        Breaks("Crates", i => Stock.Crate(1.1f, i + 1), [new(-2f, Floor, 0f), new(-0.8f, Floor, 0.12f), new(-1.45f, Floor + 1.1f, 0.05f)], "pieces", "pattern", "axis", "strength", "hold_together", "toughness");
        Hang(new Vector3(2.4f, Floor, 0f));
        Breaks("Swaying mast", Mast, new Vector3(6.1f, Floor, 0f), "pieces", "follow_bones", "skinned_cut", "hold_together", "seed");
        Offer("Break all of it", () => { foreach (var one in Things) one.Break(Middle(one), GlobalBasis * Vector3.Forward * Push); });
        Offer("Hit each, a third of what it takes", () => { foreach (var one in Things.Where(one => !one.IsBroken)) one.ApplyDamage(one.BreakEnergy * 0.34f, Middle(one), GlobalBasis * Vector3.Forward * Push); });
    }

    static Vector3 Middle(RuptureObject one) => one.GlobalPosition + Vector3.Up * 1.6f;

    static RuptureMatter Stone()
    {
        var made = (RuptureMatter)RuptureMatter.Preset("concrete").Duplicate();
        made.ResourceName = "Stone of the column";
        return made;
    }

    RuptureObject Column()
    {
        var made = RuptureSamples.Column();
        made.Matter = stone;
        RuptureSamples.Give(made, ("damage_adds_up", true));
        return made;
    }

    static RuptureObject Vase()
    {
        var made = Stock.Breaks("glass", null, ("pieces", 70), ("hold_together", false), ("own_style", true), ("pattern", (int)FracturePattern.Voronoi));
        made.Moves = true;
        made.Inside = HallLooks.Plain(new Color("9e6649"), 0.95f);
        var glaze = HallLooks.Plain(new Color("17385c"), 0.12f);
        (glaze.MetallicSpecular, glaze.ClearcoatEnabled) = (0.7f, true);
        made.AddChild(Stock.Turned(Stock.Vase, glaze, 64));
        return made;
    }

    // A sign that hangs from a gantry: what is held is its upper edge, and its letters are decoration that goes along with the pieces.
    void Hang(Vector3 at)
    {
        const float wide = 3f, high = 1.5f, foot = 1.45f, post = 0.16f, top = foot + high + 0.22f;
        foreach (float side in new[] { -1f, 1f }) Stock.Solid(this, at + new Vector3(side * (wide / 2f + 0.25f), (top + post) / 2f, 0f), new Vector3(post, top + post, post), Stock.Hall.Steel);
        Stock.Solid(this, at + new Vector3(0f, top + post / 2f, 0f), new Vector3(wide + 0.5f - post, post, post), Stock.Hall.Steel);
        foreach (float side in new[] { -1f, 1f }) Stock.Solid(this, at + new Vector3(side * wide * 0.36f, top - 0.16f, 0f), new Vector3(0.07f, 0.32f, 0.2f), Stock.Hall.Orange);
        var sign = Breaks("Hanging sign", () => Sign(new Vector3(wide, high, 0.12f)), at + Vector3.Up * foot, "pieces", "hold_together", "pattern", "toughness", "seed");
        Offer("What holds it", sign, one => one.GetNode("Held"), "size", "centre");
        Offer("Its letters", sign, one => one.GetNode("Letters/Decoration"), nameof(RuptureDecoration.WholeBelow));
    }

    static RuptureObject Sign(Vector3 size)
    {
        var made = Stock.Block(size, "concrete", "concrete", "stone_inside", ("pieces", 90), ("hold_together", true));
        var letters = new MeshInstance3D { Name = "Letters", Mesh = new TextMesh { Text = "RUPTURE", Font = Look.Heavy, FontSize = 96, PixelSize = 0.0078f, Depth = 0.05f, Material = Stock.Hall.Orange }, Position = new Vector3(0f, size.Y / 2f, size.Z / 2f + 0.022f) };
        letters.AddChild(new RuptureDecoration { Name = "Decoration" });
        made.AddChild(letters);
        var held = new RuptureFoundationBox { Name = "Held", Position = Vector3.Up * (size.Y - 0.1f) };
        held.Set("size", new Vector3(size.X + 0.2f, 0.3f, size.Z + 0.2f));
        made.AddChild(held);
        return made;
    }

    static RuptureObject Mast()
    {
        var made = Stock.Breaks("concrete", "stone_inside", ("pieces", 90), ("hold_together", true), ("follow_bones", true));
        made.AddChild(MastMesh.Swaying());
        return made;
    }
}
