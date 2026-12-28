namespace UnityEngine.SceneManagement;

public struct Scene
{
    public PhysicsScene GetPhysicsScene() => default;
    public static bool operator ==(Scene a, Scene b) => true;
    public static bool operator !=(Scene a, Scene b) => false;
    public override bool Equals(object obj) => obj is Scene;
    public override int GetHashCode() => 0;
}
