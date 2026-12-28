using Godot;

namespace UnityEngine;

/// <summary>How high the ground is under a point, asked of the engine as just that: one ray, one answer.</summary>
static class GroundRay
{
    const uint Breakable = (1u << Layers.Pieces) | (1u << Layers.Rubble) | (1u << Layers.Debris);
    static readonly PhysicsRayQueryParameters3D down = new();

    /// <summary>The height of the highest thing under a point that neither moves nor can break, or not a number.</summary>
    internal static float Under(Vector3 from, float reach, uint layers = uint.MaxValue)
    {
        // (What of ours has just changed is not told to the engine first, as every other look does: none of it is ground. Hundreds of pieces that
        // crumble in one step ask this one after another, and the engine would take in all that changed for each of them.)
        down.CollisionMask = layers & ~Breakable;
        down.From = from.G;
        down.To = (from + Vector3.down * reach).G;
        Godot.Collections.Array<Rid> past = null;
        float height = float.NaN;
        while (true)
        {
            using var hit = Physics.Direct.IntersectRay(down);
            if (hit.Count == 0) break;
            if (Adopted.Find(hit["rid"].AsRid()) is not { } moving || (moving.body is null && (moving.theirs || moving.IsGround))) { height = hit["position"].AsVector3().Y; break; }
            // (What moves, or can break, is no ground: on past it. There is little of that on other layers, and most rays meet none.)
            (past ??= new()).Add(moving.rid);
            down.Exclude = past;
        }

        if (past != null) down.Exclude = new();
        return height;
    }
}
