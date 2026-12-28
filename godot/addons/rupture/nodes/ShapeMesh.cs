using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <summary>The meshes of tools that have a shape: read as the shared code wants them, and drawn as lines in the editor.</summary>
static class ShapeMesh
{
    const float Flat = 0.999f;      // two faces that turn less than this against each other have no edge between them
    const float Grid = 1e4f;        // points closer than a tenth of a millimetre are one

    static Godot.BoxMesh cube;

    /// <summary>A cube of one metre.</summary>
    internal static Mesh Cube => cube ??= new Godot.BoxMesh();

    /// <summary>A mesh, placed.</summary>
    internal static UnityEngine.Mesh Read(Mesh from, Transform3D place)
    {
        var mesh = UnityEngine.MeshReader.Read(from, "Shape");
        mesh.vertices = System.Array.ConvertAll(mesh.vertices, p => UnityEngine.Vector3.From(place * p.G));
        mesh.normals = System.Array.ConvertAll(mesh.normals, n => UnityEngine.Vector3.From((place.Basis * n.G).Normalized()));
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>The edges of a mesh where its faces meet at an angle: those of a box without its diagonals.</summary>
    internal static void Edges(Mesh from, Transform3D place, ToolOutline into)
    {
        var faces = new Dictionary<(Vector3I, Vector3I), Vector3>();
        var points = from.GetFaces();
        for (int i = 0; i + 2 < points.Length; i += 3)
        {
            var side = (points[i + 1] - points[i]).Cross(points[i + 2] - points[i]).Normalized();
            for (int k = 0; k < 3; k++) Edge(points[i + k], points[i + (k + 1) % 3], side);
        }

        void Edge(Vector3 a, Vector3 b, Vector3 side)
        {
            var key = ((Vector3I)(a * Grid).Round(), (Vector3I)(b * Grid).Round());
            // (The face beside it goes along the same edge the other way.)
            if (!faces.Remove((key.Item2, key.Item1), out var other)) { faces[key] = side; return; }
            if (other.Dot(side) < Flat) into.Line(place * a, place * b);
        }
    }
}
