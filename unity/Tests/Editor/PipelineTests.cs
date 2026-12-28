using System.IO;
using System.Linq;
using NUnit.Framework;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Tests
{
    /// <summary>Rupture's own materials exist for each render pipeline, and the one in use is the one picked.</summary>
    public class PipelineTests
    {
        static readonly string[] Sets = { "BuiltIn", "HDRP" };

        [Test]
        public void ThePipelineInUseIsRecognised()
        {
            var asset = GraphicsSettings.currentRenderPipeline;
            var kind = RupturePipeline.Current;
            if (!asset) Assert.AreEqual(RenderPipelineKind.BuiltIn, kind);
            else Assert.AreNotEqual(RenderPipelineKind.BuiltIn, kind, asset.GetType().Name);
        }

        [Test]
        public void EveryPackageMaterialHasASetForEachPipeline()
        {
            string folder = Path.GetFullPath(BreakableBuildingBaker.MaterialsFolder);
            var names = Directory.GetFiles(folder, "*.mat").Select(Path.GetFileName).ToArray();
            Assert.Greater(names.Length, 0);
            foreach (string set in Sets)
                foreach (string name in names)
                    Assert.IsTrue(File.Exists(Path.Combine(folder, set, name)), $"{set}/{name} is missing");
        }

        [Test]
        public void ThePackageMaterialsPickedDrawUnderThisPipeline()
        {
            if (RupturePipeline.Current == RenderPipelineKind.Other) Assert.Ignore("A pipeline Rupture has no materials for.");
            foreach (string name in new[] { "Broken Inside", "Sample Stone", "Sample Glass" })
            {
                var material = BreakableBuildingBaker.PackageMaterial(name);
                Assert.IsNotNull(material, name);
                Assert.IsTrue(material.shader && material.shader.isSupported, $"{name}: {material.shader.name}");
                Assert.AreNotEqual("Hidden/InternalErrorShader", material.shader.name, name);
            }
            Assert.IsNotNull(RupturePipeline.TextureOf(BreakableBuildingBaker.PackageMaterial("Sample Stone")), "the stone's texture was not found");
        }

        [Test]
        public void TheDustHasAShaderOfItsOwn()
        {
            var dust = Resources.Load<Material>("RuptureDustMaterial");
            Assert.IsNotNull(dust);
            Assert.AreEqual("Rupture/Dust", dust.shader.name);
            Assert.IsTrue(dust.shader.isSupported);
        }

        [Test]
        public void AMaterialIsReadWhicheverPipelineItIsFor()
        {
            var texture = Texture2D.grayTexture;
            foreach (string shaderName in new[] { "Standard", "Universal Render Pipeline/Lit", "HDRP/Lit" })
            {
                var shader = Shader.Find(shaderName);
                if (!shader) continue;   // a pipeline this project does not have
                var material = new Material(shader);
                string map = material.HasProperty("_BaseMap") ? "_BaseMap" : material.HasProperty("_BaseColorMap") ? "_BaseColorMap" : "_MainTex";
                string colour = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                material.SetTexture(map, texture);
                material.SetColor(colour, Color.red);
                Assert.AreSame(texture, RupturePipeline.TextureOf(material), shaderName);
                Assert.AreEqual(Color.red, RupturePipeline.ColourOf(material), shaderName);
                Object.DestroyImmediate(material);
            }
            Assert.IsNull(RupturePipeline.TextureOf(null));
            Assert.AreEqual(Color.white, RupturePipeline.ColourOf(null));
        }
    }
}
