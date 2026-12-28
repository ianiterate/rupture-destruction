using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace Rupture;

/// <content>The checks of the scene as a whole, and of what helps the rest.</content>
public static partial class RuptureChecker
{
    static void CheckScene(List<Node> all, List<RuptureFinding> found)
    {
        const string OneIsUsed = "Only one is used: remove the others.";
        OnlyOne<RuptureLimits>(all, found, OneIsUsed);
        OnlyOne<RuptureRepeat>(all, found, OneIsUsed);
        OnlyOne<RuptureBulletMarks>(all, found, OneIsUsed);
        OnlyOne<RuptureSounds>(all, found, "Every break is heard once for each: remove the others.");
        OnlyOne<RuptureDustCloud>(all, found, "Every break makes dust once for each: remove the others.");
        foreach (var one in all) if (one is RuptureFoundationBox box && !HoldsAnything(box, all)) found.Doubtful(box, $"{box.Name}: it holds nothing: no part of a building and no RuptureObject reaches into it.");
        if (!all.Exists(one => one is RuptureBuilding or RuptureObject)) return;
        CheckProject(found);
        CheckLoosePieces(all, found);
    }

    static void OnlyOne<T>(List<Node> all, List<RuptureFinding> found, string what)
        where T : Node
    {
        var ones = all.FindAll(one => one is T);
        if (ones.Count > 1) found.Doubtful(ones[1], $"There are {ones.Count} nodes of the kind {typeof(T).Name} in the scene. {what}");
    }

    static void CheckProject(List<RuptureFinding> found)
    {
        const int Fewest = 30;
        const string Engine3D = "physics/3d/physics_engine";
        if (Engine.PhysicsTicksPerSecond < Fewest)
            found.Doubtful(null, $"The physics takes {Engine.PhysicsTicksPerSecond} steps a second (Project Settings, Physics, Common). With so few, what is fast passes through what is thin, and rubble does not come to rest. 50 or more works well.");
        string engine = ProjectSettings.GetSetting(Engine3D).AsString();
        if (!engine.Contains("Jolt", System.StringComparison.Ordinal))
            found.Doubtful(null, $"The project's 3D physics engine is {engine}. Rupture is made for and measured with Jolt Physics (Project Settings, Physics, 3D).");
    }

    static void CheckLoosePieces(List<Node> all, List<RuptureFinding> found)
    {
        const int Many = 2000, Some = 50;
        int loose = 0;
        foreach (var one in all) if (one is RuptureObject broken && broken.Asks<BreakableObject>() is { pieceLife: <= 0f, pieces: >= Some } set) loose += set.pieces;
        if (loose > Many && !all.Exists(one => one is RuptureLimits limits && limits.Asks<RuptureManager>().maxLoosePieces > 0))
            found.Doubtful(null, string.Create(CultureInfo.InvariantCulture, $"The objects of this scene can leave about {loose} loose pieces that never go away. Give them a Piece Life, or put a RuptureLimits in the scene with Max Loose Pieces."));
    }

    static bool HoldsAnything(RuptureFoundationBox box, List<Node> all)
    {
        foreach (var one in all)
            if (one is MeshInstance3D { Mesh: not null } mesh && (Above<RuptureBuilding>(mesh) != null || Above<RuptureObject>(mesh) != null) && box.Reaches(mesh)) return true;
        return false;
    }
}
