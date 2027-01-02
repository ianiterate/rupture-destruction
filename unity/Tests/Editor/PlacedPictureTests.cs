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
    /// <summary>A building that breaks looks the same in a browser whichever way its loose pieces are drawn: placed by the game's own shader, merged by the processor, or one by one.</summary>
    public class PlacedPictureTests
    {
        const string Asset = "Assets/RupturePlacedTest_Baked.asset", Paint = "Assets/RupturePlacedTest";
        const int Width = 640, Height = 400;

        [TearDown]
        public void PutBack()
        {
            OpenGles.Pretended = false;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            ShaderUtil.allowAsyncCompilation = true;
            AssetDatabase.DeleteAsset(Asset);
            int number = 0;
            while (AssetDatabase.DeleteAsset($"{Paint}{number}.mat")) number++;
            TestScene.UseBuiltIn();
        }

        // Every material of the building in the shader of Tests/Editor/PlacedPieces.shader, in a colour of its own.
        static void PaintIt()
        {
            var structure = AssetDatabase.LoadAssetAtPath<BakedStructure>(Asset);
            var shader = Shader.Find("Hidden/Rupture/Tests/Placed Pieces");
            Assert.That(shader && shader.isSupported, "the shader compiles");
            for (int i = 0; i < structure.materials.Length; i++)
            {
                var material = new Material(shader) { enableInstancing = true };
                material.SetColor("_BaseColor", Color.HSVToRGB(i * 0.3f % 1f, 0.6f, 0.9f));
                AssetDatabase.CreateAsset(material, $"{Paint}{i}.mat");
                structure.materials[i] = material;
            }

            EditorUtility.SetDirty(structure);
            AssetDatabase.SaveAssets();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ABrokenWallLooksTheSame([Values] bool withTheGamesOwnShader)
        {
            if (!TestScene.UseUniversal()) Assert.Ignore("This project has no Universal RP.");
            ShaderUtil.allowAsyncCompilation = false;
            TestScene.WithGround(100f, 100f);
            var tower = SampleTower.Create(Vector3.zero, 2);
            // (Mirrored elements turn their triangles round, which every way of drawing has to put right.)
            var elements = tower.GetComponentsInChildren<BreakableElement>();
            for (int i = 0; i < elements.Length; i += 2) elements[i].transform.localScale = Vector3.Scale(elements[i].transform.localScale, new Vector3(-1f, 1f, 1f));
            BreakableBuildingBaker.Bake(tower, Asset);
            if (withTheGamesOwnShader) PaintIt();
            yield return new EnterPlayMode();
            OpenGles.Pretended = true;
            ShaderUtil.allowAsyncCompilation = false;
            var sun = Object.FindAnyObjectByType<Light>();
            sun.shadows = LightShadows.Hard;
            sun.transform.rotation = Quaternion.Euler(35f, 40f, 0f);
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = BakedBuilding.All[0];
            building.mergeOnGpu = false;
            building.debrisBelow = 0f;
            building.drawing.Dispose();     // (it began the other way, in the first frame)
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
            var pictures = new Color32[4][];
            var calls = new int[4];
            // One by one, together, together without shadows, and nothing of what is loose or opened.
            for (int k = 0; k < 4; k++)
            {
                building.mergeDraws = k != 0;
                building.shadows = k == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                building.enabled = k != 3;
                yield return null;
                if (k != 3) TestScene.LateUpdate(building);
                pictures[k] = TestScene.Picture(camera, Width, Height);
                calls[k] = building.DrawCalls;
            }

            var way = Differs(pictures[0], pictures[1]);
            Debug.Log($"PLACED own shader {withTheGamesOwnShader}: {calls[0]} calls one by one, {calls[1]} together; {way.pixels} pixels differ, by {way.most} at most; without shadows {Differs(pictures[1], pictures[2])}; without them {Differs(pictures[1], pictures[3])}");
            Assert.That(building.drawing.IsPlacing, Is.EqualTo(withTheGamesOwnShader));
            Assert.That(calls[1], Is.LessThan(calls[0]), "fewer draws");
            Assert.That(Differs(pictures[1], pictures[3]).pixels, Is.GreaterThan(2000), "they are in the picture");
            Assert.That(Differs(pictures[1], pictures[2]).pixels, Is.GreaterThan(500), "and so are their shadows");
            // (An edge may fall on the other side of a pixel's middle: a corner is rounded off at another step.)
            Assert.That(way.pixels, Is.LessThan(Width * Height / 2000), "the same picture");
            yield return new ExitPlayMode();
        }

        static (int pixels, int most) Differs(Color32[] a, Color32[] b)
        {
            var by = a.Zip(b, (p, q) => Mathf.Max(Mathf.Abs(p.r - q.r), Mathf.Abs(p.g - q.g), Mathf.Abs(p.b - q.b))).ToList();
            return (by.Count(d => d > 8), by.Max());
        }
    }
}
