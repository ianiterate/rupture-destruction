using Godot;

namespace UnityEngine;

/// <summary>One of the game's own meshes as the shared code sees it (see <see cref="TheirMesh"/>). Given another mesh, as when it bends in the heat, that is drawn in its place.</summary>
sealed class TheirRenderer : MeshRenderer
{
    TheirMesh theirs;
    Mesh own;               // what the game's node shows

    public override Material[] sharedMaterials { get; set; } = System.Array.Empty<Material>();

    public override Rendering.ShadowCastingMode shadowCastingMode { get => theirs.Shadow; set => shadows = value; }

    // (One with a skeleton has no Mesh Filter, and bends by its bones alone.)
    bool ShowsOwn => !TryGetComponent<MeshFilter>(out var filter) || ReferenceEquals(filter.sharedMesh, own);

    internal void Take(MeshInstance3D from, Material plain)
    {
        theirs = new TheirMesh(from);
        own = GetComponent<MeshFilter>()?.sharedMesh;
        sharedMaterials = theirs.Looks(plain);
    }

    protected override void Make()
    {
        if (!ShowsOwn) base.Make();
        else { Free(); IsStale = false; }
        theirs.Show(ShowsOwn && isActiveAndEnabled);
    }

    internal override void OnShown()
    {
        theirs?.Show(ShowsOwn && isActiveAndEnabled);
        base.OnShown();
    }
}
