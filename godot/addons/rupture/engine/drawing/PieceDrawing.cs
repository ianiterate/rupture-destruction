using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture;

/// <summary>Gets what the pieces of a cut are drawn as ready for the graphics card, ahead of the break: together where they can be, or each by itself.</summary>
static class PieceDrawing
{
    /// <summary>The pieces of one cut are all made.</summary>
    /// <param name="meshes">What each is drawn as.</param>
    /// <param name="worn">The materials each will be drawn in, as far as is known now.</param>
    internal static void Ready(List<Mesh> meshes, Func<int, Material[]> worn)
    {
        if (WeldedCut.Make(meshes, worn)) return;
        foreach (var mesh in meshes) if (mesh && mesh.Welded is null) mesh.UploadMeshData(false);
    }
}
