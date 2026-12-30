using System;
using Godot;
using Rupture.Samples;

namespace Rupture.Showcase;

/// <summary>What chapters are furnished with: looks, shapes, things that break and things that never do.</summary>
static class Stock
{
    const float Round = 0f, Square = 1f;    // outlines

    /// <summary>A vase as tall as a child, hollow. Height, radius, outline: from the middle of its foot, up its outside, and down its inside.</summary>
    internal static readonly Vector3[] Vase = Scaled(1.5f,
        new(0f, 0f, 0f), new(0f, 0.10f, 0f), new(0.02f, 0.11f, 0f), new(0.05f, 0.10f, 0f), new(0.12f, 0.14f, 0f), new(0.22f, 0.19f, 0f), new(0.32f, 0.205f, 0f), new(0.42f, 0.185f, 0f),
        new(0.50f, 0.135f, 0f), new(0.56f, 0.095f, 0f), new(0.62f, 0.09f, 0f), new(0.67f, 0.115f, 0f), new(0.685f, 0.13f, 0f), new(0.69f, 0.12f, 0f), new(0.67f, 0.10f, 0f), new(0.62f, 0.073f, 0f),
        new(0.56f, 0.078f, 0f), new(0.50f, 0.118f, 0f), new(0.42f, 0.167f, 0f), new(0.32f, 0.187f, 0f), new(0.22f, 0.172f, 0f), new(0.12f, 0.12f, 0f), new(0.06f, 0.06f, 0f), new(0.05f, 0f, 0f));

    /// <summary>A large bottle with a long neck, hollow.</summary>
    internal static readonly Vector3[] Bottle = Scaled(1f,
        new(0f, 0f, 0f), new(0f, 0.105f, 0f), new(0.015f, 0.12f, 0f), new(0.28f, 0.12f, 0f), new(0.34f, 0.105f, 0f), new(0.39f, 0.065f, 0f), new(0.43f, 0.04f, 0f), new(0.55f, 0.034f, 0f), new(0.552f, 0.044f, 0f),
        new(0.58f, 0.044f, 0f), new(0.582f, 0.026f, 0f), new(0.43f, 0.03f, 0f), new(0.385f, 0.055f, 0f), new(0.335f, 0.094f, 0f), new(0.28f, 0.109f, 0f), new(0.03f, 0.109f, 0f), new(0.022f, 0f, 0f));

    /// <summary>A steel drum with two rolled hoops and a rim, closed.</summary>
    internal static readonly Vector3[] Drum = Scaled(1f,
        new(0.02f, 0f, 0f), new(0.02f, 0.285f, 0f), new(0f, 0.29f, 0f), new(0f, 0.302f, 0f), new(0.03f, 0.302f, 0f), new(0.035f, 0.29f, 0f), new(0.12f, 0.29f, 0f), new(0.2f, 0.29f, 0f), new(0.28f, 0.29f, 0f), new(0.295f, 0.303f, 0f), new(0.31f, 0.29f, 0f),
        new(0.38f, 0.29f, 0f), new(0.45f, 0.29f, 0f), new(0.52f, 0.29f, 0f), new(0.58f, 0.29f, 0f), new(0.595f, 0.303f, 0f), new(0.61f, 0.29f, 0f), new(0.69f, 0.29f, 0f), new(0.77f, 0.29f, 0f), new(0.845f, 0.29f, 0f), new(0.85f, 0.302f, 0f), new(0.88f, 0.302f, 0f), new(0.88f, 0.29f, 0f), new(0.86f, 0.285f, 0f), new(0.86f, 0f, 0f));

    static readonly HallLooks hall = new();
    static readonly Lazy<Material> pine = new(Pine);

    /// <summary>What the hall is made of.</summary>
    internal static HallLooks Hall => hall;

    /// <summary>One of the looks that come with Rupture or with its plain demos: concrete, stone, stone_inside, broken, glass, steel, paint, brick, brick_inside, timber.</summary>
    internal static Material Surface(string name) => name is "brick" or "brick_inside" or "timber" ? GD.Load<Material>($"res://demo/kit/{name}.tres") : RuptureSamples.Look(name);

    /// <summary>One of the pictures those looks are made of.</summary>
    internal static Texture2D Picture(string name) => GD.Load<Texture2D>($"res://demo/textures/{name}.jpg");

