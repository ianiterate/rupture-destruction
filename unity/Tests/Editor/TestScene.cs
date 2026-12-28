using System.Collections;
using System.Linq;
using System.Reflection;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Tests
{
    /// <summary>What the tests build their scenes from, how they wait, and how they look at what is drawn.</summary>
    static class TestScene
    {
        const string Pipeline = "Assets/RuptureTest_Pipeline.asset", Renderer = "Assets/RuptureTest_Renderer.asset";
        static readonly int[] Line = { 0, 1, 1, 2 };

        /// <summary>A new scene with nothing in it.</summary>
        internal static void Empty() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        /// <summary>A new scene with a camera, a sun and a slab of ground, whose top is at height 0.</summary>
        internal static GameObject WithGround(float wide = 300f, float deep = 300f)
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            return Cube("Ground", Vector3.down * 0.5f, new Vector3(wide, 1f, deep));
        }

        /// <summary>Unity's own cube, at a place and of a size.</summary>
        internal static GameObject Cube(string name, Vector3 at, Vector3 size, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            return go;
        }

        /// <summary>A cube as a model file can bring it in: made of quads, or with two loose lines beside its triangles.</summary>
        /// <param name="kind">Quads or lines.</param>
        internal static Mesh Imported(MeshTopology kind)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(go);
            if (kind == MeshTopology.Lines)
            {
                mesh.subMeshCount = 2;
                mesh.SetIndices(Line, MeshTopology.Lines, 1);
                return mesh;
            }
            // (The two triangles of a side share the first corner and the third.)
            var corners = mesh.triangles;
            mesh.SetIndices(corners.Where((_, i) => i % 6 != 3 && i % 6 != 4).ToArray(), MeshTopology.Quads, 0);
            return mesh;
        }

        /// <summary>A part of a building to be baked: a box whose mesh has its real size.</summary>
        internal static GameObject Part(GameObject root, string name, Vector3 centre, Vector3 size) =>
            Part(root, name, centre, SampleParts.BoxMesh(root.name + name, size));

        /// <summary>A part of a building to be baked, of any shape.</summary>
        internal static GameObject Part(GameObject root, string name, Vector3 centre, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = centre;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            return go;
        }

        /// <summary>A cube of one metre that breaks into loose pieces.</summary>
        internal static BreakableObject Breakable(Vector3 at, int pieces = 10, bool cutAhead = false)
        {
            var go = Cube("Breakable", at, Vector3.one);
            go.SetActive(false);
            var one = go.AddComponent<BreakableObject>();
            one.pieces = pieces; one.holdTogether = false; one.cutAhead = cutAhead;
            go.SetActive(true);
            return one;
        }

        /// <summary>A post of two bones, 0.4 m square and 2 m high, that breaks: its lower half follows one bone, its upper half the other.</summary>
        /// <param name="lower">The bone below.</param>
        /// <param name="upper">The bone above.</param>
        /// <param name="upperOnLower">Whether the upper bone hangs from the lower one, or both from the post.</param>
        /// <param name="set">What to set before it starts.</param>
        /// <returns>The post.</returns>
        internal static BreakableObject Post(out Transform lower, out Transform upper, bool upperOnLower, System.Action<BreakableObject> set)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(cube);
            var vertices = mesh.vertices;
            var weights = new BoneWeight[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = Vector3.Scale(vertices[i], new Vector3(0.4f, 2f, 0.4f));
                weights[i] = new BoneWeight { boneIndex0 = vertices[i].y > 0f ? 1 : 0, weight0 = 1f };
            }
            mesh.vertices = vertices; mesh.boneWeights = weights; mesh.RecalculateBounds();

            var post = new GameObject("Post");
            lower = new GameObject("Lower").transform;
            lower.SetParent(post.transform, false);
            lower.localPosition = Vector3.down * 0.5f;
            upper = new GameObject("Upper").transform;
            upper.SetParent(upperOnLower ? lower : post.transform, false);
            upper.localPosition = Vector3.up * (upperOnLower ? 1f : 0.5f);
            var place = post.transform.localToWorldMatrix;
            mesh.bindposes = new[] { lower.worldToLocalMatrix * place, upper.worldToLocalMatrix * place };
            post.SetActive(false);
            var skin = post.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh; skin.bones = new[] { lower, upper }; skin.rootBone = lower;
            skin.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            var one = post.AddComponent<BreakableObject>();
            set(one);
            post.SetActive(true);
            return one;
        }

        /// <summary>Waits by the game's own time.</summary>
        internal static IEnumerator Seconds(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }

        /// <summary>Waits a number of frames.</summary>
        internal static IEnumerator Frames(int count) { for (int i = 0; i < count; i++) yield return null; }

        /// <summary>Waits a number of physics steps. (To a test like these a WaitForFixedUpdate is a frame, as anything it yields.)</summary>
        internal static IEnumerator Steps(int count)
        {
            double until = Time.fixedTimeAsDouble + ((count - 0.5) * Time.fixedDeltaTime);
            while (Time.fixedTimeAsDouble < until) yield return null;
        }

        /// <summary>Waits until no more settled rubble is merged. That goes on beside the game, so on a busy machine the last of it comes a little later.</summary>
        internal static IEnumerator Merged(BakedBuilding building)
        {
            int so;
            do
            {
                so = building.bodies.MergedUses;
                yield return Frames(240);
            }
            while (building.bodies.MergedUses != so || RubbleField.InFlight > 0);
        }

        /// <summary>The meshes in memory that were made in code, whether anything still uses them or not.</summary>
        internal static int MadeMeshes => Resources.FindObjectsOfTypeAll<Mesh>().Count(m => !AssetDatabase.Contains(m) && m.name.StartsWith(Made, System.StringComparison.Ordinal));

        /// <summary>What the names of the meshes begin with that <see cref="MadeMeshes"/> counts.</summary>
        internal static string Made { get; set; } = string.Empty;

        /// <summary>
        /// Draws with the Universal Render Pipeline from here on (by its name: the package does not need it).
        /// Undone by <see cref="UseBuiltIn"/>.
        /// </summary>
        /// <returns>False if this project does not have it.</returns>
        internal static bool UseUniversal()
        {
            if (GraphicsSettings.currentRenderPipeline) return true;
            const string Space = "UnityEngine.Rendering.Universal.", Assembly = ", Unity.RenderPipelines.Universal.Runtime";
            var kind = System.Type.GetType(Space + "UniversalRenderPipelineAsset" + Assembly);
            if (kind == null) return false;
            var renderer = ScriptableObject.CreateInstance(System.Type.GetType(Space + "UniversalRendererData" + Assembly));
            AssetDatabase.CreateAsset(renderer, Renderer);
            var create = kind.GetMethod("Create", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var pipeline = (RenderPipelineAsset)create.Invoke(null, new object[] { renderer });
            AssetDatabase.CreateAsset(pipeline, Pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            return true;
        }

        /// <summary>Draws as the project did before <see cref="UseUniversal"/>.</summary>
        internal static void UseBuiltIn()
        {
            if (GraphicsSettings.defaultRenderPipeline && AssetDatabase.GetAssetPath(GraphicsSettings.defaultRenderPipeline) == Pipeline) GraphicsSettings.defaultRenderPipeline = null;
            AssetDatabase.DeleteAsset(Pipeline);
            AssetDatabase.DeleteAsset(Renderer);
        }

        /// <summary>What a camera sees now.</summary>
        internal static Color32[] Picture(Camera camera, int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            // (A shader that is not compiled yet is drawn in cyan.)
            bool later = UnityEditor.ShaderUtil.allowAsyncCompilation;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            camera.Render();
            UnityEditor.ShaderUtil.allowAsyncCompilation = later;
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            RenderTexture.active = target;
            picture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            var pixels = picture.GetPixels32();
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
            return pixels;
        }

        /// <summary>Has a component do its part of a frame now, while the game stands still.</summary>
        internal static void LateUpdate(MonoBehaviour one) =>
            one.GetType().GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(one, null);
    }
}
