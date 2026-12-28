using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A batch of one is drawn without instancing, and nobody can see it: the same picture, the same shadows, as many calls.</summary>
    public class SingleDrawTests
    {
        const string Asset = "Assets/RuptureSingleDrawTest_Baked.asset";
        const int Width = 640, Height = 400;

        [TearDown]
        public void PutBack()
        {
            DrawBatches.AlwaysInstanced = false;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            ShaderUtil.allowAsyncCompilation = true;
            AssetDatabase.DeleteAsset(Asset);
            TestScene.UseBuiltIn();
        }

        static void Lights()
        {
            var sun = Object.FindAnyObjectByType<Light>();
            sun.shadows = LightShadows.Hard;
            sun.transform.rotation = Quaternion.Euler(35f, 40f, 0f);
            for (int i = 0; i < 3; i++)
            {
                var lamp = new GameObject("Lamp").AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.transform.position = new Vector3(-6f + (6f * i), 3f, -9f);
                lamp.range = 9f;
                lamp.intensity = 4f;
                lamp.color = new Color(i == 0 ? 1f : 0.2f, i == 1 ? 1f : 0.2f, i == 2 ? 1f : 0.2f);
            }

            // (What a thing mirrors is chosen for each draw: it has to be the same choice.)
            var red = new Cubemap(16, TextureFormat.RGBA32, false);
            for (int face = 0; face < 6; face++) red.SetPixels(Enumerable.Repeat(Color.red, 256).ToArray(), (CubemapFace)face);
            red.Apply();
            var probe = new GameObject("Mirror").AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = red;
            probe.size = new Vector3(8f, 6f, 20f);
            probe.center = new Vector3(-4f, 3f, 0f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ABrokenWallLooksTheSameDrawnBothWays([Values("Built-in", "Universal")] string pipeline)
        {
            if (pipeline == "Universal" && !TestScene.UseUniversal()) Assert.Ignore("This project has no Universal RP.");
            if (pipeline == "Built-in" && GraphicsSettings.currentRenderPipeline) Assert.Ignore("This project uses another pipeline.");
            ShaderUtil.allowAsyncCompilation = false;
            TestScene.WithGround(100f, 100f);
            var tower = SampleTower.Create(Vector3.zero, 2);
            // (Mirrored elements turn their triangles round, which either way of drawing has to put right.)
            var elements = tower.GetComponentsInChildren<BreakableElement>();
            for (int i = 0; i < elements.Length; i += 2) elements[i].transform.localScale = Vector3.Scale(elements[i].transform.localScale, new Vector3(-1f, 1f, 1f));
            BreakableBuildingBaker.Bake(tower, Asset);
            yield return new EnterPlayMode();
            ShaderUtil.allowAsyncCompilation = false;
            Lights();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = BakedBuilding.All[0];
            building.mergeDraws = false;
            building.debrisBelow = 0f;
            for (int i = 0; i < 10; i++) yield return null;
            building.Break(new Vector3(-1.5f, 2f, -4.7f), 2.2f, Vector3.back * 3f);
            for (int i = 0; i < 14; i++) yield return null;
            Time.timeScale = 0f;
            yield return null;
            Assert.That(BakedBuilding.ActiveBodies, Is.GreaterThan(5), "pieces are flying");

            var camera = Camera.main;
            camera.transform.position = new Vector3(-7f, 5f, -15f);
            camera.transform.LookAt(new Vector3(-1f, 1.8f, -5f));
            camera.enabled = false;

            var pictures = new Color32[5][];
            var calls = new int[5];
            var singles = new int[5];
            // Instanced, one by one, one by one without shadows, instanced again, and nothing of what is loose or opened.
            for (int k = 0; k < 5; k++)
            {
                DrawBatches.AlwaysInstanced = k is 0 or 3;
                building.shadows = k == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                building.enabled = k != 4;
                yield return null;
                if (k != 4) TestScene.LateUpdate(building);
                pictures[k] = TestScene.Picture(camera, Width, Height);
                calls[k] = building.DrawCalls;
                singles[k] = building.drawing.SingleDraws;
            }

            var way = Differs(pictures[0], pictures[1]);
            Debug.Log($"SHAPE {pipeline} ({GraphicsSettings.currentRenderPipeline}): {calls[0]} calls instanced, {calls[1]} of which {singles[1]} single; {way.pixels} pixels differ, by {way.most} at most; twice instanced {Differs(pictures[0], pictures[3])}; without shadows {Differs(pictures[1], pictures[2])}; without them {Differs(pictures[1], pictures[4])}");
            Assert.That(singles[0], Is.Zero);
            // (The Built-in pipeline lights an instanced draw by the sun alone and a single one by the lamps too: there all stay instanced.)
            if (pipeline == "Built-in") Assert.That(singles[1], Is.Zero);
            else Assert.That(singles[1], Is.GreaterThan(calls[1] / 4), "many batches hold one thing");
            Assert.That(calls[1], Is.EqualTo(calls[0]), "as many batches");
            Assert.That(Differs(pictures[1], pictures[4]).pixels, Is.GreaterThan(2000), "they are in the picture");
            Assert.That(Differs(pictures[1], pictures[2]).pixels, Is.GreaterThan(500), "and so are their shadows");
            Assert.That(way.most, Is.LessThanOrEqualTo(Differs(pictures[0], pictures[3]).most + 1), "the same picture");
            yield return new ExitPlayMode();
        }

        static (int pixels, int most) Differs(Color32[] a, Color32[] b)
        {
            int pixels = 0, most = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int by = Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b));
                if (by > 0) pixels++;
                most = Mathf.Max(most, by);
            }

            return (pixels, most);
        }
    }
}