    /// <summary>Something that breaks, without its meshes yet.</summary>
    /// <param name="matter">What it is made of.</param>
    /// <param name="inside">The look of its broken faces; null: as Rupture has it.</param>
    /// <param name="settings">Its settings, as the inspector names them.</param>
    internal static RuptureObject Breaks(string matter, string inside, params (string Name, Variant Value)[] settings)
    {
        var made = new RuptureObject { Matter = RuptureSamples.Matter(matter), Inside = inside is null ? null : Surface(inside) };
        RuptureSamples.Give(made, settings);
        return made;
    }

    /// <summary>The same as a box that stands on its foot.</summary>
    /// <param name="size">m.</param>
    /// <param name="look">Its look.</param>
    /// <param name="matter">What it is made of.</param>
    /// <param name="inside">The look of its broken faces.</param>
    /// <param name="settings">Its settings.</param>
    internal static RuptureObject Block(Vector3 size, string look, string matter, string inside, params (string Name, Variant Value)[] settings)
    {
        var made = Breaks(matter, inside, settings);
        RuptureSamples.Box(made, "Block", Vector3.Up * (size.Y / 2f), size, Surface(look));
        return made;
    }

    /// <summary>The fluted stone column of Rupture's samples: small pieces in its slender shaft, large ones in its foot and capital.</summary>
    /// <param name="size">How large, as a share of the one that is 3.85 m high.</param>
    internal static RuptureObject Column(float size)
    {
        var made = RuptureSamples.Column();
        var shape = (Turned)made.GetNode<MeshInstance3D>("Column").Mesh;
        (shape.Profile, shape.Deep) = (Array.ConvertAll(shape.Profile, one => new Vector3(one.X * size, one.Y * size, one.Z)), shape.Deep * size);
        RuptureSamples.Give(made, ("focus", made.Get("focus").AsVector3() * size), ("focus_size", made.Get("focus_size").AsSingle() * size));
        return made;
    }

    /// <summary>A shape turned round its upright axis.</summary>
    /// <param name="profile">Its outline.</param>
    /// <param name="look">Its look.</param>
    /// <param name="around">How many sides it has.</param>
    internal static MeshInstance3D Turned(Vector3[] profile, Material look, int around = 48) => RuptureSamples.Drawn("Turned", Vector3.Zero, new Turned { Profile = profile, Around = around, Material = look });

    /// <summary>The outline of a round bar.</summary>
    /// <param name="radius">Half its width, m.</param>
    /// <param name="length">How long it is, m.</param>
    /// <param name="rings">Into how many lengths its side is divided.</param>
    internal static Vector3[] Bar(float radius, float length, int rings = 1)
    {
        var made = new Vector3[rings + 3];
        for (int i = 0; i <= rings; i++) made[i + 1] = new Vector3(length * i / rings, radius, Round);
        (made[0], made[^1]) = (Vector3.Zero, new Vector3(length, 0f, Round));
        return made;
    }

    /// <summary>A crate of boards with a frame on each side, hollow.</summary>
    /// <param name="wide">How large it is, m.</param>
    /// <param name="seed">For its cut.</param>
    internal static RuptureObject Crate(float wide, int seed)
    {
        const float board = 0.025f, batten = 0.1f;
        float box = wide - 2f * board, side = (box - board) / 2f, inner = box - 2f * board, edge = (wide - board) / 2f, end = (wide - batten) / 2f;
        var made = Breaks("timber", "timber", ("pieces", 110), ("own_style", true), ("pattern", (int)FracturePattern.Splinters), ("seed", seed));
        made.Moves = true;
        int count = 0;
        void Board(Vector3 at, Vector3 size, bool frame = false) => RuptureSamples.Box(made, $"Board{++count}", at + Vector3.Up * (wide / 2f), size, frame ? pine.Value : Surface("timber"));
        foreach (float way in new[] { -1f, 1f })
        {
            Board(new Vector3(0f, 0f, way * side), new Vector3(box, box, board));
            Board(new Vector3(way * side, 0f, 0f), new Vector3(board, box, inner));
            Board(new Vector3(0f, way * side, 0f), new Vector3(inner, board, inner));
            // (The frames of front and back reach round the corners, those of the sides fit between them.)
            foreach (float up in new[] { -1f, 1f })
            {
                Board(new Vector3(0f, up * end, way * edge), new Vector3(wide, batten, board), true);
                Board(new Vector3(way * edge, up * end, 0f), new Vector3(board, batten, box), true);
                Board(new Vector3(up * end, 0f, way * edge), new Vector3(batten, wide - 2f * batten, board), true);
                Board(new Vector3(way * edge, 0f, up * (box - batten) / 2f), new Vector3(board, wide - 2f * batten, batten), true);
            }
        }

        return made;
    }

