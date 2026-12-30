using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <content>What is on the stands: concrete, brick, timber, glass and steel.</content>
public partial class RangeChapter
{
    static readonly (string Name, string Says)[] stands =
    [
        ("Concrete", "chips, cracks, breaks into lumps"), ("Brick", "crumbles, and parts along its mortar"), ("Timber", "splinters along the grain"),
        ("Glass", "stars, and falls out part by part"), ("Steel", "takes holes and dents, and bends"),
    ];

    // Where the mortar is in the picture the bricks have.
    readonly RuptureBricks joints = new() { HeightMap = Stock.Picture("brick_height"), TileSize = 1.15f };

    void Furnish(int which, Node3D on)
    {
        switch (which)
        {
            case 0: Concrete(on); break;
            case 1: Brick(on); break;
            case 2: Timber(on); break;
            case 3: Glass(on); break;
            default: Steel(on); break;
        }
    }

    static Transform3D At(float x, float y, float z, float turn = 0f) => new(new Basis(Vector3.Up, Mathf.DegToRad(turn)), new Vector3(x, y, z));

    void Concrete(Node3D on) => BreaksOn(on, "Concrete", which => which == 1 ? Stock.Column(0.54f) : Stock.Block(new Vector3(2.6f, 2.1f, 0.22f), "concrete", "concrete", "broken", ("pieces", 160), ("seed", 1)),
        [At(-0.55f, 0f, -0.3f), At(1.5f, 0f, -0.1f)], "toughness", "damage_adds_up", "pieces", "show_cracks", "hold_together");

    void Brick(Node3D on) => BreaksOn(on, "Brick", which =>
    {
        var made = Stock.Block(which == 0 ? new Vector3(2.76f, 1.98f, 0.22f) : new Vector3(0.52f, 1.15f, 0.52f), "brick", "brick", "brick_inside", ("pieces", 260), ("seed", which + 1), ("own_style", true), ("pattern", (int)FracturePattern.Bricks));
        made.Bricks = joints;
        return made;
    }, [At(-0.45f, 0f, -0.3f), At(1.6f, 0f, 0f)], "toughness", "damage_adds_up", "pieces", "show_cracks", "hold_together");

    void Timber(Node3D on)
    {
        BreaksOn(on, "Boards", _ => Stock.Block(new Vector3(2.6f, 1.92f, 0.07f), "timber", "timber", "timber", ("pieces", 150), ("own_style", true), ("pattern", (int)FracturePattern.Splinters), ("axis_mode", (int)AxisMode.Fixed), ("axis", (int)FractureAxis.X), ("strength", 0.2f)),
            [At(-0.55f, 0f, -0.3f)], "toughness", "pieces", "strength", "damage_adds_up", "hold_together");
        BreaksOn(on, "Crates", which => Stock.Crate(0.7f, which + 1), [At(1.35f, 0f, -0.35f, -8f), At(1.45f, 0.7f, -0.4f, 13f), At(1f, 0f, 0.75f, -31f)], "toughness", "pieces", "piece_life", "hold_together", "piece_end");
    }

    // Three panes in a frame of steel, which holds what is left of them; before them seven bottles on a board.
    void Glass(Node3D on)
    {
        const float wide = 0.92f, high = 1.95f, bar = 0.07f, pitch = wide + bar, z = -0.45f;
        for (int i = 0; i <= 3; i++) Stock.Solid(on, new Vector3((i - 1.5f) * pitch, bar + high / 2f, z), new Vector3(bar, high, 0.1f), Stock.Hall.Steel);
        foreach (float y in new[] { bar / 2f, bar * 1.5f + high }) Stock.Solid(on, new Vector3(0f, y, z), new Vector3(3f * pitch + bar, bar, 0.1f), Stock.Hall.Steel);
        BreaksOn(on, "Panes", which => Pane(new Vector3(wide, high, 0.01f), which + 1), Enumerable.Range(-1, 3).Select(i => At(i * pitch, bar, z)).ToArray(), "rings", "rays", "toughness", "hold_together", "damage_adds_up");
        Stock.Solid(on, new Vector3(0f, 0.8f, 0.95f), new Vector3(2.5f, 0.05f, 0.3f), Stock.Surface("timber"));
        foreach (float x in new[] { -0.95f, 0.95f }) Stock.Solid(on, new Vector3(x, 0.3875f, 0.95f), new Vector3(0.09f, 0.775f, 0.24f), Stock.Surface("timber"));
        BreaksOn(on, "Bottles", which => Bottles.One(which, 30, 0.62f, 28), Enumerable.Range(0, Bottles.InARow).Select(i => At(-0.99f + i * 0.33f, 0.825f, 0.95f)).ToArray(), "open_speed", "toughness", "hold_together", "piece_life", "piece_end", "pieces");
    }

    // Tougher than a pane really is, so that a bullet shoots a part out of it.
    static RuptureObject Pane(Vector3 size, int seed)
    {
        var made = Stock.Block(size, "glass", "glass", "glass", ("pieces", 90), ("seed", seed), ("toughness", 150f), ("damage_adds_up", false), ("own_style", true), ("pattern", (int)FracturePattern.Radial), ("axis_mode", (int)AxisMode.Thinnest), ("rings", 7), ("rays", 18));
        // (It is held along all four sides.)
        const float grip = 0.22f;
        foreach (float side in new[] { -1f, 1f })
        {
            Held(new Vector3(side * size.X / 2f, size.Y / 2f, 0f), new Vector3(grip, size.Y + 0.02f, 0.1f));
            Held(new Vector3(0f, (1f + side) * size.Y / 2f, 0f), new Vector3(size.X + 0.02f, grip, 0.1f));
        }

        return made;

        void Held(Vector3 at, Vector3 box)
        {
            var one = new RuptureFoundationBox { Name = "Held", Position = at };
            one.Set("size", box);
            made.AddChild(one, true);
        }
    }

    // A plate in a frame, a post, and three drums.
    void Steel(Node3D on)
    {
        var plate = Steelwork.Plate(on, new Vector3(-0.95f, 1.12f, -0.45f), new Vector3(1.5f, 1.6f, 0.012f), HallLooks.Painted(new Color("9aa0a5"), 0.42f));
        foreach (float x in new[] { -1.76f, -0.14f }) Stock.Solid(on, new Vector3(x, 1.03f, -0.47f), new Vector3(0.08f, 2.06f, 0.1f), Stock.Hall.Orange);
        Stock.Solid(on, new Vector3(-0.95f, 1.99f, -0.47f), new Vector3(1.54f, 0.08f, 0.1f), Stock.Hall.Orange);
        Offer("Steel plate", plate, Steelwork.First);
        Offer("Steel post", Steelwork.Post(on, new Vector3(0.3f, 0f, -0.4f), 2.1f, 0.2f, HallLooks.Painted(new Color("8f2f20"), 0.55f)), Steelwork.First);
        Material red = HallLooks.Painted(new Color("8f2f20"), 0.45f), blue = HallLooks.Painted(new Color("2a4a63"), 0.45f);
        Offer("Drums", [Steelwork.Drum(on, new Vector3(1.3f, 0f, -0.15f), red), Steelwork.Drum(on, new Vector3(1.95f, 0f, -0.45f), blue), Steelwork.Drum(on, new Vector3(1.63f, 0.885f, -0.3f), red)], Steelwork.First);
    }
}
