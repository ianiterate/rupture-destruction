using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>In a browser instanced draws come in few sizes, and each is drawn once while the game starts: the shader program for it is then there when a house breaks.</summary>
    public class InstancedSizesTests
    {
        [TearDown]
        public void PutBack()
        {
            OpenGles.Pretended = false;
            InstancedSizes.Forget();
        }

        static string Calls(int things)
        {
            var calls = new List<int>();
            for (int left = things; left > 0; left -= calls[^1]) calls.Add(InstancedSizes.Next(left));
            return string.Join(" ", calls);
        }

        [Test]
        public void EachMaterialIsDrawnOnceInEverySizeWhileTheGameStarts()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            var material = new Material(go.GetComponent<MeshRenderer>().sharedMaterial) { enableInstancing = true };
            var other = new Material(material);
            var speck = Matrix4x4.Scale(Vector3.one * 1e-6f);
            try
            {
                Assert.That(Calls(1500), Is.EqualTo("1023 477"), "elsewhere a call takes all that Unity allows");
                Assert.That(InstancedSizes.Warm(new RenderParams(material), mesh, 0, speck), Is.Zero, "and there is nothing to make ahead");
                OpenGles.Pretended = true;
                Assert.That(Calls(1500), Is.EqualTo("1016 381 64 39"), "full draws of 127, and no other size than is made ahead");
                Assert.That(Calls(127), Is.EqualTo("127"));
                Assert.That(Calls(126), Is.EqualTo("64 62"));
                Assert.That(Calls(1), Is.EqualTo("1"));
                Assert.That(InstancedSizes.Warm(new RenderParams(material), mesh, 0, speck), Is.EqualTo(4));
                Assert.That(InstancedSizes.Warm(new RenderParams(material), mesh, 0, speck), Is.Zero, "not twice in a frame, however many buildings there are");
                Assert.That(InstancedSizes.Warm(new RenderParams(other), mesh, 0, speck), Is.EqualTo(4), "another material has programs of its own");
                Assert.That(InstancedSizes.Warm(new RenderParams(material) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On }, mesh, 0, speck), Is.EqualTo(4), "and so has its shadow");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(other);
            }
        }
    }
}
