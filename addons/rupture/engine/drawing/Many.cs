using System;
using System.Collections.Generic;
using Godot;
using RS = Godot.RenderingServer;

namespace UnityEngine;

/// <summary>Many of one mesh in one draw. Its places are sent only when they changed.</summary>
sealed class Many
{
    static readonly Aabb Everywhere = new(new Godot.Vector3(-500, -100, -500), new Godot.Vector3(1000, 400, 1000));
    internal static readonly HashSet<Many> all = new();
    static readonly System.Collections.Concurrent.ConcurrentQueue<Many> dropped = new();
    readonly Rid multi = RS.MultimeshCreate(), shown;
    internal readonly ArrayMesh mesh;       // (held: the drawing goes on for as long as this is there)
    readonly bool tinted;           // each has a colour of its own
    readonly int each;              // numbers for one: its place, and its colour
    float[] places;
    int room, visible = -1;

    /// <summary>How many there are.</summary>
    internal int Count { get; private set; }

    /// <summary>How many are on screen: what was sent last.</summary>
    internal int Shown => Math.Max(visible, 0);

    /// <summary>Whether it does without the light that comes back.</summary>
    internal bool IsPlain { get; private set; }

    internal Many(ArrayMesh mesh, Material material, bool shadow, bool tinted = false)
    {
        this.tinted = tinted;
        each = tinted ? 16 : 12;
        places = new float[each * 16];
        all.Add(this);
        this.mesh = mesh;
        RS.MultimeshSetMesh(multi, mesh.GetRid());
        shown = Stage.Show(multi);
        RS.InstanceGeometrySetMaterialOverride(shown, material.look.GetRid());
        RS.InstanceGeometrySetCastShadowsSetting(shown, shadow ? RS.ShadowCastingSetting.On : RS.ShadowCastingSetting.Off);
        RS.InstanceSetCustomAabb(shown, Everywhere);
    }

    /// <summary>Leaves the light that comes back from what stands around out of it: that is worked out for each pixel, and hundreds of soft ones lie over each other.</summary>
    internal void Plain()
    {
        IsPlain = true;
        RS.InstanceGeometrySetFlag(shown, RS.InstanceFlags.UseBakedLight, false);
        RS.InstanceGeometrySetFlag(shown, RS.InstanceFlags.UseDynamicGI, false);
    }

    internal void Clear() => Count = 0;

    internal void Add(Matrix4x4 m, Color colour)
    {
        Add(m);
        var p = places.AsSpan((Count - 1) * each + 12, 4);
        p[0] = colour.r; p[1] = colour.g; p[2] = colour.b; p[3] = colour.a;
    }

    internal void Add(Matrix4x4 m)
    {
        int i = Count++ * each;
        if (i + each > places.Length) Array.Resize(ref places, places.Length * 2);
        var p = places.AsSpan(i, 12);
        p[0] = m.m00; p[1] = m.m01; p[2] = m.m02; p[3] = m.m03;
        p[4] = m.m10; p[5] = m.m11; p[6] = m.m12; p[7] = m.m13;
        p[8] = m.m20; p[9] = m.m21; p[10] = m.m22; p[11] = m.m23;
    }

    internal void Send()
    {
        if (Count > 0)
        {
            if (room * each != places.Length) MakeRoom();
            RS.MultimeshSetBuffer(multi, places);
        }
        if (visible == Count) return;
        visible = Count;
        RS.MultimeshSetVisibleInstances(multi, visible);
        RS.InstanceSetVisible(shown, visible > 0);
    }

    void MakeRoom()
    {
        room = places.Length / each;
        RS.MultimeshAllocateData(multi, room, RS.MultimeshTransformFormat.Transform3D, tinted);
        RS.MultimeshSetCustomAabb(multi, Everywhere);
        visible = -1;
    }

    internal void Free()
    {
        if (!all.Remove(this)) return;
        Stage.Free(shown);
        RS.FreeRid(multi);
    }

    /// <summary>What drew with it is gone: it goes with the next frame. (May be called from any thread.)</summary>
    internal void Drop() => dropped.Enqueue(this);

    internal static void FreeDropped() { while (dropped.TryDequeue(out var one)) one.Free(); }

    internal static void FreeAll() { foreach (var one in new List<Many>(all)) one.Free(); }
}
