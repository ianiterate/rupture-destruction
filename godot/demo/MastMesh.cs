using System;
using System.Collections.Generic;
using Godot;

namespace Rupture.Demo;

/// <summary>Makes the mast of the Animated scene: a round stone post of five metres that a chain of five bones bends.</summary>
static class MastMesh
{
    const int Bones = 5, Rings = 30, Around = 24;
    const float High = 5f, Foot = 0.42f, Top = 0.3f;        // m

    /// <summary>The bones, swaying, with the mast on them.</summary>
    internal static DemoSway Swaying()
    {
        var bones = new DemoSway { Name = "Mast" };
        for (int i = 0; i < Bones; i++)
        {
            bones.AddBone($"Bone{i}");
            if (i > 0) bones.SetBoneParent(i, i - 1);
            bones.SetBoneRest(i, new Transform3D(Basis.Identity, i > 0 ? Vector3.Up : Vector3.Zero));
        }

        bones.ResetBonePoses();
        bones.AddChild(new MeshInstance3D { Name = "Post", Mesh = Make(), Skeleton = new NodePath(".."), Skin = bones.CreateSkinFromRestTransforms() });
        return bones;
    }

    static ArrayMesh Make()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetMaterial(Samples.RuptureSamples.Look("stone"));
        for (int ring = 0; ring <= Rings; ring++) Ring(tool, High * ring / Rings);
        Lid(tool, 0f, Vector3.Down);
        Lid(tool, High, Vector3.Up);
        foreach (int corner in Corners()) tool.AddIndex(corner);
        tool.GenerateTangents();
        return tool.Commit();
    }

    static float Wide(float y) => Mathf.Lerp(Foot, Top, y / High);

    static void Ring(SurfaceTool tool, float y)
    {
        for (int i = 0; i <= Around; i++)
        {
            var way = Way(i);
            Point(tool, way * Wide(y) + Vector3.Up * y, way, new Vector2(i * MathF.Tau * Foot / Around, -y));
        }
    }

    static void Lid(SurfaceTool tool, float y, Vector3 side)
    {
        for (int i = 0; i < Around; i++) { var at = Way(i) * Wide(y); Point(tool, at + Vector3.Up * y, side, new Vector2(at.X, at.Z)); }
    }

    static Vector3 Way(int i)
    {
        var (sin, cos) = MathF.SinCos(i % Around * MathF.Tau / Around);
        return new Vector3(sin, 0f, cos);
    }

    // A point goes with the bones above and below it: half way up a bone's metre with that one alone.
    static void Point(SurfaceTool tool, Vector3 at, Vector3 side, Vector2 uv)
    {
        float along = Math.Clamp(at.Y - 0.5f, 0f, Bones - 1f);
        int low = Math.Min((int)along, Bones - 2);
        tool.SetNormal(side);
        tool.SetUV(uv);
        tool.SetBones(new[] { low, low + 1, 0, 0 });
        tool.SetWeights(new[] { low + 1 - along, along - low, 0f, 0f });
        tool.AddVertex(at);
    }

    static IEnumerable<int> Corners()
    {
        const int Row = Around + 1;
        for (int ring = 0; ring < Rings; ring++)
            for (int i = 0; i < Around; i++)
            {
                int a = ring * Row + i;
                foreach (int corner in new[] { a, a + Row, a + 1, a + 1, a + Row, a + Row + 1 }) yield return corner;
            }

        int foot = (Rings + 1) * Row, top = foot + Around;
        for (int i = 1; i < Around - 1; i++)
        {
            foreach (int corner in new[] { foot, foot + i, foot + i + 1, top, top + i + 1, top + i }) yield return corner;
        }
    }
}
