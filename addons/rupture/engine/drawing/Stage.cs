using System.Collections.Generic;
using Godot;
using RS = Godot.RenderingServer;

namespace UnityEngine;

/// <summary>Where all of this is drawn and heard, and who looks at it.</summary>
static class Stage
{
    static readonly HashSet<Rid> shown = new();
    static Rid scenario;

    /// <summary>The world it is all drawn in. In another one it goes on as it was.</summary>
    internal static Rid Scenario
    {
        get
        {
            return scenario;
        }

        set
        {
            if (scenario == value) return;
            scenario = value;
            foreach (var one in shown) RS.InstanceSetScenario(one, value);
        }
    }

    /// <summary>Draws something from here on.</summary>
    internal static Rid Show(Rid what)
    {
        var one = RS.InstanceCreate2(what, scenario);
        shown.Add(one);
        return one;
    }

    /// <summary>Does so no longer.</summary>
    internal static void Free(Rid one)
    {
        if (shown.Remove(one)) RS.FreeRid(one);
    }

    internal static Camera3D Eye { get; set; }

    /// <summary>What nodes of ours hang under: one that makes a sound.</summary>
    internal static Node Nodes { get; set; }
}
