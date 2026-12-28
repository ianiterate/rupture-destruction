using System.Linq;
using NUnit.Framework;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>What the Editor shows before the game plays: the pieces of an object in its place, and what the pieces of a building make.</summary>
    public class PreviewTests
    {
        [SetUp]
        public void WaitForShaders() => ShaderUtil.allowAsyncCompilation = false;

        [TearDown]
        public void PutBack()
        {
            ShaderUtil.allowAsyncCompilation = true;
            TestScene.UseBuiltIn();
        }

        // What is drawn with a camera's name on it is seen by no other: a new one for each picture.
        static Camera NewCamera()
        {
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.position = Vector3.back * 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            return camera;
        }

        static int Seen(Color32[] picture) => picture.Count(p => p.r + p.g + p.b > 30);

        static int Orange(Color32[] picture) => picture.Count(p => p.r > 60 && p.r > p.b * 2);

        /// <summary>The preview of an object that breaks stands in its place: closed it looks like the object, torn apart it is wider and shows its cut faces.</summary>
        /// <param name="universal">Whether it is drawn by the Universal Render Pipeline, or by the built-in one.</param>
        [Test]
        public void AnObjectIsShownTornApartInItsPlace([Values(false, true)] bool universal)
        {
            TestScene.Empty();
            if (universal && !TestScene.UseUniversal()) Assert.Ignore("the project has no Universal Render Pipeline");
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            var one = TestScene.Breakable(Vector3.zero, 12);
            var drawn = one.GetComponent<Renderer>();
            int whole = Seen(TestScene.Picture(NewCamera(), 128, 128));
            Assert.That(whole, Is.GreaterThan(500), "the object itself");

            var preview = new BrokenPreview(one);
            preview.Rebuild();
            Assert.That(preview.IsEmpty, Is.False);
            preview.HideObject();
            Assert.That(drawn.forceRenderingOff, Is.True);
            Assert.That(Seen(TestScene.Picture(NewCamera(), 128, 128)), Is.Zero, "the object is not drawn, and nothing is in its place yet");

            var camera = NewCamera();
            preview.Draw(0.001f, camera);
            Assert.That(Seen(TestScene.Picture(camera, 128, 128)), Is.EqualTo(whole).Within(whole * 0.03f), "closed: as the object");
            camera = NewCamera();
            preview.Draw(1f, camera);
            var torn = TestScene.Picture(camera, 128, 128);
            Assert.That(Seen(torn), Is.GreaterThan(whole * 1.2f), "torn apart");
            Assert.That(Orange(torn), Is.GreaterThan(whole / 20), "with its cut faces in orange");

            preview.Drop();
            Assert.That(drawn.forceRenderingOff, Is.False);
            Assert.That(Seen(TestScene.Picture(NewCamera(), 128, 128)), Is.EqualTo(whole), "and the object is back");
        }

        /// <summary>A building's Inspector says what its pieces make: how many joints, what nothing holds, and what has no thickness.</summary>
        [Test]
        public void ABuildingsPiecesAreSummedUp()
        {
            TestScene.Empty();
            var building = SampleBuilding.Create(Vector3.zero);
            var parts = new BuildingParts(building);
            Assert.That(parts.elements.Count, Is.GreaterThan(10));
            Assert.That(parts.boxes.Count, Is.EqualTo(parts.elements.Count));
            Assert.That(parts.byMaterial.Values.Sum(m => m.count), Is.EqualTo(parts.elements.Count));
            Assert.That(parts.byMaterial.Values.Sum(m => m.mass), Is.EqualTo(parts.Mass).Within(parts.Mass * 1e-4f));
            Assert.That(parts.loose, Is.Empty);
            Assert.That(parts.flat, Is.Empty);
            Assert.That(parts.HasMoved(building), Is.False);

            var far = TestScene.Cube("Far", new Vector3(100f, 20f, 0f), Vector3.one, building.transform);
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.transform.SetParent(building.transform, false);
            Assert.That(parts.HasMoved(building), Is.True);
            parts = new BuildingParts(building);
            Assert.That(parts.loose.Select(parts.ObjectOf), Does.Contain(far));
            Assert.That(parts.flat.Select(parts.ObjectOf), Is.EqualTo(new[] { sheet }));
            far.transform.position += Vector3.up * 0.01f;
            Assert.That(parts.HasMoved(building), Is.True);
        }

        /// <summary>The components that have something to try or to show have an Inspector of their own, all others the common one.</summary>
        [Test]
        public void EveryComponentHasItsInspector()
        {
            TestScene.Empty();
            static string InspectorOf<T>()
                where T : Component
            {
                var inspector = UnityEditor.Editor.CreateEditor(new GameObject(typeof(T).Name).AddComponent<T>());
                string name = inspector.GetType().Name;
                Object.DestroyImmediate(inspector);
                return name;
            }

            Assert.That(InspectorOf<RuptureBomb>(), Is.EqualTo("RuptureBombEditor"));
            Assert.That(InspectorOf<RuptureHeater>(), Is.EqualTo("RuptureHeaterEditor"));
            Assert.That(InspectorOf<RuptureCutter>(), Is.EqualTo("RuptureCutterEditor"));
            Assert.That(InspectorOf<RuptureActivator>(), Is.EqualTo("RuptureActivatorEditor"));
            Assert.That(InspectorOf<RuptureRecorder>(), Is.EqualTo("RuptureRecorderEditor"));
            Assert.That(InspectorOf<MeltableObject>(), Is.EqualTo("MeltableObjectEditor"));
            Assert.That(InspectorOf<RuptureBlade>(), Is.EqualTo("RuptureComponentEditor"));
            Assert.That(InspectorOf<RuptureWind>(), Is.EqualTo("RuptureComponentEditor"));
        }

        /// <summary>A colour laid over a mesh covers that mesh, in the colour it is given, and nothing beside it.</summary>
        [Test]
        public void AColourCoversOnlyWhatItIsLaidOver()
        {
            const int Side = 32;
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var target = new RenderTexture(Side, Side, 24, RenderTextureFormat.ARGB32);
            var picture = new Texture2D(Side, Side, TextureFormat.RGBA32, false);
            RenderTexture.active = target;
            GL.PushMatrix();
            GL.LoadProjectionMatrix(Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
            GL.modelview = Matrix4x4.Translate(Vector3.back * 5f);
            GL.Clear(true, true, Color.black);
            // (Over the left half of the picture. The colour is solid: as a box's, it covers for half of that.)
            PreviewDraw.Cover(box.GetComponent<MeshFilter>().sharedMesh, 0, Matrix4x4.TRS(Vector3.left * 0.5f, Quaternion.identity, new Vector3(1f, 2f, 1f)), Color.red);
            PreviewDraw.Cover(box.GetComponent<MeshFilter>().sharedMesh, -1, Matrix4x4.identity, Color.red);
            GL.PopMatrix();
            picture.ReadPixels(new Rect(0f, 0f, Side, Side), 0, 0);
            RenderTexture.active = null;
            var pixels = picture.GetPixels32();
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(box);
            for (int i = 0; i < pixels.Length; i++)
            {
                bool left = i % Side < Side / 2;
                Assert.That(pixels[i].r, left ? Is.InRange(80, 200) : Is.LessThan(5), $"pixel {i % Side} {i / Side}");
                Assert.That(pixels[i].g + pixels[i].b, Is.LessThan(10), $"pixel {i % Side} {i / Side}");
            }
        }
    }
}
