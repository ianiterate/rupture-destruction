using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>Rupture's own shaders compile without a remark, and draw for both eyes of a headset in one go, as Unity asks of every shader.</summary>
    public class ShaderTests
    {
        static readonly string[] InOneGo = { "STEREO_INSTANCING_ON" };

        [Test]
        public void ItDrawsForBothEyesOfAHeadset([Values("Hidden/Rupture/Glow", "Rupture/Dust", "Hidden/Rupture/Debris", "Rupture/Marks", "Rupture/Cracks")] string shader)
        {
            var data = ShaderUtil.GetShaderData(Shader.Find(shader));
            if (data.SubshaderCount == 0) Assert.Ignore("This project has no Universal RP.");
            foreach (var stage in new[] { ShaderType.Vertex, ShaderType.Fragment })
            {
                var made = data.GetSubshader(0).GetPass(0).CompileVariant(stage, InOneGo, ShaderCompilerPlatform.OpenGLCore, BuildTarget.StandaloneLinux64);
                Assert.That(made.Success, $"{stage} compiles");
                Assert.That(made.Messages.Select(m => m.message), Is.Empty, "and without a remark");
                // (The name under which it tells the graphics card which of the two pictures a triangle goes to.)
                if (stage == ShaderType.Vertex) Assert.That(Encoding.ASCII.GetString(made.ShaderData), Does.Contain("gl_Layer"), "each eye gets its own picture");
            }
        }
    }
}
