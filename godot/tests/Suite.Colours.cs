using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Vertex colours: kept by a bake, and merged with the rest.</content>
public partial class Suite
{
    // Twelve blocks in one wall, each with a mesh of its own, whose points are coloured or not.
    static RuptureBuilding Blocks(Material look, bool coloured)
    {
        var made = new RuptureBuilding { Name = "Blocks" };
        for (int i = 0; i < 12; i++)
        {
            var arrays = new Godot.BoxMesh { Size = new Vector3(1f - (i * 0.002f), 1f, 0.4f) }.GetMeshArrays();
            int n = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
            if (coloured) arrays[(int)Mesh.ArrayType.Color] = Enumerable.Range(0, n).Select(k => Color.FromHsv(k * 0.37f % 1f, 0.7f, 1f)).ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            var block = new MeshInstance3D { Name = $"Block{i}", Mesh = mesh, MaterialOverride = look, Position = new Vector3((i % 4) - 1.5f, 0.5f + (i / 4), 0f) };
            block.AddChild(new RuptureElement { Pieces = 12 });
            made.AddChild(block);
        }

        return made;
    }

    static StandardMaterial3D Tinted() => new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true };

    /// <summary>A bake keeps the colours, and its file holds them in four bytes.</summary>
    [Test]
    public static void ABakeKeepsVertexColours()
    {
        var coloured = Bake(Blocks(Tinted(), true));
        var baked = coloured.Read();
        Check(baked.shapes.All(s => s.pieceMesh.colors.Length == s.pieceMesh.vertices.Length), "each point of its pieces has one");
        Check(baked.shapes[0].pieceMesh.colors.Distinct().Count() > 5, "and not all the same");
        Check(baked.shapes[0].pieceMesh.colors.All(c => Mathf.Abs((c.r * 255f) - Mathf.Round(c.r * 255f)) < 1e-3f), "in bytes");
    }

    /// <summary>A building with vertex colours takes as few draws as one without.</summary>
    [Test]
    public async Task AColouredBuildingIsMerged()
    {
        Ground();
        var calls = new int[3];
        for (int turn = 0; turn < 3; turn++)
        {
            var wall = Blocks(turn == 0 ? new StandardMaterial3D() : Tinted(), turn > 0);
            wall.Set("merge_draws", turn < 2);
            Stand(wall);
            await Steps(5);
            wall.Live.Collapse(0.2f, 1f);
            await Steps(40);
            calls[turn] = wall.Live.DrawCalls;
            wall.Free();
            await Steps(2);
        }

        Check(Mathf.Abs(calls[1] - calls[0]) <= 2, $"without colours {calls[0]} draws, with them {calls[1]}");
        Check(calls[2] > calls[1] * 5, $"piece by piece it is {calls[2]}");
    }

    /// <summary>The check says how many parts cannot be merged and why, and leaves what is see-through alone.</summary>
    [Test]
    public static void CheckSaysWhatCannotBeMerged()
    {
        var own = Blocks(new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial;" } }, false);
        var clear = Blocks(new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha }, false);
        clear.Name = "Clear";
        clear.Position = new Vector3(20f, 0f, 0f);
        own.BakeParts();
        clear.BakeParts();
        var root = Level(own, clear);
        Finds(root, own, false, "12 of its 12 parts are drawn one by one although Merge Draws is on");
        Check(!RuptureChecker.Check(root).Any(f => f.About == clear), "see-through is no fault");
        Check(UnmergedParts.Of(clear.Structure.Read()).Describe().Contains("see-through"), "but it is said");
        own.Set("merge_draws", false);
        Check(!RuptureChecker.Check(root).Any(f => f.Message.Contains("Merge Draws")), "it was not asked for");
        root.Free();
    }
}
