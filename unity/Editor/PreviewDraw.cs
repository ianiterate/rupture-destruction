using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    /// <summary>What the previews in the scene view share: one lit material to draw pieces with, a steady shade for each piece, and boxes.</summary>
    static class PreviewDraw
    {
        static readonly int BaseColour = Shader.PropertyToID("_BaseColor"), PlainColour = Shader.PropertyToID("_Color");

        static Material material, cover;
        static RenderPipelineAsset madeFor;
        static MaterialPropertyBlock colours;

        /// <summary>A lit material for drawing preview pieces: never saved, and another one once the project draws with another pipeline.</summary>
        internal static Material Material
        {
            get
            {
                if (material && madeFor == GraphicsSettings.currentRenderPipeline) return material;
                Drop();
                madeFor = GraphicsSettings.currentRenderPipeline;
                return material = Make();
            }
        }

        /// <summary>The camera of the scene view that is being drawn now, or null outside of that.</summary>
        internal static Camera SceneCamera => SceneView.currentDrawingSceneView ? SceneView.currentDrawingSceneView.camera : null;

        // (What is never saved also outlives the scripts that made it.)
        [InitializeOnLoadMethod]
        static void Watch() => AssemblyReloadEvents.beforeAssemblyReload += Drop;

        static void Drop()
        {
            if (material) Object.DestroyImmediate(material);
            if (cover) Object.DestroyImmediate(cover);
        }

        // The pipeline's own default material where there is a pipeline, the Standard shader where there is none.
        static Material Make()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            var basis = pipeline ? pipeline.defaultMaterial : null;
            var shader = Shader.Find("Standard");
            var made = basis ? new Material(basis) : new Material(shader ? shader : Shader.Find("Hidden/InternalErrorShader"));
            made.hideFlags = HideFlags.HideAndDontSave;
            made.enableInstancing = true;
            return made;
        }

        /// <summary>Draws one part of a mesh in a plain colour.</summary>
        /// <param name="mesh">The mesh.</param>
        /// <param name="part">Which of its sub-meshes.</param>
        /// <param name="place">Where it stands.</param>
        /// <param name="colour">Its colour.</param>
        /// <param name="camera">The camera that sees it.</param>
        internal static void Draw(Mesh mesh, int part, Matrix4x4 place, Color colour, Camera camera)
        {
            colours ??= new MaterialPropertyBlock();
            colours.SetColor(BaseColour, colour);
            colours.SetColor(PlainColour, colour);
            Graphics.RenderMesh(Lit(Material, 0, camera, colours), mesh, part, place);
        }

        /// <summary>How a preview is drawn: for one camera, with the light and the shadows of the scene.</summary>
        /// <param name="with">The material.</param>
        /// <param name="layer">The layer it is on.</param>
        /// <param name="camera">The camera that sees it.</param>
        /// <param name="colours">What differs from the material, or null.</param>
        /// <returns>What Unity asks for to draw a mesh.</returns>
        internal static RenderParams Lit(Material with, int layer, Camera camera, MaterialPropertyBlock colours = null) => new(with)
        {
            layer = layer,
            camera = camera,
            matProps = colours,
            shadowCastingMode = ShadowCastingMode.On,
            receiveShadows = true,
            lightProbeUsage = LightProbeUsage.BlendProbes,
        };

        /// <summary>The plain colour of a material, whichever pipeline it is made for. White when it has none.</summary>
        /// <param name="of">The material, or null.</param>
        /// <returns>Its colour, with nothing to see through.</returns>
        internal static Color ColourOf(Material of)
        {
            var colour = Color.white;
            if (of && of.HasProperty(BaseColour)) colour = of.GetColor(BaseColour);
            else if (of && of.HasProperty(PlainColour)) colour = of.GetColor(PlainColour);
            colour.a = 1f;
            return colour;
        }

        /// <summary>A colour in a shade of its own for each piece, so neighbouring pieces read apart.</summary>
        /// <param name="colour">The colour.</param>
        /// <param name="piece">The piece's number: the same one always has the same shade.</param>
        /// <returns>The colour, darker by up to a third.</returns>
        internal static Color Shade(Color colour, int piece) => Darker(colour, 0.65f + 0.35f * Hash(piece));

        /// <summary>A colour with less light in it.</summary>
        /// <param name="colour">The colour.</param>
        /// <param name="share">How much of its light is left, 0 to 1.</param>
        /// <returns>The darker one, with nothing to see through.</returns>
        internal static Color Darker(Color colour, float share) => new(colour.r * share, colour.g * share, colour.b * share, 1f);

        // A number from 0 to 1 that is always the same for the same piece.
        static float Hash(int i)
        {
            unchecked
            {
                uint x = (uint)i * 2654435761u;
                x ^= x >> 15;
                x *= 2246822519u;
                x ^= x >> 13;
                return (x & 0xffff) / 65535f;
            }
        }

        /// <summary>A solid box over an element of a building.</summary>
        /// <param name="to">From the building's space to the scene's.</param>
        /// <param name="bounds">The element's box in the building's space.</param>
        /// <param name="wider">How much wider the box is than that, m.</param>
        /// <param name="colour">Its colour, which may be seen through.</param>
        internal static void Box(Matrix4x4 to, Bounds bounds, float wider, Color colour)
        {
            Handles.color = colour;
            Handles.matrix = to * Matrix4x4.TRS(bounds.center, Quaternion.identity, bounds.size + Vector3.one * wider);
            Handles.CubeHandleCap(0, Vector3.zero, Quaternion.identity, 1f, EventType.Repaint);
        }

        /// <summary>A colour over one part of a mesh that is drawn there already. For the Scene view's own drawing, as handles are.</summary>
        /// <param name="mesh">The mesh.</param>
        /// <param name="part">Which of its sub-meshes: nothing is drawn below 0.</param>
        /// <param name="place">Where it stands.</param>
        /// <param name="colour">The colour, which may be seen through: as solid as a box of that colour.</param>
        internal static void Cover(Mesh mesh, int part, Matrix4x4 place, Color colour)
        {
            if (part < 0 || !mesh) return;
            if (!cover) cover = MakeCover();
            colour.a *= 0.5f;   // (as Unity does with a handle that is not lit)
            cover.SetColor(PlainColour, colour);
            if (cover.SetPass(0)) Graphics.DrawMeshNow(mesh, place, part);
        }

        // In front of what it covers by a hair, and hidden by what stands before that.
        static Material MakeCover()
        {
            var made = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            made.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            made.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            made.SetInt("_Cull", (int)CullMode.Back);
            made.SetInt("_ZWrite", 0);
            made.SetInt("_ZTest", (int)CompareFunction.LessEqual);
            made.SetFloat("_ZBias", -1f);
            return made;
        }
    }
}
