using System;
using System.Collections.Generic;

namespace UnityEngine;

/// <summary>Calls what the engine would call of every script there is, in its order.</summary>
static class Loop
{
    internal static readonly List<MonoBehaviour> all = new();
    static readonly List<MonoBehaviour> now = new();

    /// <summary>Whether what is made now waits with waking, because it is still being given its settings.</summary>
    internal static bool Holding { get; private set; }

    /// <summary>What is made from now on wakes when it is let go.</summary>
    internal static void Hold() => Holding = true;

    /// <summary>What was made while it was holding wakes now.</summary>
    internal static void Release()
    {
        Holding = false;
        foreach (var script in all.ToArray()) script.OnShown();
    }

    /// <summary>What is new since the last time begins, before its first step.</summary>
    internal static void Begin()
    {
        now.Clear();
        foreach (var script in all) if (!script.begun) now.Add(script);
        now.Sort(InOrder);
        foreach (var script in now)
        {
            if (!script || !script.isActiveAndEnabled) continue;
            script.begun = true;
            script.calls.start?.Invoke(script);
        }
    }

    /// <summary>One of the calls, for every script that has it.</summary>
    internal static void Each(Func<ScriptCalls, Action<MonoBehaviour>> which)
    {
        now.Clear();
        foreach (var script in all) if (which(script.calls) != null) now.Add(script);
        now.Sort(InOrder);
        foreach (var script in now) if (script && script.isActiveAndEnabled) which(script.calls)(script);
    }

    /// <summary>The physics has made its step: what waited for that goes on.</summary>
    internal static void Stepped()
    {
        now.Clear();
        foreach (var script in all) if (script.WaitsForStep) now.Add(script);
        foreach (var script in now) if (script) script.GoOn(true);
    }

    /// <summary>What is spread over frames goes on, between the updates and the late ones.</summary>
    internal static void GoOn()
    {
        now.Clear();
        now.AddRange(all);
        foreach (var script in now) if (script) script.GoOn(false);
    }

    static int InOrder(MonoBehaviour a, MonoBehaviour b) => a.calls.order.CompareTo(b.calls.order);
}
