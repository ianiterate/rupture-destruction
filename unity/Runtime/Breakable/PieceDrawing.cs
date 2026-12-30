using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Gets what the pieces of a cut are drawn as ready for the graphics card, ahead of the break.</summary>
    static class PieceDrawing
    {
        /// <summary>The pieces of one cut are all made.</summary>
        /// <param name="meshes">What each is drawn as.</param>
        /// <param name="worn">The materials each will be drawn in, as far as is known now. (Not asked here: Unity puts together what it draws by itself.)</param>
#pragma warning disable S1172, IDE0060 // The Godot version, which has its own of this file, asks for them.
        internal static void Ready(List<Mesh> meshes, Func<int, Material[]> worn)
#pragma warning restore S1172, IDE0060
        {
            foreach (var mesh in meshes) if (mesh) mesh.UploadMeshData(false);
        }
    }
}
