using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>Glass: a shop front of six panes, a laminated pane that stays in its frame, and bottles on a bench.</summary>
public partial class GlassChapter : Chapter
{
    const float Wide = 2.5f, High = 2.3f, Post = 0.12f, Foot = 0.35f, Left = -7.6f, Thick = 0.012f;

    Recut front;

    /// <inheritdoc />
    internal override View View => new(new Vector3(1f, 2.5f, 0f), -17f, 3.5f, 19.5f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Rifle", "Ball", "Touch", "Charge", "Rocket"];

    /// <inheritdoc />
    internal override string Status => $"{front.All.Count(one => !one.IsBroken)} of {front.All.Count()} panes of the shop front whole";

    /// <inheritdoc />
    protected override void Build()
    {
        Stock.Plinth(this, new Vector3(-3.6f, 0f, -0.6f), new Vector3(9.2f, Foot, 4.4f));
        var places = new List<Vector3>();
        for (int row = 0; row < 2; row++) for (int i = 0; i < 3; i++) places.Add(new Vector3(Left + (i + 0.5f) * (Wide + Post) + Post / 2f, Foot + Post + row * (High + Post), 0f));
        Frame(new Vector3(Left, Foot, 0f), 3, 2);
        front = Breaks("Shop front", i => Pane(new Vector3(Wide, High, Thick), i + 1, ("hold_together", false)), places, Web);
        Stock.Plinth(this, new Vector3(3f, 0f, 0f), new Vector3(3.4f, Foot, 1.6f), "Laminated");
        Frame(new Vector3(3f - Wide / 2f - Post, Foot, 0f), 1, 1);
        Breaks("Laminated pane", () => Pane(new Vector3(Wide, High, Thick * 2f), 9, ("hold_together", true), ("toughness", 3f)), new Vector3(3f, Foot + Post, 0f), Web);
        Bench(new Vector3(6.6f, 0f, 1.2f));
        Offer("Break the shop front", () => { foreach (var one in front.All) one.Break(one.GlobalTransform * new Vector3(0.3f, 1.3f, 0f), GlobalBasis * Vector3.Forward * 4f); });
    }

    static string[] Web => ["rings", "rays", "toughness", "hold_together", "web_radius", "random_rings", "ring_focus", "random_rays", "pattern", "pieces"];

    static RuptureObject Pane(Vector3 size, int seed, params (string Name, Variant Value)[] more)
        => Stock.Block(size, "glass", "glass", "glass", [("own_style", true), ("pattern", (int)FracturePattern.Radial), ("axis_mode", (int)AxisMode.Thinnest), ("rings", 7), ("rays", 18), ("seed", seed), .. more]);

    // Posts and rails of black steel, from its lower left corner.
    void Frame(Vector3 from, int across, int rows)
    {
        float wide = across * (Wide + Post) + Post, high = rows * (High + Post) + Post;
        for (int i = 0; i <= across; i++) Stock.Solid(this, from + new Vector3(Post / 2f + i * (Wide + Post), high / 2f, 0f), new Vector3(Post, high, 0.16f), Stock.Hall.Steel);
        for (int row = 0; row <= rows; row++) for (int i = 0; i < across; i++) Stock.Solid(this, from + new Vector3(Post + Wide / 2f + i * (Wide + Post), Post / 2f + row * (High + Post), 0f), new Vector3(Wide, Post, 0.16f), Stock.Hall.Steel);
        foreach (int i in new[] { 0, across })
        {
            // (Struts to the back hold it up.)
            var strut = new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(0.08f, high * 0.95f, 0.08f), Material = Stock.Hall.Steel } };
            strut.Transform = new Transform3D(new Basis(Vector3.Right, 0.42f), from + new Vector3(Mathf.Clamp(i * (Wide + Post), 0.06f, wide - 0.06f), high * 0.43f, -high * 0.2f));
            AddChild(strut);
        }
    }

    // A bench of planks with seven bottles on it.
    void Bench(Vector3 at)
    {
        var timber = Stock.Surface("timber");
        Stock.Solid(this, at + new Vector3(0f, 0.96f, 0f), new Vector3(3f, 0.08f, 0.7f), timber);
        foreach (float x in new[] { -1.2f, 1.2f }) Stock.Solid(this, at + new Vector3(x, 0.46f, 0f), new Vector3(0.12f, 0.92f, 0.6f), timber);
        Breaks("Bottles", i => Bottles.One(i, 45), Enumerable.Range(0, Bottles.InARow).Select(i => at + new Vector3(-1.2f + i * 0.4f, 1f, 0.08f * (i % 2 * 2 - 1))).ToArray(), "open_speed", "toughness", "hold_together", "piece_life", "piece_end", "pieces", "pattern");
    }
}