    // The frame of a crate: the same boards, sawn fresh.
    static StandardMaterial3D Pine()
    {
        var look = (StandardMaterial3D)Surface("timber").Duplicate();
        (look.AlbedoTexture, look.AlbedoColor, look.Roughness) = (null, new Color("a8794a"), 0.8f);
        return look;
    }

    /// <summary>A rolled steel beam that stands on its end.</summary>
    /// <param name="high">m.</param>
    /// <param name="wide">Its flanges, m.</param>
    internal static RuptureObject Beam(float high, float wide)
    {
        const float flange = 0.05f, web = 0.035f;
        var made = Breaks("steel", "steel", ("pieces", 30));
        // (One mesh: a blow dents the mesh of an object, and not those beside it.)
        var parts = new SurfaceTool();
        foreach (var (at, size) in new[] { (new Vector3(0f, high / 2f, (flange - wide) / 2f), new Vector3(wide, high, flange)), (new Vector3(0f, high / 2f, (wide - flange) / 2f), new Vector3(wide, high, flange)), (Vector3.Up * high / 2f, new Vector3(web, high, wide - 2f * flange)) })
            parts.AppendFrom(new RealBox { Size = size, From = at }, 0, new Transform3D(Basis.Identity, at));
        var shape = parts.Commit();
        shape.SurfaceSetMaterial(0, Surface("steel"));
        made.AddChild(RuptureSamples.Drawn("Beam", Vector3.Zero, shape));
        return made;
    }

    /// <summary>Something that never breaks.</summary>
    /// <param name="under">What it is put under.</param>
    /// <param name="at">Its middle.</param>
    /// <param name="size">m.</param>
    /// <param name="look">Its look.</param>
    internal static StaticBody3D Solid(Node under, Vector3 at, Vector3 size, Material look)
    {
        var made = new StaticBody3D { Position = at };
        made.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        made.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = size, Material = look } });
        under.AddChild(made);
        return made;
    }

    /// <summary>A block of concrete to stand things on, with an orange line round its top and its name on its front.</summary>
    /// <param name="under">What it is put under.</param>
    /// <param name="foot">The middle of its foot.</param>
    /// <param name="size">m.</param>
    /// <param name="name">What is on it; empty for nothing.</param>
    internal static void Plinth(Node under, Vector3 foot, Vector3 size, string name = "")
    {
        Solid(under, foot + Vector3.Up * (size.Y / 2f), size, hall.Block);
        float line = Mathf.Min(0.05f, size.Y * 0.16f), high = foot.Y + size.Y - line * 1.4f;
        under.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(size.X + 0.012f, line, size.Z + 0.012f), Material = hall.Orange }, Position = foot with { Y = high } });
        if (name.Length > 0) Name(under, name, new Vector3(foot.X, foot.Y + (size.Y - line * 2f) / 2f, foot.Z + size.Z / 2f + 0.01f), Mathf.Min(0.2f, size.Y * 0.42f), Look.Ink);
    }

    /// <summary>Paints a name on something, facing +Z.</summary>
    /// <param name="under">What it is put under.</param>
    /// <param name="text">The name.</param>
    /// <param name="at">Its middle.</param>
    /// <param name="high">How tall its capitals are, m.</param>
    /// <param name="colour">The paint.</param>
    internal static Label3D Name(Node under, string text, Vector3 at, float high, Color colour)
    {
        var made = new Label3D
        {
            Text = text.ToUpperInvariant(),
            Font = Look.Heavy,
            FontSize = 96,
            OutlineSize = 0,
            PixelSize = high / 67f,
            Modulate = colour,
            Position = at,
            Shaded = true,
            AlphaCut = Label3D.AlphaCutMode.OpaquePrepass,
            DoubleSided = false,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            GIMode = GeometryInstance3D.GIModeEnum.Disabled,
        };
        under.AddChild(made);
        return made;
    }

    static Vector3[] Scaled(float by, params Vector3[] profile) => Array.ConvertAll(profile, p => new Vector3(p.X * by, p.Y * by, p.Z));

    /// <summary>A square post, for a foot or a stand.</summary>
    /// <param name="wide">How wide it is, m.</param>
    /// <param name="high">How high it is, m.</param>
    internal static Vector3[] Post(float wide, float high) => [new(0f, 0f, Square), new(0f, wide / 2f, Square), new(high, wide / 2f, Square), new(high, 0f, Square)];
}
