namespace UnityEngine;

public sealed class Camera : Behaviour
{
    static readonly Camera one = new GameObject("Camera").AddComponent<Camera>();
    Godot.Camera3D node;

    /// <summary>The one the game is seen through.</summary>
    public static Camera main
    {
        get
        {
            if (!Godot.GodotObject.IsInstanceValid(Stage.Eye) || !Stage.Eye.IsInsideTree()) return null;
            one.node = Stage.Eye;
            var t = one.node.GlobalTransform;
            one.transform.Follow(Vector3.From(t.Origin), Quaternion.From(t.Basis.GetRotationQuaternion()));
            return one;
        }
    }

    /// <summary>A camera of the game's own, which goes with its node.</summary>
    internal static Camera Of(Godot.Camera3D node)
    {
        var made = new GameObject("Camera").AddComponent<Camera>();
        made.node = node;
        node.TreeExiting += Gone;
        return made;

        void Gone()
        {
            node.TreeExiting -= Gone;
            Destroy(made.gameObject);
        }
    }

    /// <summary>The six sides of what it sees.</summary>
    internal Godot.Collections.Array<Godot.Plane> Sides => node.GetFrustum();
}
