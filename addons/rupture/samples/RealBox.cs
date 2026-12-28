using System;
using Godot;

namespace Rupture.Samples;

/// <summary>
/// A box whose texture keeps its real size: one unit of its texture coordinates is a metre (the material's UV1 scale says how many
/// metres its picture shows), and it goes on from one box to the next where both say where they are.
/// </summary>
[Tool]
[GlobalClass]
public partial class RealBox : PrimitiveMesh
{
    Vector3 size = Vector3.One, from;

    /// <summary>How large it is, m.</summary>
    [Export] public Vector3 Size { get => size; set { size = value; RequestUpdate(); } }

    /// <summary>Where its middle is in the wall it is part of, m: so that the courses of its bricks go on from its neighbour's.</summary>
    [Export] public Vector3 From { get => from; set { from = value; RequestUpdate(); } }

    /// <inheritdoc />
    public override Godot.Collections.Array _CreateMeshArray()
    {
        var start = Start();
        var p = new Vector3[24]; var n = new Vector3[24]; var u = new Vector2[24]; var t = new float[96]; var idx = new int[36];
        for (int face = 0; face < 6; face++)
        {
            int axis = face / 2;
            float side = face % 2 * 2f - 1f;
            var way = new Vector3 { [axis] = side };
            // (Across and up as one sees it from outside.)
            var up = axis == 1 ? new Vector3(0f, 0f, -side) : Vector3.Up;
            var across = up.Cross(way);
            for (int c = 0; c < 4; c++)
            {
                int i = face * 4 + c;
                var at = (way + across * (c is 1 or 2 ? 1f : -1f) + up * (c > 1 ? 1f : -1f)) * size * 0.5f;
                p[i] = at; n[i] = way;
                u[i] = new Vector2((at + start).Dot(across), -(at + start).Dot(up));
                t[i * 4] = across.X; t[i * 4 + 1] = across.Y; t[i * 4 + 2] = across.Z; t[i * 4 + 3] = 1f;
            }
            int k = face * 6, b = face * 4;
            idx[k] = b; idx[k + 1] = b + 2; idx[k + 2] = b + 1; idx[k + 3] = b; idx[k + 4] = b + 3; idx[k + 5] = b + 2;
        }
        var all = new Godot.Collections.Array();
        all.Resize((int)Mesh.ArrayType.Max);
        all[(int)Mesh.ArrayType.Vertex] = p; all[(int)Mesh.ArrayType.Normal] = n; all[(int)Mesh.ArrayType.TexUV] = u;
        all[(int)Mesh.ArrayType.Tangent] = t; all[(int)Mesh.ArrayType.Index] = idx;
        return all;
    }

    // Where its texture starts: From, less every whole picture that lies before it. (Boxes that look alike are then alike, and a building shares what it cuts of them.)
    Vector3 Start()
    {
        if (Material is not BaseMaterial3D { Uv1Triplanar: false } look || Math.Abs(look.Uv1Scale.X - look.Uv1Scale.Y) > 1e-4f || look.Uv1Scale.X <= 0f) return from;
        float picture = MathF.Round(1f / look.Uv1Scale.X, 3);      // m
        return new Vector3(Within(from.X), Within(from.Y), Within(from.Z));

        float Within(float at)
        {
            float rest = MathF.Round(Mathf.PosMod(at, picture), 3);
            return rest < picture ? rest : 0f;
        }
    }
}
