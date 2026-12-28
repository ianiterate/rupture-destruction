using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <summary>Marks a test: a method of <see cref="Suite"/> that takes nothing and returns nothing or a Task.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class TestAttribute : Attribute { }

/// <summary>
/// Runs every test, one after another, each in an empty scene, and quits with the number that failed. Without a window:
/// tools/godot-tests.sh. After "--": part of a name, to run only those.
/// </summary>
public partial class Runner : Node3D
{
    /// <inheritdoc />
    public override void _Ready() => _ = Run(OS.GetCmdlineUserArgs());

    async Task Run(string[] only)
    {
        int failed = 0, ran = 0;
        var all = new List<MethodInfo>();
        foreach (var m in typeof(Suite).GetMethods()) if (m.GetCustomAttribute<TestAttribute>() != null) all.Add(m);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        foreach (var test in all)
        {
            if (only.Length > 0 && !Array.Exists(only, name => test.Name.Contains(name, StringComparison.OrdinalIgnoreCase))) continue;
            ran++;
            // (Each in a world of its own: a physics engine that has seen other tests before lets the same fall go another way.)
            RuptureLoop.Instance?.Free();
            GetViewport().World3D = new World3D();
            var clock = Stopwatch.StartNew();
            var suite = new Suite { Name = test.Name };
            AddChild(suite);
            try
            {
                if (test.Invoke(suite, null) is Task task) await task;
                GD.Print($"  ok    {test.Name} ({clock.ElapsedMilliseconds} ms)");
            }
            catch (Exception e)
            {
                failed++;
                if (e is TargetInvocationException { InnerException: { } inner }) e = inner;
                GD.Print($"  FAILS {test.Name}: {(e is UnmetException ? e.Message : e.ToString())}");
            }
            suite.Free();
            RuptureBuilding.RestoreAll();
            RuptureObject.RestoreAll();
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
        if (Directory.Exists(Suite.OwnFolder)) Directory.Delete(Suite.OwnFolder, true);
        GD.Print($"{ran - failed} of {ran} tests pass");
        GetTree().Quit(failed);
    }
}
