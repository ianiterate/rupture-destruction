using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Objects that are given ready-made: cuts saved beforehand, broken versions, and where the bricks are.</content>
public partial class Suite
{
    /// <summary>With a saved cut nothing is cut in play, and the pieces are those that would have been cut.</summary>
    [Test]
    public async Task SavedCutIsUsedAsItIs()
    {
        var column = Column();
        int pieces = column.SaveCut();
        Check(pieces > 10 && column.IsCutUpToDate(), $"it is cut and saved: {pieces}");
        string path = OwnFile("saved_cut_test.res");
        Check(ResourceSaver.Save(column.SavedCut, path, ResourceSaver.SaverFlags.Compress) == Error.Ok, "in a file");
        column.SavedCut = ResourceLoader.Load<RuptureCut>(path, "", ResourceLoader.CacheMode.Ignore);
        Check(column.IsCutUpToDate(), "and that is up to date as well");
        column.Set("hold_together", false);
        Check(column.IsCutUpToDate(), "how it holds together is no matter of the cut");
        Enter(column, Vector3.Zero);
        Check(column.Live.Cutting.work == null, "nothing is left to cut when it enters the scene");
        column.Break(new Vector3(0f, 1.5f, 0f));
        Check(Loose(column).Count == pieces, $"it breaks into those pieces: {Loose(column).Count}");
        float mass = Loose(column).Sum(p => p.mass);
        Check(Mathf.Abs(mass - column.Mass) < column.Mass * 0.02f, $"which weigh what it weighed: {column.Mass}, {mass}");
        await Steps(2);
        column.Restore();
        column.Break(new Vector3(0f, 0.5f, 0f));
        Check(Loose(column).Count == pieces, "and again");
        var other = Column();
        other.SavedCut = column.SavedCut;
        other.Set("pieces", 77);
        Check(!other.IsCutUpToDate(), "with another setting it is out of date");
        other.Free();
        DirAccess.RemoveAbsolute(path);
    }

    /// <summary>An object breaks into the version that was made for it, where it stands and at its size.</summary>
    [Test]
    public async Task BrokenVersionTakesItsPlace()
    {
        var root = new Node3D { Name = "Broken" };
        for (int i = 0; i < 3; i++)
        {
            var part = new MeshInstance3D { Name = $"Part{i}", Mesh = new Godot.BoxMesh { Size = new Vector3(0.5f, 1f, 0.5f) }, Position = new Vector3(0f, i + 0.5f, 0f), MaterialOverride = pink };
            root.AddChild(part);
            part.Owner = root;
        }

        var scene = new PackedScene();
        scene.Pack(root);
        root.Free();
        var column = Column();
        column.BrokenVersions.Add(scene);
        column.RotationDegrees = new Vector3(0f, 90f, 0f);
        column.Scale = Vector3.One * 2f;
        Enter(column, new Vector3(5f, 10f, 0f));
        await Steps(2);
        column.Break(new Vector3(5f, 11f, 0f));
        var parts = Loose(column);
        Check(parts.Count == 3, $"its three parts are the pieces: {parts.Count}");
        Check(Mathf.Abs(parts.Sum(p => p.mass) - column.Mass) < 1f, "and share its weight");
        var top = parts.Select(p => Middle(p)).MaxBy(p => p.Y);
        Check(top.DistanceTo(new Vector3(5f, 15f, 0f)) < 0.01f, $"each where it is in the scene: {top}");
        Check(parts.All(p => p.GetComponent<UnityEngine.MeshRenderer>().sharedMaterials[0].look == pink), "in its own look");
        await Steps(10);
        Check(parts.TrueForAll(p => p.linearVelocity.y < -0.5f) && Middle(parts[2]).Y < 14.95f, $"and they fall: {Middle(parts[2])}");
        column.Restore();
        Check(!column.IsBroken && !parts.Exists(p => p), "put back, they are gone");
    }

    /// <summary>A wall breaks along the mortar that its height map shows.</summary>
    [Test]
    public async Task WallBreaksAlongItsMortar()
    {
        // Four rows of two bricks to a tile of one metre, every other row half a brick along.
        var picture = Image.CreateEmpty(256, 256, false, Image.Format.R8);
        for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                int row = y / 64;
                bool mortar = y % 64 < 4 || (x + row % 2 * 64) % 128 < 4;
                picture.SetPixel(x, y, mortar ? new Color(0.1f, 0f, 0f) : new Color(0.8f, 0f, 0f));
            }

        var bricks = new RuptureBricks { HeightMap = ImageTexture.CreateFromImage(picture) };
        var layout = bricks.Layout();
        Check(layout.courses.Count == 4 && layout.courses.TrueForAll(c => c.joints.Count == 2), $"four rows of two: {layout.courses.Count}, {layout.courses[0].joints.Count}");
        var wall = Wall();
        wall.Bricks = bricks;
        wall.Set("own_style", true);
        wall.Set("pattern", (int)FracturePattern.Bricks);
        wall.Set("pieces", 1000);
        wall.Set("cut_ahead", true);
        Enter(wall, Vector3.Zero);
        await UntilCut(wall);
        wall.Break(new Vector3(0f, 1.5f, 0f));
        var sizes = Loose(wall).Select(p => p.GetComponent<UnityEngine.MeshFilter>().sharedMesh.bounds.size).ToList();
        int whole = sizes.Count(s => Mathf.Abs(s.x - 0.5f) < 0.02f && Mathf.Abs(s.y - 0.25f) < 0.02f && Mathf.Abs(s.z - 0.4f) < 0.01f);
        Check(whole > 60 && sizes.Count is > 90 and < 130, $"bricks of 50 by 25 cm: {whole} of {sizes.Count}");
        bricks.HeightMap = null;
        bricks.Rows = 6;
        Check(bricks.Layout().courses.Count == 6, "without a picture it is a plain bond");
    }
}
