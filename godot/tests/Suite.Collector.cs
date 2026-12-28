using System;
using System.Threading;
using Godot;
using Rupture.Samples;

namespace Rupture.Tests;

/// <content>The garbage collector, which may come at any moment.</content>
public partial class Suite
{
    /// <summary>A mesh that is written in C# is still there once its node has it, however busy the collector is.</summary>
    [Test]
    public static void MeshesOutliveTheCollector()
    {
        bool runs = true;
        var sweeper = new Thread(() =>
        {
#pragma warning disable S1215 // On purpose: this is what is tested.
            while (Volatile.Read(ref runs)) { GC.Collect(0); Thread.Sleep(0); }
#pragma warning restore S1215
        });
        sweeper.Start();
        int lost = 0;
        for (int i = 0; i < 10000; i++)
        {
            var made = RuptureSamples.Drawn("Box", Vector3.Zero, new RealBox { Size = Vector3.One });
            if (made.Mesh is not RealBox || made.Mesh.GetSurfaceCount() != 1) lost++;
            made.Free();
        }

        Volatile.Write(ref runs, false);
        sweeper.Join();
        Check(lost == 0, $"{lost} were lost");
    }
}
