using System;
using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <summary>
/// Looks through a scene for what will not break as it is meant to: a building that was never baked or baked before its parts moved, a part nothing
/// holds up, an object without a mesh, a striker that is under no body, and so on. The Rupture Check dock lists what it finds, and each node shows
/// what is about itself as Godot's own warning sign. A game's tests can call it too.
/// </summary>
public static partial class RuptureChecker
{
    /// <summary>Checks everything in a scene.</summary>
    /// <param name="root">The scene's root. It need not be in play, and nothing of it is changed.</param>
    /// <returns>What was found, errors first.</returns>
    public static IReadOnlyList<RuptureFinding> Check(Node root)
    {
        var all = new List<Node>();
        Collect(root, all);
        var found = new List<RuptureFinding>();
        foreach (var one in all)
        {
            CheckOne(one, found);
            if (one is RuptureBuilding building) CheckStanding(building, found);
        }

        CheckAsked(all, found);
        CheckScene(all, found);
        // (Errors first, and otherwise in the order of the scene.)
        var sorted = found.FindAll(one => one.Error);
        sorted.AddRange(found.FindAll(one => !one.Error));
        return sorted;
    }

    /// <summary>What is wrong with one node by itself, as Godot shows it on that node.</summary>
    internal static string[] About(Node one)
    {
        var found = new List<RuptureFinding>();
        CheckOne(one, found);
        return found.ConvertAll(finding => finding.Message).ToArray();
    }

    static void Collect(Node one, List<Node> into)
    {
        into.Add(one);
        foreach (var child in one.GetChildren()) Collect(child, into);
    }

    static void CheckOne(Node one, List<RuptureFinding> found)
    {
        switch (one)
        {
            case RuptureBuilding building: CheckBuilding(building, found); break;
            case RuptureObject broken: CheckObject(broken, found); break;
            case RuptureLayers layers: CheckLayers(layers, found); break;
            case RuptureMeltable meltable: CheckMeltable(meltable, found); break;
            case RuptureDentable dentable: CheckDentable(dentable, found); break;
            case RuptureElement mark: CheckElement(mark, found); break;
            case RuptureDecoration worn: CheckDecoration(worn, found); break;
            case RuptureStriker striker: CheckStriker(striker, found); break;
            case RuptureZone zone: CheckZone(zone, found); break;
            case RuptureTool tool: CheckTool(tool, found); break;
        }
    }

    // It will not work as it is.
    static void Wrong(this List<RuptureFinding> found, Node about, string message, Action<IFixes> fix = null) => found.Add(new RuptureFinding(true, message, about, fix));

    // It works, but probably not as meant.
    static void Doubtful(this List<RuptureFinding> found, Node about, string message, Action<IFixes> fix = null) => found.Add(new RuptureFinding(false, message, about, fix));

    /// <summary>The first node of a kind above another.</summary>
    static T Above<T>(Node one)
        where T : Node
    {
        for (var up = one.GetParent(); up != null; up = up.GetParent()) if (up is T found) return found;
        return null;
    }

    internal static T Under<T>(Node one)
        where T : Node
    {
        foreach (var child in one.GetChildren()) if ((child as T ?? Under<T>(child)) is { } found) return found;
        return null;
    }
}
