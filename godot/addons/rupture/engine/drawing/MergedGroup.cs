using System;
using Godot;
using UnityEngine;
using RS = Godot.RenderingServer;

namespace Rupture.Baked;

/// <summary>All parts that are drawn in one call: those in one material, with or without shadow.</summary>
sealed class MergedGroup
{
    /// <summary>Corners in a bunch (as in the shader). A part takes as many bunches as it needs.</summary>
    internal const int Bunch = 96;
    const int Each = 16;            // numbers for a bunch: its matrix, where its corners begin (the rest), how many, whether it is mirrored, where they begin (in blocks)
    const int Block = 2048;         // corners (as in the shader): the Compatibility renderer keeps these numbers in halves, and counts no further in them
    static readonly Lazy<ArrayMesh> Triangles = new(Make);
    float[] now = new float[Each * 64], sent = Array.Empty<float>();
    int count, visible = -1;
    bool changed;
    Rid multi, shown, material;
    Bounds round;

    /// <summary>How many corners there are in it.</summary>
    internal int Corners { get; private set; }

    /// <summary>How many draws it takes.</summary>
    internal int Calls => count > 0 ? 1 : 0;

    // (It has no shape: where the corners are, the shader looks up.)
    static ArrayMesh Make()
    {
        using var held = new Still<Godot.Collections.Array>(new());
        var arrays = held.It;
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = new Godot.Vector3[Bunch];
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>Empties it, for a new gathering.</summary>
    internal void Begin() => count = Corners = 0;

    internal void Add(MergedPart part, Matrix4x4 m)
    {
        UnityEngine.Vector3 x = new(m.m00, m.m10, m.m20), y = new(m.m01, m.m11, m.m21), z = new(m.m02, m.m12, m.m22);
        float mirrored = UnityEngine.Vector3.Dot(UnityEngine.Vector3.Cross(x, y), z) < 0f ? 1f : 0f;
        float reach = part.radius * MathF.Sqrt(MathF.Max(x.sqrMagnitude, MathF.Max(y.sqrMagnitude, z.sqrMagnitude)));
        var box = new Bounds(m.MultiplyPoint3x4(part.middle), UnityEngine.Vector3.one * (2f * reach));
        if (count == 0) round = box; else round.Encapsulate(box);
        Corners += part.indexCount;
        for (int done = 0; done < part.indexCount; done += Bunch)
        {
            int i = count++ * Each;
            if (i + Each > now.Length) Array.Resize(ref now, now.Length * 2);
            var p = now.AsSpan(i, Each);
            p[0] = m.m00; p[1] = m.m01; p[2] = m.m02; p[3] = m.m03;
            p[4] = m.m10; p[5] = m.m11; p[6] = m.m12; p[7] = m.m13;
            p[8] = m.m20; p[9] = m.m21; p[10] = m.m22; p[11] = m.m23;
            var (block, first) = Math.DivRem(part.first + done, Block);
            p[12] = first; p[13] = Math.Min(Bunch, part.indexCount - done); p[14] = mirrored; p[15] = block;
        }
    }

    /// <summary>All is gathered: looks whether it is what the graphics card has already.</summary>
    internal void End()
    {
        int used = count * Each;
        changed = count > 0 && (visible != count || sent.Length != now.Length || !now.AsSpan(0, used).SequenceEqual(sent.AsSpan(0, used)));
    }

    /// <summary>Hands it to the graphics card, if anything of it changed.</summary>
    internal void Draw(UnityEngine.Material look, MergedShapes pool, bool shadow)
    {
        if (changed) Send(look, pool, shadow);
        changed = false;
        if (visible == count || !multi.IsValid) return;
        visible = count;
        RS.MultimeshSetVisibleInstances(multi, count);
        RS.InstanceSetVisible(shown, count > 0);
    }

    void Send(UnityEngine.Material look, MergedShapes pool, bool shadow)
    {
        if (!multi.IsValid) Show(look, pool, shadow);
        if (sent.Length != now.Length)
        {
            sent = new float[now.Length];
            RS.MultimeshAllocateData(multi, now.Length / Each, RS.MultimeshTransformFormat.Transform3D, false, true);
            visible = -1;
        }

        RS.MultimeshSetBuffer(multi, now);
        RS.MultimeshSetCustomAabb(multi, new Aabb(round.min.G, round.size.G));
        now.AsSpan(0, count * Each).CopyTo(sent);
    }

    void Show(UnityEngine.Material look, MergedShapes pool, bool shadow)
    {
        multi = RS.MultimeshCreate();
        RS.MultimeshSetMesh(multi, Triangles.Value.GetRid());
        material = MergedLook.For(look, pool);
        shown = Stage.Show(multi);
        RS.InstanceGeometrySetMaterialOverride(shown, material);
        RS.InstanceGeometrySetCastShadowsSetting(shown, shadow ? RS.ShadowCastingSetting.On : RS.ShadowCastingSetting.Off);
    }

    internal void Free()
    {
        if (!multi.IsValid) return;
        Stage.Free(shown);
        RS.FreeRid(multi);
        RS.FreeRid(material);
    }
}
