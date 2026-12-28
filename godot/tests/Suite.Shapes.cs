using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Cutting with a shape: holes, plugs and what is left round them.</content>
public partial class Suite
{
    // A wall 4 m wide, 3 m high and 0.4 m thick, standing on the ground.
    static RuptureObject Wall()
    {
        var wall = new RuptureObject { Name = "Wall" };
        wall.Set("pieces", 20);
        wall.Set("hold_together", false);
        wall.Set("cut_ahead", false);
        wall.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(4f, 3f, 0.4f) }, Position = new Vector3(0f, 1.5f, 0f), MaterialOverride = grey });
        return wall;
    }

    // A cylinder of twenty sides, one metre across, lying through the wall 1.5 m up.
    static RuptureCarver Drill(ShapeCut mode)
    {
        var drill = new RuptureCarver { Name = "Drill", Position = new Vector3(0f, 1.5f, 0f), RotationDegrees = new Vector3(90f, 0f, 0f) };
        drill.Set("mode", (int)mode);
        drill.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 2f, RadialSegments = 20, Rings = 0 } });
        return drill;
    }

    bool Meets(Vector3 from) => GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + new Vector3(0f, 0f, 10f))).Count > 0;

    // What is left of an object: its parts, those that were cut again left out.
    static float MassOfParts() => UnityEngine.Object.FindObjectsByType<BreakableObject>().Where(b => !b.IsBroken).Sum(b => b.GetComponent<UnityEngine.Rigidbody>().mass);

    /// <summary>A hole is a hole: what flies through it meets nothing, and what is left can be cut and broken like anything else.</summary>
    [Test]
    public async Task CarverMakesAHoleInAWall()
    {
        var wall = Enter(Wall(), Vector3.Zero);
        var drill = Drill(ShapeCut.Carve);
        AddChild(drill);
        int told = 0;
        wall.Sliced += parts => told = parts;
        await Steps(2);
        float whole = wall.Mass;
        Check(drill.Cut() == 1 && wall.IsBroken && told == 1, $"the wall round the hole is one part: {told}");
        float hole = 0.5f * 20f * 0.25f * Mathf.Sin(Mathf.Pi / 10f) * 0.4f * 2400f;
        Check(Mathf.Abs(MassOfParts() - whole + hole) < whole * 0.01f, $"{whole - hole:F0} kg are left, not {MassOfParts():F0}");
        await Steps(1);
        Check(!Meets(new Vector3(0f, 1.5f, -5f)), "a ray through the hole meets nothing");
        Check(Meets(new Vector3(1.5f, 1.5f, -5f)) && Meets(new Vector3(0f, 2.6f, -5f)), "beside it and above it is wall");
        drill.Position = new Vector3(-1.2f, 1.5f, 0f);
        Check(drill.Cut() == 1, "a second hole");
        await Steps(1);
        Check(!Meets(new Vector3(0f, 1.5f, -5f)) && !Meets(new Vector3(-1.2f, 1.5f, -5f)), "both are open");
        Check(Meets(new Vector3(-0.6f, 2.6f, -5f)), "with wall above them");
        drill.GetChild<MeshInstance3D>(0).Mesh = new Godot.BoxMesh { Size = new Vector3(0.6f, 2f, 0.2f) };
        drill.Position = new Vector3(1.2f, 1.5f, 0f);
        Check(drill.Cut() == 1, "a third, with another shape");
        await Steps(1);
        Check(!Meets(new Vector3(1.45f, 1.5f, -5f)) && Meets(new Vector3(1.2f, 1.7f, -5f)), "it has the shape that was given last");
        wall.Restore();
        await Steps(1);
        Check(!wall.IsBroken && Meets(new Vector3(0f, 1.5f, -5f)), "put back, it is whole");
    }

    /// <summary>Split keeps both sides, Keep only what was inside; and a building loses what is in the shape.</summary>
    [Test]
    public async Task CarverPartsAndKeeps()
    {
        Ground();
        var wall = Enter(Wall(), Vector3.Zero);
        var drill = Drill(ShapeCut.Split);
        AddChild(drill);
        await Steps(2);
        float whole = wall.Mass;
        Check(drill.Cut(wall) == 2, "the plug and the wall round it");
        Check(Mathf.Abs(MassOfParts() - whole) < whole * 0.01f, "and nothing is lost");
        wall.Restore();
        drill.Set("mode", (int)ShapeCut.Keep);
        await Steps(1);
        Check(drill.Cut(wall) == 1 && MassOfParts() < whole * 0.1f, "only the plug");
        wall.Restore();
        await Steps(1);
        Check(wall.Cut(new Godot.BoxMesh { Size = new Vector3(1f, 6f, 1f) }, new Transform3D(Basis.Identity, new Vector3(0f, 1.5f, 0f)), ShapeCut.Carve) == 2, "a slot from top to bottom leaves two");
        wall.QueueFree();
        var frame = Stand(Frame(1));
        await Steps(2);
        drill.Set("mode", (int)ShapeCut.Carve);
        drill.Position = new Vector3(-2f, 1.5f, -2f);
        Check(drill.Cut() == 1 && frame.StandingShare < 0.99f, $"a building loses what is in it: {frame.StandingShare}");
    }
}
