namespace UnityEngine;

public sealed class MeshFilter : Component
{
    Mesh mesh;

    public Mesh sharedMesh
    {
        get
        {
            return mesh;
        }

        set
        {
            if (ReferenceEquals(mesh, value)) return;
            mesh = value;
            // (What draws it shows the new one with the next frame.)
            if (gameObject.TryGetComponent<MeshRenderer>(out var shown)) shown.IsStale = true;
        }
    }

    internal override void CopyTo(GameObject made) => made.AddComponent<MeshFilter>().sharedMesh = sharedMesh;
}
