using System.Collections.Generic;
using UnityEngine;

namespace Rupture;

/// <summary>Visual debris: one draw for each material and shape, near with shadows and far without.</summary>
sealed class DebrisBatches : IDebrisDrawing
{
    readonly DebrisShapes shapes;
    readonly List<(Many near, Many far)> kinds = new();

    internal DebrisBatches(DebrisShapes shapes) => this.shapes = shapes;

    public bool Learn(Material material, DebrisShape shape)
    {
        var mesh = shapes.Of(shape).Of(0);
        kinds.Add((new Many(mesh, material, true), new Many(mesh, material, false)));
        return true;
    }

    public void Add(int kind, Matrix4x4 place, bool near) => (near ? kinds[kind].near : kinds[kind].far).Add(place);

    public void AddOneOfEach(Matrix4x4 place)
    {
        foreach (var (near, far) in kinds) { near.Add(place); far.Add(place); }
    }

    public int Draw(Vector3 eye)
    {
        int calls = 0;
        foreach (var (near, far) in kinds) calls += Send(near) + Send(far);
        return calls;
    }

    static int Send(Many some)
    {
        int calls = some.Count > 0 ? 1 : 0;
        some.Send();
        some.Clear();
        return calls;
    }

    public void Dispose()
    {
        foreach (var (near, far) in kinds) { near.Free(); far.Free(); }
        kinds.Clear();
    }
}
