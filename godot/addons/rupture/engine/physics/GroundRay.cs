using Godot;

namespace UnityEngine;

/// <summary>
/// How high the ground is under a point, asked of the engine as just that: one ray, one answer. A collapse asks hundreds of times a frame.
/// An answer in a dictionary leaves things behind that .NET is long about clearing away, and that was felt as a hitch: so a node that
/// keeps its answer in itself is asked instead, wherever one can be.
/// </summary>
static class GroundRay
{
    const uint Breakable = (1u << Layers.Pieces) | (1u << Layers.Rubble) | (1u << Layers.Debris);
    static readonly PhysicsRayQueryParameters3D down = new();
    static RayCast3D asker;

    // Null: Rupture's own node is not in the scene yet, or the level is in another world than that is (a viewport of its own).
    static RayCast3D Asker()
    {
        if (!GodotObject.IsInstanceValid(asker))
        {
            if (!GodotObject.IsInstanceValid(Stage.Nodes) || !Stage.Nodes.IsInsideTree()) return null;
            asker = new RayCast3D { Name = "Ground", Enabled = false, TopLevel = true };
            Stage.Nodes.AddChild(asker);
        }

        return asker.IsInsideTree() && asker.GetWorld3D().Space == Physics.space ? asker : null;
    }

    /// <summary>The height of the highest thing under a point that neither moves nor can break, or not a number.</summary>
    internal static float Under(Vector3 from, float reach, uint layers = uint.MaxValue)
    {
        // (What of ours has just changed is not told to the engine first, as every other look does: none of it is ground. Hundreds of pieces that
        // crumble in one step ask this one after another, and the engine would take in all that changed for each of them.)
        if (Asker() is { } node) return Under(node, from, reach, layers & ~Breakable);
        down.CollisionMask = layers & ~Breakable;
        down.From = from.G;
        down.To = (from + Vector3.down * reach).G;
        Godot.Collections.Array<Rid> past = null;
        float height = float.NaN;
        while (true)
        {
            using var held = new Still<Godot.Collections.Dictionary>(Physics.Direct.IntersectRay(down));
            var hit = held.It;
            if (hit.Count == 0) break;
            if (Moving(hit[Touched.Body].AsRid()) is not { } moving) { height = hit[Touched.Point].AsVector3().Y; break; }
            // (What moves, or can break, is no ground: on past it. There is little of that on other layers, and most rays meet none.)
            (past ??= new()).Add(moving.rid);
            down.Exclude = past;
        }

        if (past != null) down.Exclude = new();
        return height;
    }

    static float Under(RayCast3D node, Vector3 from, float reach, uint layers)
    {
        node.CollisionMask = layers;
        node.Position = from.G;
        node.TargetPosition = (Vector3.down * reach).G;
        float height = float.NaN;
        bool past = false;
        while (true)
        {
            node.ForceRaycastUpdate();
            if (!node.IsColliding()) break;
            if (Moving(node.GetColliderRid()) is not { } moving) { height = node.GetCollisionPoint().Y; break; }
            node.AddExceptionRid(moving.rid);
            past = true;
        }

        if (past) node.ClearExceptions();
        return height;
    }

    // What was met, if that is no ground: it moves, or can break. Null: it is.
    static Host Moving(Rid met) => Adopted.Find(met) is { } host && (host.body is not null || !(host.theirs || host.IsGround)) ? host : null;
}
