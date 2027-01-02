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
            else if (one is RuptureFoundationBox wide) CheckReach(wide, all, found);
        if (!all.Exists(one => one is RuptureBuilding or RuptureObject)) return;
        CheckProject(found);
        CheckLoosePieces(all, found);
        CheckPiecesAhead(all, found);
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

    // (A few objects beyond the limit are soon made when others broke. It is said where a good part of them never fits.)
    static void CheckPiecesAhead(List<Node> all, List<RuptureFinding> found)
    {
        const int Some = 50;
        var limits = all.Find(one => one is RuptureLimits) as RuptureLimits;
        int most = limits?.Asks<RuptureManager>().piecesAhead ?? RuptureManager.MostPiecesAhead, wanted = 0;
        foreach (var one in all) if (one is RuptureObject broken && broken.Asks<BreakableObject>() is { cutAhead: true, holdTogether: true } set && PiecesOf(broken, set, all) is >= Some and var its) wanted += its;
        if (most > 0 && wanted > most)
            found.Doubtful(limits, string.Create(CultureInfo.InvariantCulture, $"The objects of this scene that hold together have about {wanted} pieces, and only {most} are made before something strikes them. The first blow on one of the others has to make its pieces, which can be seen as a hitch. Raise Pieces Ahead on a RuptureLimits, or give them fewer pieces."));
    }

    // (A wall of brick has a piece for each brick, whatever Pieces says.)
    static int PiecesOf(RuptureObject one, BreakableObject set, List<Node> all)
    {
        if (one.PatternInUse.pattern != FracturePattern.Bricks || all.Find(part => part is MeshInstance3D { Mesh: not null } && Above<RuptureObject>(part) == one) is not MeshInstance3D mesh) return set.pieces;
        var size = mesh.Mesh.GetAabb().Size * (mesh.IsInsideTree() ? mesh.GlobalBasis : mesh.Basis).Scale.Abs();
        return CutPattern.BricksIn(one.Bricks?.Layout(), new UnityEngine.Bounds(UnityEngine.Vector3.zero, UnityEngine.Vector3.From(size)));
    }

    // It holds all it reaches into, which is seldom meant: one for the hinges of a door also holds bricks of the wall.
    static void CheckReach(RuptureFoundationBox box, List<Node> all, List<RuptureFinding> found)
    {
        var held = new List<string>();
        foreach (var one in all)
        {
            if (one is not RuptureObject broken || !broken.Asks<BreakableObject>().holdTogether) continue;
            if (all.Exists(part => part is MeshInstance3D { Mesh: not null } mesh && Above<RuptureObject>(mesh) == broken && box.Reaches(mesh, true))) held.Add(broken.Name);
        }

        if (held.Count > 1)
            found.Doubtful(box, $"{box.Name}: it reaches into {held.Count} objects: {string.Join(", ", held)}. In each of them it holds the pieces that lie in it for good, and the object no longer stands on its base. If it is meant for one of them, keep it out of the others.");
    }

    static bool HoldsAnything(RuptureFoundationBox box, List<Node> all)
    {
        foreach (var one in all)
            if (one is MeshInstance3D { Mesh: not null } mesh && (Above<RuptureBuilding>(mesh) != null || Above<RuptureObject>(mesh) != null) && box.Reaches(mesh)) return true;
        return false;
    }
}
