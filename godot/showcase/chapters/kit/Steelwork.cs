using Godot;

namespace Rupture.Showcase;

/// <summary>Things of steel that nothing breaks: they dent and bend.</summary>
static class Steelwork
{
    /// <summary>The options that come first of what dents.</summary>
    internal static readonly string[] First = ["softness", "least_speed", "most_dents", "Matter"];

    /// <summary>A container as they are shipped, m.</summary>
    internal static readonly Vector3 Short = new(4.2f, 2.59f, 2.44f), Long = new(6.06f, 2.59f, 2.44f);

    /// <summary>Has a body dent.</summary>
    /// <param name="of">It.</param>
    /// <param name="softness">How easily.</param>
    internal static RuptureDentable Dents(PhysicsBody3D of, float softness)
    {
        var made = new RuptureDentable { Name = "Dents" };
        made.Set("softness", softness);
        of.AddChild(made);
        return made;
    }

    /// <summary>A drum that stands on its foot and falls over when it is pushed.</summary>
    /// <param name="under">What it is put under.</param>
    /// <param name="at">Where its foot is.</param>
    /// <param name="paint">Its colour.</param>
    internal static RuptureDentable Drum(Node under, Vector3 at, Material paint)
    {
        var drum = new Loose { Name = "Drum", Mass = 24f, Position = at };
        drum.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.302f, Height = 0.88f }, Position = Vector3.Up * 0.44f });
        drum.AddChild(Stock.Turned(Stock.Drum, paint, 40));
        under.AddChild(drum, true);
        return Dents(drum, 3f);
    }

    /// <summary>A shipping container.</summary>
    /// <param name="under">What it is put under.</param>
    /// <param name="at">The middle of its foot.</param>
    /// <param name="shape">Its mesh, painted.</param>
    /// <param name="size">m.</param>
    internal static RuptureDentable Container(Node under, Transform3D at, Mesh shape, Vector3 size)
    {
        var body = new StaticBody3D { Name = "Container", Transform = at };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = Vector3.Up * (size.Y / 2f) });
        body.AddChild(new MeshInstance3D { Mesh = shape });
        under.AddChild(body, true);
        return Dents(body, 3f);
    }

    /// <summary>A plate that is fixed and dents.</summary>
    /// <param name="under">What it is put under.</param>
    /// <param name="at">Its middle.</param>
    /// <param name="size">m.</param>
    /// <param name="look">Its look.</param>
    internal static RuptureDentable Plate(Node under, Vector3 at, Vector3 size, Material look)
    {
        const float square = 0.05f;
        var body = new StaticBody3D { Name = "Plate", Position = at };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        // (Of many squares: it dents where it has corners.)
        body.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = size, SubdivideWidth = Mathf.RoundToInt(size.X / square) - 1, SubdivideHeight = Mathf.RoundToInt(size.Y / square) - 1, Material = look } });
        under.AddChild(body);
        return Dents(body, 1f);
    }

    /// <summary>A loose post of I section. It stands on its end, bends where it is hit, and goes over in one piece.</summary>
    /// <param name="under">What it is put under.</param>
    /// <param name="at">Where its foot is.</param>
    /// <param name="high">m.</param>
    /// <param name="wide">Its flanges, m.</param>
    /// <param name="paint">Its colour.</param>
    internal static RuptureDentable Post(Node under, Vector3 at, float high, float wide, Material paint)
    {
        var post = new Loose { Name = "Post", Mass = high * wide * 330f, Position = at };
        var look = new MeshInstance3D { Mesh = PostMesh.Make(high, wide, paint) };
        var solid = new CollisionShape3D { Shape = look.Mesh.CreateConvexShape() };
        foreach (var one in new Node[] { solid, look, new Bent { Drawn = look, Solid = solid } }) post.AddChild(one);
        under.AddChild(post);
        var dents = Dents(post, 1.6f);
        dents.Set("least_speed", 12f);      // (shots bend it, its own fall does not)
        return dents;
    }
}
