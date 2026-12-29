using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Visual debris: it is seen in every render pipeline, in its own colour, lands on the ground, and leaves the materials it is thrown in alone.</summary>
    public class DebrisTests
    {
        const string MaterialAsset = "Assets/RuptureDebrisTest.mat";

        [TearDown]
        public void PutBack()
        {
            Time.timeScale = 1f;
            ShaderUtil.allowAsyncCompilation = true;
            TestScene.UseBuiltIn();
            AssetDatabase.DeleteAsset(MaterialAsset);
        }

        static Material Painted(Color colour)
        {
            bool universal = GraphicsSettings.currentRenderPipeline;
            var material = new Material(Shader.Find(universal ? "Universal Render Pipeline/Lit" : "Standard"));
            material.SetColor(universal ? "_BaseColor" : "_Color", colour);
            return material;
        }

        // Throws `others` red materials in every shape out of sight, one green chunk before the camera, and counts what is green and what is red.
        static IEnumerator Look(int others, System.Action<int, int> seen)
        {
            var camera = Camera.main;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 10f, -10f), Quaternion.LookRotation(new Vector3(0f, -1f, 1f)));
            camera.enabled = false;
            GameObject.Find("Ground").GetComponent<Renderer>().enabled = false;
            static void Throw(Material material, DebrisShape shape, Vector3 at, float size) => RuptureDebris.Emit(at, Quaternion.identity, Vector3.one * size, Vector3.zero, Vector3.zero, material, shape, 0f);
            for (int i = 0; i < others; i++)
            {
                var red = Painted(Color.red);
                foreach (DebrisShape shape in System.Enum.GetValues(typeof(DebrisShape))) Throw(red, shape, new Vector3(500f, 1f, 500f), 0.1f);
            }
            Throw(Painted(Color.green), DebrisShape.Chunk, Vector3.zero, 4f);
            yield return null;
            Time.timeScale = 0f;
            Color32[] pixels = null;
            // (A shader draws nothing in the first frame it is used in.)
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                TestScene.LateUpdate(RuptureDebris.Instance);
                pixels = TestScene.Picture(camera, 64, 64);
            }
            seen(pixels.Count(p => p.g > p.r + 25), pixels.Count(p => p.r > p.g + 25));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ItIsSeenInItsOwnColour([Values("Built-in", "Universal")] string pipeline, [Values(1, 30, 70)] int others)
        {
            if (pipeline == "Universal" && !TestScene.UseUniversal()) Assert.Ignore("This project has no Universal RP.");
            if (pipeline == "Built-in" && GraphicsSettings.currentRenderPipeline) Assert.Ignore("This project uses another pipeline.");
            ShaderUtil.allowAsyncCompilation = false;
            TestScene.WithGround();
            yield return new EnterPlayMode();
            ShaderUtil.allowAsyncCompilation = false;
            int green = 0, wrong = 0;
            yield return Look(others, (own, other) => (green, wrong) = (own, other));
            Assert.That(green, Is.GreaterThan(300), "a green chunk is seen as one");
            Assert.That(wrong, Is.Zero, "and none of it in the colour of another");
            // (One call has room for 64 materials, each in every shape. With more, and in other pipelines, it goes in batches.)
            Assert.That(RuptureDebris.InOneCall, Is.EqualTo(pipeline == "Universal" && others < 64));
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ItLandsOnTheGroundUnderATallStack()
        {
            TestScene.WithGround();
            // (Each is one more thing under the point that is not ground, for it can break.)
            for (int i = 0; i < 80; i++) TestScene.Cube($"Plate {i}", Vector3.up * (0.5f + i * 0.1f), new Vector3(2f, 0.05f, 2f)).AddComponent<BreakableObject>();
            yield return new EnterPlayMode();
            yield return new WaitForFixedUpdate();
            Assert.That(RuptureDebris.GroundAt(Vector3.up * 10f), Is.EqualTo(0f).Within(0.01f));
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheMaterialItIsThrownInStaysAsItWas()
        {
            TestScene.WithGround();
            var asset = Painted(Color.white);
            asset.enableInstancing = false;
            AssetDatabase.CreateAsset(asset, MaterialAsset);
            AssetDatabase.SaveAssetIfDirty(asset);
            yield return new EnterPlayMode();
            asset = AssetDatabase.LoadAssetAtPath<Material>(MaterialAsset);
            RuptureDebris.Burst(Vector3.up, Vector3.up, 10, asset);
            yield return TestScene.Frames(3);
            Assert.That(RuptureDebris.Active, Is.EqualTo(10));
            Assert.That(asset.enableInstancing, Is.False);
            Assert.That(EditorUtility.IsDirty(asset), Is.False, "there is nothing of it to save");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NothingOfItIsLeftInMemory()
        {
            TestScene.WithGround();
            yield return new EnterPlayMode();
            TestScene.Made = "Rupture debris";
            var material = Painted(Color.white);
            material.enableInstancing = false;
            for (int i = 0; i < 3; i++)
            {
                RuptureDebris.Burst(Vector3.up, Vector3.up, 10, material);
                yield return TestScene.Frames(3);
                Assert.That(TestScene.MadeMeshes, Is.GreaterThan(0));
                Object.Destroy(RuptureDebris.Instance.gameObject);
                yield return TestScene.Frames(2);
                Assert.That(TestScene.MadeMeshes, Is.Zero);
                Assert.That(Resources.FindObjectsOfTypeAll<Material>().Count(m => m != material && m.name == material.name), Is.Zero, "nor its copy of the material");
            }
            TestScene.Made = string.Empty;
            yield return new ExitPlayMode();
        }

        /// <summary>Crumbs that lie on something that begins to move fall to what is below it; those beside it and far above it stay.</summary>
        [UnityTest]
        public IEnumerator CrumbsFallWithWhatTheyLayOn()
        {
            TestScene.WithGround();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var grey = Painted(Color.grey);
            var under = Shelf(new Vector3(0.7f, 1.5f, 0f));
            Shelf(new Vector3(0.7f, 1.5f, 6f));
            Shelf(new Vector3(0.7f, 4.5f, 0f));
            Physics.SyncTransforms();
            foreach (var at in new[] { new Vector3(0f, 2.5f, 0f), new Vector3(0f, 2.5f, 6f), new Vector3(0f, 5.5f, 0f) })
                for (int i = 0; i < 8; i++) RuptureDebris.Emit(at + Vector3.right * (i * 0.2f), Quaternion.identity, Vector3.one * 0.1f, Vector3.zero, Vector3.zero, grey);
            yield return TestScene.Frames(40);
            var box = under.GetComponent<Collider>().bounds;
            Object.DestroyImmediate(under);
            RuptureDebris.LetGo(new List<Bounds> { box, new(new Vector3(20f, 1.5f, 0f), Vector3.one) });
            yield return TestScene.Frames(120);
            var lie = new List<(Vector3 at, Vector3 speed)>();
            RuptureDebris.Instance.Look(lie);
            Debug.Log($"SHAPE crumbs let go: {lie.Count(c => c.at.y < 0.3f)} on the ground, {lie.Count(c => c.at.y > 0.3f)} where they were");
            Assert.That(lie.Count(c => c.at.y < 0.3f && c.at.z < 3f), Is.EqualTo(8), "what lay on it is on the ground");
            Assert.That(lie.Count(c => Mathf.Abs(c.at.y - 2f) < 0.1f && c.at.z > 5f), Is.EqualTo(8), "what lay beside it stays");
            Assert.That(lie.Count(c => Mathf.Abs(c.at.y - 5f) < 0.1f), Is.EqualTo(8), "and so does what lay far over it");
            yield return new ExitPlayMode();
        }

        static GameObject Shelf(Vector3 at)
        {
            var shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shelf.transform.position = at;
            shelf.transform.localScale = new Vector3(2f, 1f, 1f);
            return shelf;
        }
    }
}
