using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Decoration: drawn with the piece it sits on, and nothing else.</content>
public partial class Suite
{
    static readonly StandardMaterial3D pink = new() { AlbedoColor = new Color(1f, 0.5f, 0.6f) };

    // A wall on the ground, four by three metres, with or without twenty tiles and a line of icing on its face.
    static RuptureBuilding Tiled(bool decorated)
    {
        var made = new RuptureBuilding { Name = "Tiled" };
        Part(made, "Wall", new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.3f));
        made.GetChild(0).AddChild(new RuptureElement { Pieces = 24 });
        if (!decorated) return made;
        var tiles = new Node3D { Name = "Tiles" };
        tiles.AddChild(new RuptureDecoration());
        for (int i = 0; i < 20; i++)
            tiles.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(0.3f, 0.2f, 0.04f) }, Position = new Vector3(-1.6f + 0.8f * (i % 5), 0.6f + 0.6f * (i / 5), -0.17f), MaterialOverride = pink });
        made.AddChild(tiles);
        var icing = new MeshInstance3D { Name = "Icing", Mesh = new Godot.BoxMesh { Size = new Vector3(3.9f, 0.1f, 0.1f) }, Position = new Vector3(0f, 1.5f, 0.2f), MaterialOverride = pink };
        icing.AddChild(new RuptureDecoration());
        made.AddChild(icing);
        return made;
    }

    /// <summary>It is no part of the building, weighs nothing, and is all there: small things whole with one piece, long ones divided.</summary>
    [Test]
    public static void DecorationIsSharedOutAndWeighsNothing()
    {
        var bare = Bake(Tiled(false)).Read();
        var baked = Bake(Tiled(true));
        var tiled = baked.Read();
        Check(tiled.elements.Length == 1 && tiled.decorations.Length == 1 && tiled.elements[0].decoration == 1, $"one part, one decoration: {tiled.elements.Length}, {tiled.decorations.Length}");
        Check(Mathf.IsEqualApprox(tiled.totalMass, bare.totalMass) && tiled.pieceCount == bare.pieceCount, $"it weighs as much without: {bare.totalMass}, {tiled.totalMass}");
        var on = tiled.decorations[0];
        int with = 0, corners = 0;
        for (int k = 0; k < tiled.pieceCount; k++)
        {
            if (on.firstPart[k + 1] > on.firstPart[k]) with++;
            for (int i = on.firstPart[k]; i < on.firstPart[k + 1]; i++) corners += on.mesh.GetTriangles(on.materials.Length + i).Length;
        }

        Check(with > 5, $"many pieces have some: {with}");
        Check(corners > 21 * 36, $"nothing is lost, and the ends of what was divided are closed: {corners}");
        Check(on.mesh.GetTriangles(0).Length >= 21 * 36, "all of it is drawn while it is whole");
    }

    /// <summary>A decorated wall falls as a bare one does, and what falls takes its tiles along.</summary>
    [Test]
    public async Task DecorationFallsWithItsPieces()
    {
        Ground();
        var wall = Stand(Tiled(true));
        await Steps(5);
        Ball(new Vector3(0f, 1.6f, 5f), new Vector3(0f, 1f, -20f));
        await Steps(30);
        Check(wall.StandingShare < 0.97f, $"it has a hole: {wall.StandingShare}");
        int s = wall.Live.structure.materials.Length;
        int decorated = System.Array.FindIndex(wall.Live.structure.materials, m => m.look == pink);
        Check(decorated >= 0 && decorated < s, "its look came along");
        Check(wall.Restore(), "it can be put back");
    }

    /// <summary>Decoration under a single object breaks with it, and is no weight of it.</summary>
    [Test]
    public async Task ObjectTakesItsDecorationAlong()
    {
        Ground();
        var column = Column();
        column.Set("hold_together", false);
        var ring = new MeshInstance3D { Name = "Ring", Mesh = new TorusMesh { InnerRadius = 0.3f, OuterRadius = 0.36f }, Position = new Vector3(0f, 1.5f, 0f), MaterialOverride = pink };
        ring.AddChild(new RuptureDecoration());
        column.AddChild(ring);
        float bare = Enter(Column(), new Vector3(9f, 0f, 0f)).Mass;
        Enter(column, Vector3.Zero);
        Check(Mathf.IsEqualApprox(column.Mass, bare), $"it weighs nothing: {bare}, {column.Mass}");
        await UntilCut(column);
        column.Break(new Vector3(0f, 1.5f, 0.3f));
        await Steps(3);
        Check(ring.Layers == 0, "it is no longer drawn by itself");
        int pieces = 0;
        foreach (var body in Loose(column))
            foreach (var look in body.GetComponent<UnityEngine.MeshRenderer>()?.sharedMaterials ?? System.Array.Empty<UnityEngine.Material>())
                if (look && look.look == pink) { pieces++; break; }
        Check(pieces > 1, $"pieces took it along: {pieces}");
        column.Restore();
        Check(ring.Layers == 1, "and it is back on the column");
    }
}
