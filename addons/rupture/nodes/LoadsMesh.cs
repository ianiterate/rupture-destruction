using System.Collections.Generic;
using Godot;
using Rupture.Baked;
using Rupture.Editor;

namespace Rupture;

/// <summary>Makes one mesh that covers the parts of a building in the colours of what they carry.</summary>
sealed class LoadsMesh
{
    const float Hair = 0.01f, Clear = 0.02f;     // how far before its surface a part's colour lies, and that of one taken away, m

    static readonly int[] faces = { 0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3 };
    static readonly int[] edges = { 0, 1, 1, 3, 3, 2, 2, 0, 4, 5, 5, 7, 7, 6, 6, 4, 0, 4, 1, 5, 2, 6, 3, 7 };

    static readonly Color spent = new(1f, 0.15f, 0.05f, 0.8f), strong = new(1f, 0.85f, 0.3f, 0.2f);

    readonly Sheet covers = new(), lines = new();

    sealed class Sheet
    {
        internal readonly List<Vector3> points = new();
        internal readonly List<Color> tints = new();
        internal readonly List<int> corners = new();
    }

    /// <summary>Covers every part that stands. Null: none does.</summary>
    /// <param name="of">The building that carries.</param>
    internal static ArrayMesh Of(BakedBuilding of)
    {
        var making = new LoadsMesh();
        making.Cover(of);
        return making.Made();
    }

    /// <summary>The same, and shows what was taken away and what falls without it.</summary>
    /// <param name="trial">What was tried.</param>
    internal static ArrayMesh Of(LoadTrial trial)
    {
        var making = new LoadsMesh();
        making.Cover(trial.Copy);
        foreach (int m in trial.Gone) making.Outlined(trial.Copy, m, LoadColour.Taken, UnityEngine.Color.white);
        foreach (int m in trial.Falls) making.Outlined(trial.Copy, m, LoadColour.Falling, LoadColour.Over);
        return making.Made();
    }

    /// <summary>Covers the parts that are in a heat, by what it leaves of their strength: yellow most of it, red none.</summary>
    /// <param name="of">The building.</param>
    /// <param name="left">For each element in the heat, the share it has left.</param>
    internal static ArrayMesh Of(BakedBuilding of, Dictionary<int, float> left)
    {
        var making = new LoadsMesh();
        foreach (var (m, strength) in left) Box(making.covers, of.structure.elements[m].bounds, Clear, spent.Lerp(strong, strength), faces);
        return making.Made();
    }

    /// <summary>Covers every part in the colour of what fields do to it.</summary>
    /// <param name="trial">What they do.</param>
    internal static ArrayMesh Of(FieldTrial trial)
    {
        var making = new LoadsMesh();
        var elements = trial.Copy.structure.elements;
        foreach (int m in trial.BreakingLast) Box(making.covers, elements[m].bounds, Hair, LoadColour.Of(trial.ShareOf(m), trial.Copy.safety).G, faces);
        return making.Made();
    }

    void Cover(BakedBuilding of)
    {
        for (int m = 0; m < of.structure.elements.Length; m++)
        {
            if (!of.strainer.TryStrainOf(m, out float carries)) continue;
            var tint = LoadColour.Of(carries, of.safety).G;
            if (of.pieces.InPieces(m)) Pieces(of, m, tint);
            else Box(covers, of.structure.elements[m].bounds, Hair, tint, faces);
        }
    }

    void Outlined(BakedBuilding of, int m, UnityEngine.Color inside, UnityEngine.Color edge)
    {
        var bounds = of.structure.elements[m].bounds;
        Box(covers, bounds, Clear, inside.G, faces);
        Box(lines, bounds, Clear, edge.G, edges);
    }

    // (Bit 0 of a corner's number: its x is the far one; bit 1: its y; bit 2: its z.)
    static void Box(Sheet on, UnityEngine.Bounds bounds, float wider, Color tint, int[] corners)
    {
        int first = on.points.Count;
        var half = bounds.extents + UnityEngine.Vector3.one * wider;
        for (int i = 0; i < 8; i++)
        {
            on.points.Add((bounds.center + new UnityEngine.Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z)).G);
            on.tints.Add(tint);
        }

        foreach (int c in corners) on.corners.Add(first + c);
    }

    // Of what stands in pieces only those that still do: where the middle of a column is gone there is no column.
    void Pieces(BakedBuilding of, int m, Color tint)
    {
        var element = of.structure.elements[m];
        var shape = of.structure.shapes[element.shape];
        UnityEngine.Vector3[] at = shape.pieceMesh.vertices, side = shape.pieceMesh.normals;
        for (int k = 0; k < shape.pieces.Length; k++)
        {
            if (!of.pieces.StandsYet(element.firstPiece + k)) continue;
            Part(shape.pieces[k].subMeshSurface);
            Part(shape.pieces[k].subMeshInside);
        }

        // (Turned round: Godot's front is the other side.)
        void Part(int sub)
        {
            if (sub < 0) return;
            var corners = shape.pieceMesh.GetTriangles(sub);
            for (int i = 0; i < corners.Length; i += 3) { Corner(corners[i]); Corner(corners[i + 2]); Corner(corners[i + 1]); }
        }

        void Corner(int c)
        {
            covers.corners.Add(covers.points.Count);
            covers.points.Add(element.toStructure.MultiplyPoint3x4(at[c] + side[c] * Hair).G);
            covers.tints.Add(tint);
        }
    }

    ArrayMesh Made()
    {
        if (covers.points.Count == 0) return null;
        var mesh = new ArrayMesh();
        Add(mesh, covers, Mesh.PrimitiveType.Triangles);
        if (lines.points.Count > 0) Add(mesh, lines, Mesh.PrimitiveType.Lines);
        return mesh;
    }

    static void Add(ArrayMesh to, Sheet sheet, Mesh.PrimitiveType kind)
    {
        using var held = new UnityEngine.Still<Godot.Collections.Array>(new());
        var arrays = held.It;
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = sheet.points.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = sheet.tints.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = sheet.corners.ToArray();
        to.AddSurfaceFromArrays(kind, arrays);
    }
}
