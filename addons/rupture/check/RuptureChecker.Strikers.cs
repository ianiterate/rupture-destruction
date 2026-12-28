using System.Collections.Generic;
using Godot;

namespace Rupture;

/// <content>The checks of what breaks things: balls, saws, cutters, charges, flames and wind.</content>
public static partial class RuptureChecker
{
    static void CheckStriker(RuptureStriker one, List<RuptureFinding> found)
    {
        if (one.GetParent() is not RigidBody3D body)
        {
            found.Wrong(one, $"{one.Name}: put it under the RigidBody3D that is to break things.");
            return;
        }

        if (body.Freeze)
            found.Doubtful(one, $"{one.Name}: {body.Name} is frozen, so it has no momentum and breaks nothing. Turn Freeze off, or use a RuptureTouch for what is moved by a script.", fixes => fixes.Set(body, RigidBody3D.PropertyName.Freeze, false));
        if (body.GetShapeOwners().Length == 0 && Under<CollisionShape3D>(body) == null && Under<CollisionPolygon3D>(body) == null)
            found.Wrong(one, $"{one.Name}: {body.Name} has no CollisionShape3D to strike with.");
    }

    static void CheckTool(RuptureTool tool, List<RuptureFinding> found)
    {
        const float SoftensNothing = 200f;      // degrees: timber softens first
        switch (tool)
        {
            case RuptureSaw saw when saw.Size.X <= 0f || saw.Size.Y <= 0f || saw.Size.Z <= 0f:
                found.Wrong(saw, $"{saw.Name}: its Size is zero one way, so it touches nothing.");
                break;
            case RuptureCarver carver: CheckCarver(carver, found); break;
            case RuptureCharge charge when charge.Asks<RuptureBomb>().energy <= 0f:
                found.Wrong(charge, $"{charge.Name}: a charge with no energy breaks nothing.");
                break;
            case RuptureWindBox wind when Mathf.IsZeroApprox(wind.Asks<RuptureWind>().strength):
                found.Doubtful(wind, $"{wind.Name}: a wind of no strength moves nothing.");
                break;
            case RuptureFlame flame when flame.Asks<RuptureHeater>().temperature <= SoftensNothing:
                found.Doubtful(flame, $"{flame.Name}: at {flame.Asks<RuptureHeater>().temperature:0} degrees it softens nothing. Timber softens from 200, concrete from 300, steel from 400.");
                break;
            case RuptureSounds sounds when sounds.Breaking.Count + sounds.Striking.Count + sounds.Blasting.Count == 0:
                found.Doubtful(sounds, $"{sounds.Name}: it has no sounds in it, so it plays nothing.");
                break;
        }
    }

    static void CheckCarver(RuptureCarver carver, List<RuptureFinding> found)
    {
        const int Many = 200;
        int triangles = 0;
        var shape = carver.Shape(out _);
        for (int i = 0; i < shape.GetSurfaceCount(); i++) triangles += UnityEngine.MeshReader.Triangles(shape, i);
        if (triangles > Many)
            found.Doubtful(carver, $"{carver.Name}: its shape has {triangles} triangles. A cut costs a slice for each face of the shape: use a simpler mesh, or turn Off The Frame on.");
    }
}
