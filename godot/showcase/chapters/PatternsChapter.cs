using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>Twelve slabs alike, each cut in another pattern, and a larger one to make a pattern of one's own on.</summary>
public partial class PatternsChapter : Chapter
{
    const float Apart = 1.95f, Left = -8f, Ledge = 2.7f, Push = 3.5f;

    static readonly (FracturePattern Pattern, string Name)[] slabs =
    [
        (FracturePattern.Voronoi, "Voronoi"), (FracturePattern.Splinters, "Splinters"), (FracturePattern.Slabs, "Slabs"), (FracturePattern.Radial, "Radial"), (FracturePattern.Bricks, "Bricks"), (FracturePattern.Hexagon, "Hexagon"),
        (FracturePattern.Voxels, "Voxels"), (FracturePattern.Tets, "Tets"), (FracturePattern.Thickness, "Thickness"), (FracturePattern.Slice, "Slice"), (FracturePattern.Slices, "Slices"), (FracturePattern.Custom, "Custom"),
    ];

    static readonly Lazy<Material> face = new(Painted);

    // Where the mortar is in the picture the brick slab has: it comes apart along the joints one sees.
    readonly RuptureBricks joints = new() { HeightMap = Stock.Picture("brick_height"), TileSize = 1.15f };

    Recut twelve, own;

    /// <inheritdoc />
    internal override View View => new(new Vector3(1f, 2.4f, 0f), -12f, 5f, 21f);

    /// <inheritdoc />
    internal override IReadOnlyList<string> Tools { get; } = ["Ball", "Rifle", "Rocket", "Touch", "Charge", "Carve"];

    /// <inheritdoc />
    internal override string Status => ((RuptureObject)own.Subject.Of) is { IsReady: true } one ? $"Your own: {(one.IsBroken ? "broken" : $"cut in the {Called(one.Get("pattern").AsInt32())} pattern")}" : "Your own: it is being cut";

    static string Called(int pattern) => Array.Find(slabs, one => (int)one.Pattern == pattern).Name ?? ((FracturePattern)pattern).ToString();

    /// <inheritdoc />
    protected override void Build()
    {
        Stock.Plinth(this, new Vector3(Left + Apart * 2.5f, 0f, -2.6f), new Vector3(Apart * 6f + 0.2f, Ledge, 1.5f));
        Stock.Plinth(this, new Vector3(Left + Apart * 2.5f, 0f, 0.6f), new Vector3(Apart * 6f + 0.2f, 0.4f, 1.6f));
        for (int i = 0; i < slabs.Length; i++) Stock.Name(this, slabs[i].Name, Place(i) + new Vector3(0f, -0.21f, i < 6 ? 0.81f : 0.76f), 0.17f, Look.Ink);
        own = Breaks("Your own", () => Slab(new Vector3(3f, 3.7f, 0.6f), FracturePattern.Voronoi, 60, 3), new Vector3(6.3f, 0.4f, 0f), "pattern", "pieces", "seed", "axis_mode", "axis", "strength", "rings", "rays", "cell_size", "jitter", "focus_strength", "clusters", "crack_width");
        Stock.Plinth(this, new Vector3(6.3f, 0f, 0f), new Vector3(3.6f, 0.4f, 1.8f), "Your own");
        twelve = Breaks("All twelve", i => Slab(new Vector3(1.5f, 1.75f, 0.42f), slabs[i].Pattern, 40, i + 3), Enumerable.Range(0, slabs.Length).Select(Place).ToArray(), "pieces", "hold_together", "crack_width", "clusters", "focus_strength", "unevenness", "Matter");
        Offer("Joints of the bricks", twelve, one => one.Bricks, nameof(RuptureBricks.HeightMap), nameof(RuptureBricks.TileSize), nameof(RuptureBricks.Rows), nameof(RuptureBricks.BricksInARow), nameof(RuptureBricks.RowOffset), nameof(RuptureBricks.Variation));
        Offer("Break all twelve", () => Break(twelve));
        Offer("Break your own", () => Break(own));
    }

    // The broken faces are painted: the pattern is what is to be seen here.
    static StandardMaterial3D Painted()
    {
        var look = (StandardMaterial3D)Stock.Surface("stone_inside").Duplicate();
        look.AlbedoColor = Look.Orange.Lerp(new Color("d9b59a"), 0.25f);
        return look;
    }

    void Break(Recut all) { foreach (var one in all.All) one.Break(one.GlobalTransform * new Vector3(0f, 0.9f, 0.2f), GlobalBasis * Vector3.Forward * Push); }

    static Vector3 Place(int i) => i < 6 ? new Vector3(Left + i * Apart, 0.4f, 0.6f) : new Vector3(Left + (i - 6) * Apart, Ledge, -2.6f);

    RuptureObject Slab(Vector3 size, FracturePattern pattern, int pieces, int seed)
    {
        bool flat = pattern is FracturePattern.Radial or FracturePattern.Hexagon;
        string look = pattern == FracturePattern.Bricks ? "brick" : "stone";
        var made = Stock.Block(size, look, "concrete", look == "brick" ? "brick_inside" : "stone_inside", ("pieces", pieces), ("seed", seed), ("hold_together", false), ("own_style", true), ("pattern", (int)pattern), ("axis_mode", (int)(flat ? AxisMode.Thinnest : AxisMode.Fixed)));
        if (pattern == FracturePattern.Bricks) made.Bricks = joints;
        else made.Inside = face.Value;
        // (These two follow marks that are put under the object.)
        if (pattern == FracturePattern.Custom) for (int i = 0; i < 46; i++) Mark(Vector3.Up * (size.Y / 2f) + Spiral(i) * new Vector3(size.X, size.Y, 0f), 0f);
        if (pattern == FracturePattern.Slices) for (int i = 0; i < 7; i++) Mark(Vector3.Up * (size.Y * (0.14f + i * 0.12f)), 0.5f - i * 0.16f);
        return made;
        void Mark(Vector3 at, float tilt) => made.AddChild(new Marker3D { Position = at, Rotation = new Vector3(0f, 0f, tilt) });
    }

    static Vector3 Spiral(int i) => new Vector3(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f), 0f) * (0.085f * Mathf.Sqrt(i));
}
