#if TOOLS
using Godot;
using Rupture.Baked;

namespace Rupture.EditorSide;

/// <summary>Makes one mesh of all pieces of a bake, pulled apart upwards and outwards, each in a colour of its own.</summary>
sealed class ApartMesh
{
    readonly BakedStructure baked;
    readonly float share;
    readonly Dice dice = new(7u);
    readonly PaintedMesh mesh = new();

    ApartMesh(BakedStructure baked, float share)
    {
        this.baked = baked;
        this.share = share;
    }

    internal static ArrayMesh Of(BakedStructure baked, float share)
    {
        var making = new ApartMesh(baked, share);
        foreach (var element in baked.elements) making.Add(element);
        return making.mesh.Made();
    }

    void Add(BakedElement element)
    {
        var shape = baked.shapes[element.shape];
        if (!shape.pieceMesh) return;
        // (Upwards and outwards, never into the ground.)
        var foot = baked.bounds.center;
        foot.y = baked.bounds.min.y;
        var away = (element.bounds.center - foot) * share;
        int number = 0;
        foreach (var piece in shape.pieces)
        {
            uint bits = dice.Bits();
            var tint = Color.FromHsv((bits & 0xFFFF) / 65535f, 0.35f, 0.75f + (bits >> 24) / 1100f);
            var place = UnityEngine.Matrix4x4.Translate(away + element.toStructure.MultiplyVector(piece.centre - shape.bounds.center) * share) * element.toStructure;
            foreach (int sub in new[] { piece.subMeshSurface, piece.subMeshInside })
                if (sub >= 0) mesh.Add(shape.pieceMesh.vertices, shape.pieceMesh.normals, shape.pieceMesh.GetTriangles(sub), place, tint);
            if (element.decoration > 0) Add(baked.decorations[element.decoration - 1], number, place);
            number++;
        }
    }

    // The decoration on one piece, in the colours of its own materials.
    void Add(BakedDecoration on, int piece, UnityEngine.Matrix4x4 place)
    {
        for (int i = on.firstPart[piece]; i < on.firstPart[piece + 1]; i++)
        {
            var tint = baked.materials[on.partMaterials[i]].look is BaseMaterial3D look ? look.AlbedoColor : Colors.White;
            mesh.Add(on.mesh.vertices, on.mesh.normals, on.mesh.GetTriangles(on.materials.Length + i), place, tint);
        }
    }
}
#endif
