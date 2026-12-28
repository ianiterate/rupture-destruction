using System.Collections.Generic;
using Godot;

namespace UnityEngine;

/// <summary>
/// What a body of the game's own is drawn as: a GameObject for each of its meshes, under the body's own, made when the first mark
/// or dent asks for it. A body costs nothing before that. Where nothing near draws it (a terrain, a GridMap), marks lie flat.
/// </summary>
sealed class TheirMeshes : MonoBehaviour
{
    const float Near = 0.5f;        // m: a mesh farther from a point than this was not hit there

    const float FarOff = 1e6f;

    static readonly List<TheirMeshes> all = new();
    readonly List<(NodeRenderer shown, Transform3D at, Matrix4x4 under)> meshes = new();
    readonly List<MeshInstance3D> found = new();
    Flat flat;                      // bears marks where there is no mesh

    /// <summary>Makes ready what a body is drawn as near a point. (Of Rupture's own bodies that is there already.)</summary>
    /// <param name="on">One of its shapes.</param>
    /// <param name="where">The point, in the world.</param>
    internal static void At(Collider on, Vector3 where)
    {
        if (on is not TheirCollider and not CharacterController || Adopted.NodeOf(on.host.rid) is not { } node) return;
        var point = where.G;
        var meshes = On(on.gameObject);
        meshes.Look(node, point);
        // (Its mesh is often above the body, as the editor makes a body for a mesh, and else beside it.)
        for (var up = node.GetParent(); meshes.found.Count == 0 && up is Node3D; up = up.GetParent()) if (up is MeshInstance3D above) { meshes.Try(above, point); break; }
        if (meshes.found.Count == 0 && node.GetParent() is { } parent) foreach (var beside in parent.GetChildren()) if (beside is MeshInstance3D one) meshes.Try(one, point);
        meshes.TakeFound();
        meshes.StandIn(point);
    }

    /// <summary>Makes ready everything a body is drawn as.</summary>
    /// <param name="body">The body as the shared code sees it.</param>
    /// <param name="node">The game's own node.</param>
    internal static void Of(GameObject body, Node3D node)
    {
        var meshes = On(body);
        meshes.Look(node, null);
        meshes.TakeFound();
    }

    static TheirMeshes On(GameObject body)
    {
        if (!body.TryGetComponent<TheirMeshes>(out var meshes))
        {
            meshes = body.AddComponent<TheirMeshes>();
            all.Add(meshes);
        }

        meshes.found.Clear();
        return meshes;
    }

    // (What is under another body is that body's, and what is under a node of ours is its own business.)
    void Look(Node under, Godot.Vector3? point)
    {
        foreach (var child in under.GetChildren())
        {
            if (child is CollisionObject3D or Rupture.RuptureMeshNode or Rupture.RuptureBuilding) continue;
            if (child is MeshInstance3D one) Try(one, point);
            Look(child, point);
        }
    }

    void Try(MeshInstance3D one, Godot.Vector3? point)
    {
        if (!NodeRenderer.Fits(one) || !one.IsVisibleInTree()) return;
        if (point is { } at && !(one.GlobalTransform * one.GetAabb()).Grow(Near).HasPoint(at)) return;
        found.Add(one);
    }

    void TakeFound()
    {
        Stand(false);
        foreach (var node in found)
        {
            if (meshes.Exists(m => ReferenceEquals(m.shown.Node, node))) continue;
            var made = new GameObject(node.Name) { layer = gameObject.layer };
            made.transform.SetParent(transform, false);
            var shown = made.AddComponent<NodeRenderer>();
            shown.Take(node);
            meshes.Add((shown, default, default));
        }

        Stand(false);
    }

    // With no mesh near the point, something is there all the same that bears a mark: it lies flat.
    void StandIn(Godot.Vector3 point)
    {
        bool needed = found.Count == 0;
        if (needed && !flat)
        {
            var made = new GameObject("Flat marks") { layer = gameObject.layer };
            made.transform.SetParent(transform, false);
            made.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = "None", isReadable = false };
            flat = made.AddComponent<Flat>();
        }

        if (flat) flat.Where = needed ? Vector3.From(point) : Vector3.one * FarOff;
    }

    /// <summary>Once a frame: they are where the game draws them.</summary>
    void Update() => Stand(true);

    /// <summary>After each physics step: they are where the physics has them, for what is struck there.</summary>
    internal static void Stepped()
    {
        foreach (var one in all) one.Stand(false);
    }

    void Stand(bool drawn)
    {
        for (int i = meshes.Count - 1; i >= 0; i--)
        {
            var (shown, at, under) = meshes[i];
            if (!shown.Lives)
            {
                meshes.RemoveAt(i);
                Destroy(shown.gameObject);
                continue;
            }

            shown.gameObject.SetActive(shown.Node.IsVisibleInTree());
            var now = drawn ? shown.Node.GetGlobalTransformInterpolated() : shown.Node.GlobalTransform;
            // (The body as Rupture sees it moves on its own time, and takes them along.)
            var body = transform.localToWorldMatrix;
            if (now == at && body == under) continue;
            meshes[i] = (shown, now, body);
            shown.transform.SetPositionAndRotation(Vector3.From(now.Origin), Quaternion.From(now.Basis.Orthonormalized().GetRotationQuaternion()));
            shown.transform.localScale = Vector3.From(now.Basis.Scale);
        }
    }

    void OnDestroy() => all.Remove(this);

    // (Drawn as nothing itself. Where it is said to be decides whether a mark goes on it or on a mesh.)
    sealed class Flat : MeshRenderer
    {
        internal Vector3 Where { get; set; }

        public override Bounds bounds => new(Where, Vector3.zero);
    }
}
