// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>One solid of the building to pre-cut: a wall panel, a column length, a floor slab.</summary>
    public class BakeElement
    {
        /// <summary>Shown in reports and on the pieces.</summary>
        public string name = "Element";
        /// <summary>The solid: a closed mesh in its own space.</summary>
        public Mesh mesh;
        /// <summary>From the mesh's space to the building's.</summary>
        public Matrix4x4 toStructure = Matrix4x4.identity;
        /// <summary>What it is made of: density, strength, how it breaks.</summary>
        public RuptureMaterial material;
        /// <summary>Drawn on its outer surface and on the faces cutting opens.</summary>
        public Material surface, inside;
        /// <summary>The materials of the mesh's own sub-meshes, as the whole element is drawn. Null: surface, then inside.</summary>
        public Material[] meshMaterials;
        /// <summary>What sits on it and is only drawn. Null: nothing.</summary>
        public List<BakeDecoration> decorations;
        /// <summary>How it is cut. Null: by the material's own style.</summary>
        public FractureSettings pattern;
        /// <summary>From the mesh's space to the space its texture is laid out in (see <see cref="SurfaceUV"/>).</summary>
        public Matrix4x4 uvFrame = Matrix4x4.identity;
        /// <summary>The pieces' outside keeps the mesh's own normals, UVs and vertex colours. Off: flat faces, their texture laid out by <see cref="uvFrame"/>.</summary>
        public bool keepSurface;
        /// <summary>Elements with the same key whose meshes are the same solid (same size and corner count) are cut once and share the result. Null: its own.</summary>
        public string shareKey;
        /// <summary>How many pieces it is cut into. 0: by its weight, about one per <see cref="BakeOptions.pieceMass"/>.</summary>
        public int pieces;
        /// <summary>Never cut: it stays one piece (steel that bends rather than breaks).</summary>
        public bool whole;
        /// <summary>Its cut faces stay flat (glass, sawn timber) instead of being roughened.</summary>
        public bool smoothCuts;
        /// <summary>Part of the foundation: never freed by loss of support.</summary>
        public bool anchor;
        /// <summary>A number of the caller's own, kept on the baked element.</summary>
        public int tag;
    }
}
