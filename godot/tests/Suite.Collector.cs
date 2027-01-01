using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Rupture.Samples;

namespace Rupture.Tests;

/// <content>The garbage collector, which may come at any moment.</content>
public partial class Suite
{
    // Does something while the collector comes all the time.
    static void WhileItSweeps(Action work)
    {
        bool runs = true;
        var sweeper = new Thread(() =>
        {
#pragma warning disable S1215 // On purpose: this is what is tested.
            while (Volatile.Read(ref runs)) { GC.Collect(0); Thread.Sleep(0); }
#pragma warning restore S1215
        });
        sweeper.Start();
        work();
        Volatile.Write(ref runs, false);
        sweeper.Join();
    }

    /// <summary>A mesh that is written in C# is still there once its node has it, however busy the collector is.</summary>
    [Test]
    public static void MeshesOutliveTheCollector()
    {
        int lost = 0;
        WhileItSweeps(() =>
        {
            for (int i = 0; i < 10000; i++)
            {
                var made = RuptureSamples.Drawn("Box", Vector3.Zero, new RealBox { Size = Vector3.One });
                if (made.Mesh is not RealBox || made.Mesh.GetSurfaceCount() != 1) lost++;
                made.Free();
            }
        });
        Check(lost == 0, $"{lost} were lost");
    }

    /// <summary>A mesh that is filled again and again keeps its memory, and still says only what was put in it last.</summary>
    [Test]
    public static void AMeshThatIsFilledAgainSaysWhatIsInItNow()
    {
        var mesh = new UnityEngine.Mesh();
        mesh.MarkDynamic();
        foreach (int points in new[] { 300, 30, 3000 })
        {
            var at = Enumerable.Range(0, points).Select(i => new UnityEngine.Vector3(i, points, 0f)).ToList();
            var corners = Enumerable.Range(0, points).Reverse().ToList();
            mesh.Clear();
            mesh.SetVertices(at);
            mesh.SetNormals(at.Select(_ => UnityEngine.Vector3.up).ToList());
            mesh.SetTriangles(corners, 0);
            Check(mesh.vertexCount == points && mesh.vertices.SequenceEqual(at), $"{points} points: {mesh.vertexCount}");
            Check(mesh.normals.Length == points, $"as many normals: {mesh.normals.Length}");
            Check(mesh.GetTriangles(0).SequenceEqual(corners), "the corners in their order");
            var drawn = new ArrayMesh();
            UnityEngine.MeshMaker.Weld(drawn, new List<(UnityEngine.Mesh mesh, int sub, int bone)> { (mesh, 0, 0) });
            Check(drawn.SurfaceGetArrayLen(0) == points, $"and that is what is drawn: {drawn.SurfaceGetArrayLen(0)}");
        }

        UnityEngine.Object.Destroy(mesh);
    }

    /// <summary>What a mesh is made of on other threads is still there while Godot reads it. (When it is not, the whole run ends here.)</summary>
    [Test]
    public static void WhatMeshesAreMadeOfOutlivesTheCollector()
    {
        const int Points = 300;
        var piece = new UnityEngine.Mesh();
        piece.SetVertices(Enumerable.Range(0, Points).Select(i => new UnityEngine.Vector3(i % 7, i % 11, i % 13)).ToArray());
        piece.SetNormals(Enumerable.Repeat(UnityEngine.Vector3.up, Points).ToArray());
        piece.SetTriangles(Enumerable.Range(0, Points).ToArray(), 0);
        var parts = new List<(UnityEngine.Mesh mesh, int sub, int bone)> { (piece, 0, 0), (piece, 0, 1) };
        int whole = 0;
        WhileItSweeps(() =>
        {
            for (int round = 0; round < 20; round++)
            {
                // (Made and let go of by the game's own thread, as a break does it.)
                var made = Enumerable.Range(0, 2000).Select(_ => new ArrayMesh()).ToArray();
                foreach (var one in made) one.GetRid();
                Parallel.ForEach(made, one => UnityEngine.MeshMaker.Weld(one, parts));
                foreach (var one in made) { if (one.GetSurfaceCount() == 1) whole++; one.Dispose(); }
            }
        });
        Check(whole == 40000, $"{whole} of 40000 are whole");
    }

