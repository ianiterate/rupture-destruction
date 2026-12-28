using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>The render pipeline a project draws with.</summary>
    public enum RenderPipelineKind
    {
        /// <summary>Unity's Built-in Render Pipeline (no pipeline asset set).</summary>
        BuiltIn,
        /// <summary>The Universal Render Pipeline.</summary>
        Universal,
        /// <summary>The High Definition Render Pipeline.</summary>
        HighDefinition,
        /// <summary>A pipeline Rupture does not know: it draws with the surface's own materials only.</summary>
        Other,
    }

    /// <summary>
    /// Which render pipeline is in use, and how to read a material whichever it is for. Rupture ships its own
    /// materials (the broken inside, the samples) once for each of the three pipelines and picks by this.
    /// </summary>
    public static class RupturePipeline
    {
        /// <summary>The pipeline the project draws with now.</summary>
        public static RenderPipelineKind Current
        {
            get
            {
                var asset = GraphicsSettings.currentRenderPipeline;
                if (!asset) return RenderPipelineKind.BuiltIn;
                string type = asset.GetType().Name;
                if (type.Contains("Universal")) return RenderPipelineKind.Universal;
                return type.StartsWith("HD", System.StringComparison.Ordinal) || type.Contains("HighDefinition") ? RenderPipelineKind.HighDefinition : RenderPipelineKind.Other;
            }
        }

        /// <summary>Where the package keeps its ready-made materials.</summary>
        internal const string PackageMaterials = "Packages/com.ianiterate.rupture/Materials";

        /// <summary>
        /// The folder, inside a folder of Rupture's materials, that holds the ones for the pipeline in use:
        /// "BuiltIn", "HDRP", or empty for the Universal ones, which sit in the folder itself.
        /// </summary>
        public static string MaterialFolder => Current switch
        {
            RenderPipelineKind.BuiltIn => "BuiltIn",
            RenderPipelineKind.HighDefinition => "HDRP",
            _ => string.Empty,
        };

        /// <summary>A material's main texture, whichever pipeline its shader is for; null if it has none.</summary>
        /// <param name="material">The material to read.</param>
        /// <returns>Its colour texture.</returns>
        public static Texture TextureOf(Material material)
        {
            if (!material) return null;
            if (material.HasProperty("_BaseMap")) return material.GetTexture("_BaseMap");
            if (material.HasProperty("_BaseColorMap")) return material.GetTexture("_BaseColorMap");
            return material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
        }

        /// <summary>A material's main colour, whichever pipeline its shader is for; white if it has none.</summary>
        /// <param name="material">The material to read.</param>
        /// <returns>Its colour.</returns>
        public static Color ColourOf(Material material)
        {
            if (!material) return Color.white;
            if (material.HasProperty("_BaseColor")) return material.GetColor("_BaseColor");
            return material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
        }
    }
}
