namespace UnityEngine;

public static class Graphics
{
    public static void RenderMesh(in RenderParams how, Mesh mesh, int sub, Matrix4x4 place) => Drawn.Now(mesh, sub, how.material.look, how.shadowCastingMode, place, how.material.ownTangents);
}
