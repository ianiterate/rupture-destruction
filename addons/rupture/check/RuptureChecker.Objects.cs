using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <content>The checks of single objects.</content>
public static partial class RuptureChecker
{
    static void CheckObject(RuptureObject one, List<RuptureFinding> found)
    {
        if (ObjectBody.Of(one) is not { } body)
        {
            found.Wrong(one, $"{one.Name}: it has no mesh, so there is nothing to break. Put a MeshInstance3D under it.");
            return;
        }

        var set = one.Asks<BreakableObject>();
        CheckShape(one, body, set, found);
        CheckCut(one, set, found);
        CheckSettings(one, body, set, found);
        if (Above<RuptureBuilding>(one) != null)
            found.Doubtful(one, $"{one.Name}: it is a RuptureObject inside a RuptureBuilding. The building bakes its meshes as parts of its own, and it also breaks by itself: take it out. (A RuptureElement says how a part of a building is cut.)");
    }

    static void CheckShape(RuptureObject one, ObjectBody body, BreakableObject set, List<RuptureFinding> found)
    {
        foreach (var mesh in body.Meshes)
        {
            if (Mathf.Abs(ObjectBody.Seen(mesh, one).Basis.Determinant() * one.Basis.Determinant()) < 1e-9f)
                found.Wrong(one, $"{one.Name}: the scale of {mesh.Name} is zero along an axis, so it has no volume to break.");
            else if (!set.closeHoles && MeshSlicer.HasHoles(MeshSlicer.FromMesh(UnityEngine.MeshReader.Read(mesh.Mesh, mesh.Name))))
                found.Doubtful(one, $"{one.Name}: {mesh.Name} is open (it has holes or is a sheet) and Close Holes is off, so its pieces are hollow or it cannot be cut. Turn Close Holes on.", fixes => fixes.Set(one, Settings.NameOf(nameof(BreakableObject.closeHoles)), true));
        }
    }

    static void CheckCut(RuptureObject one, BreakableObject set, List<RuptureFinding> found)
    {
        const int Many = 300;
        if (one.SavedCut != null)
        {
            if (!one.IsCutUpToDate()) found.Doubtful(one, $"{one.Name}: its saved cut was made before its mesh, its scale or a setting changed, so it is cut again in play. Press Save Cut.", fixes => fixes.SaveCut(one));
        }
        else if (set.pieces > Many && one.BrokenVersions.Count == 0)
        {
            string when = set.cutAhead ? "" : ", at the first blow";
            found.Doubtful(one, $"{one.Name}: {set.pieces} pieces are cut while the game runs{when}, which takes a moment in the background. Press Save Cut to have it cut beforehand.", fixes => fixes.SaveCut(one));
        }
    }

    static void CheckSettings(RuptureObject one, ObjectBody body, BreakableObject set, List<RuptureFinding> found)
    {
        if (set.followBones && !(set.holdTogether && body.HasSkeleton)) found.Doubtful(one, $"{one.Name}: Follow Bones needs a mesh with a skeleton, and Hold Together on.");
        if (set.useBreakRegion && !Reaches(body, set.breakRegion)) found.Doubtful(one, $"{one.Name}: its Break Region lies outside its mesh, so nothing of it breaks.");
        if (set.breakOnCollision && set.brokenBy.value == 0) found.Doubtful(one, $"{one.Name}: Broken By has no layer on, so no collision breaks it.");
        foreach (var scene in one.BrokenVersions)
            if (BrokenScene.Of(scene, Transform3D.Identity) is { } version) UnityEngine.Object.DestroyImmediate(version);
            else found.Wrong(one, $"{one.Name}: one of its Broken Versions is empty or has no mesh in it, so it would break into nothing.");
    }

    static bool Reaches(ObjectBody body, UnityEngine.Bounds region)
    {
        var there = body.Within(region);
        return body.Meshes[0].Mesh.GetAabb().Intersects(new Aabb(there.min.G, there.size.G));
    }

    static void CheckDentable(RuptureDentable one, List<RuptureFinding> found)
    {
        if (one.GetParent() is not PhysicsBody3D body) found.Wrong(one, $"{one.Name}: put it under the body that is to dent: a RigidBody3D, a StaticBody3D or a CharacterBody3D.");
        else if (Under<MeshInstance3D>(body) == null) found.Wrong(one, $"{one.Name}: {body.Name} has no MeshInstance3D under it, so there is nothing to dent.");
        else if (!DentsAny(body)) found.Doubtful(one, $"{one.Name}: the meshes under {body.Name} move with a skeleton, have blend shapes or have more than {UnityEngine.NodeRenderer.MostPoints} points, so they do not dent.");
    }

    static bool DentsAny(Node under)
    {
        foreach (var child in under.GetChildren()) if (child is MeshInstance3D mesh && UnityEngine.NodeRenderer.Dents(mesh) || DentsAny(child)) return true;
        return false;
    }

    static void CheckMeltable(RuptureMeltable one, List<RuptureFinding> found)
    {
        if (Above<RuptureBuilding>(one) != null)
            found.Doubtful(one, $"{one.Name}: it is a RuptureMeltable inside a RuptureBuilding. The building draws its own parts, and its steel bows by itself when it is heated: take it out.");
        else if (one.GetParent() is not RuptureObject && ObjectBody.Of(one) == null)
            found.Wrong(one, $"{one.Name}: it has no mesh to soften. Put a MeshInstance3D under it, or put it under a RuptureObject.");
    }
}
