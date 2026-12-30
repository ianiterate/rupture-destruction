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
}