    // Other threads fill memory with ones all the time, while what is still used is moved about: how many of their ones became something else.
    static int Spoilt(Action work)
    {
        bool runs = true;
        int spoilt = 0;
        var fillers = Enumerable.Range(0, 4).Select(k => new Thread(() =>
        {
            var mine = new long[400][];
            while (Volatile.Read(ref runs))
            {
                for (int j = 0; j < mine.Length; j++)
                {
                    mine[j] = new long[6];
                    Array.Fill(mine[j], -1L);
                }

#pragma warning disable S1215 // On purpose: this is what is tested.
                if (k == 0) GC.Collect(0, GCCollectionMode.Forced, true, true);
#pragma warning restore S1215
                foreach (var one in mine) foreach (long n in one) if (n != -1L) Interlocked.Increment(ref spoilt);
                Thread.Sleep(0);
            }
        })).ToArray();
        foreach (var one in fillers) one.Start();
        work();
        Volatile.Write(ref runs, false);
        foreach (var one in fillers) one.Join();
        return spoilt;
    }

    /// <summary>What a shape touches is asked while memory is moved about all the time. (Where Godot writes to what has moved, the whole run ends here.)</summary>
    [Test]
    public async Task WhatAShapeTouchesOutlivesTheCollector()
    {
        using var box = new BoxShape3D { Size = Vector3.One * 3f };
        for (int i = 0; i < 12; i++)
        {
            var body = new StaticBody3D { Position = new Vector3(i * 0.1f, 500f, 0f) };
            body.AddChild(new CollisionShape3D { Shape = box });
            AddChild(body);
        }

        RuptureLoop.Need(this);
        await Steps(5);
        using var ask = new PhysicsShapeQueryParameters3D { Shape = box, Transform = new Transform3D(Basis.Identity, new Vector3(0f, 500f, 0f)) };
        const int Times = 20000;
        int right = 0;
        int spoilt = Spoilt(() => { for (int i = 0; i < Times; i++) if (UnityEngine.Touched.By(ask, 64).Count == 12) right++; });
        Check(right == Times, $"{right} of {Times} answers are whole");
        Check(spoilt == 0, $"{spoilt} numbers of others were written over");
    }

    /// <summary>
    /// A matter that is loaded, let go of and loaded again while .NET clears away all it can: each time it is whole. (Where Godot finds the C# half of it
    /// gone it says so as an error, or what is loaded is not ours any more.)
    /// </summary>
    [Test]
    public async Task AResourceOutlivesTheCollector()
    {
        // (One of its own: Rupture holds its own matters anyway.)
        const int Times = 20000;
        string path = System.IO.Path.Combine(OS.GetUserDataDir(), "collected.tres");
        var saved = new RuptureMatter();
        saved.Set("density", 1234f);
        Check(ResourceSaver.Save(saved, path) == Error.Ok, "it is saved");
        var wrong = new ErrorCount();
        OS.AddLogger(wrong);
        try
        {
            int right = 0;
            bool runs = true;
            // (Another thread, as .NET's own: it clears away at any moment.)
            var clearing = new Thread(() =>
            {
                while (Volatile.Read(ref runs))
                {
#pragma warning disable S1215 // On purpose: this is what is tested.
                    GC.Collect();
#pragma warning restore S1215
                    Thread.Yield();
                }
            });
            clearing.Start();
            for (int i = 0; i < Times; i++) if (IsWhole(path)) right++;
            Volatile.Write(ref runs, false);
            clearing.Join();
            await Steps(2);
            Check(right == Times, $"{right} of {Times} are whole");
            Check(wrong.All.Count == 0, $"{wrong.All.Count} errors: {string.Join("; ", wrong.All.Take(3))}");
        }
        finally { OS.RemoveLogger(wrong); }
    }

    // (On its own, so that nothing here still holds the last one.)
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static bool IsWhole(string path)
    {
        try { return ResourceLoader.Load(path) is RuptureMatter { Numbers.density: 1234f }; }
        catch (Exception e) when (e is InvalidOperationException or NullReferenceException or InvalidCastException or ObjectDisposedException) { return false; }
    }
}
