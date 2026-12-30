// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>What the pieces of an object are drawn in: its own materials on what was its surface, and its inside on the faces breaking opens.</summary>
    sealed class PieceLooks
    {
        /// <summary>The name of the package's own material for the faces that breaking opens.</summary>
        internal const string BrokenInside = "Broken Inside";

        readonly BreakableObject target;
        readonly ObjectSources sources;

        /// <summary>The materials its pieces are drawn in, and the inside of each, once they were read.</summary>
        internal List<Material> wornFaces, wornInsides;

        /// <summary>Initializes a new instance of the <see cref="PieceLooks"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal PieceLooks(BreakableObject target)
        {
            this.target = target;
            sources = target.Sources;
        }

        /// <summary>How the inside's texture is laid on the faces breaking opens.</summary>
        internal InsideLook Look => new(target.insideScale, target.useInsideRegion ? target.insideRegion : null, target.smoothInside);

        // What the broken faces are drawn with: the inside, but the surface's own material for glass left with the
        // default rough inside, and wherever the inside's shader cannot draw (another render pipeline).
        Material InsideFor(Material surface)
        {
            if (!target.inside) return surface;
            if (target.inside.shader && !target.inside.shader.isSupported) return surface;
            if (target.Material.behaviour == BreakBehaviour.Glass && target.inside.name == BrokenInside) return surface;
            return target.inside;
        }

        /// <summary>The materials of all that breaks with it, numbered as the cut numbers them, and the inside of each.</summary>
        internal void Materials(out List<Material> faces, out List<Material> broken)
        {
            faces = new List<Material>();
            broken = new List<Material>();
            foreach (ObjectSources.Drawn s in sources.All(ShownMesh.OrSkin(target.gameObject)))
            {
                var own = s.renderer ? s.renderer.sharedMaterials : System.Array.Empty<Material>();
                // (A mesh with more sub-meshes than its renderer has materials is drawn in the last for the rest.)
                for (int sub = 0; sub < (s.mesh ? s.mesh.subMeshCount : 1); sub++)
                {
                    var face = own.Length > 0 ? own[Mathf.Min(sub, own.Length - 1)] : null;
                    broken.Add(faces.Count < target.insides.Count && target.insides[faces.Count] ? target.insides[faces.Count] : InsideFor(face));
                    faces.Add(face);
                }
            }
        }

        /// <summary>The materials a piece is drawn in, sub-mesh by sub-mesh.</summary>
        internal Material[] Wear(MeshSlicer.Part.Arrays a)
        {
            Read();
            return Wear(a, wornFaces, wornInsides);
        }

        /// <summary>Reads the materials, unless they are known.</summary>
        internal void Read()
        {
            if (wornFaces == null) Materials(out wornFaces, out wornInsides);
        }

        /// <summary>The same, from these materials and the inside of each.</summary>
        internal static Material[] Wear(MeshSlicer.Part.Arrays a, List<Material> faces, List<Material> broken)
        {
            var worn = new Material[a.SubMeshes];
            for (int sub = 0; sub < worn.Length; sub++)
            {
                int m = a.layers != null ? Mathf.Min(a.layers[sub].material, faces.Count - 1) : 0;
                worn[sub] = a.IsInside(sub) ? broken[m] : faces[m];
            }
            return worn;
        }

        /// <summary>The materials are read again at every break of a whole object: a game may have changed them since.</summary>
        internal void Forget()
        {
            if (sources.inherited == null) { wornFaces = null; wornInsides = null; }
        }
    }
}
