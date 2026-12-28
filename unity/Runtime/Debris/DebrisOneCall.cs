using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using static Rupture.NativeRoom;

namespace Rupture
{
    /// <summary>
    /// Draws all debris in two calls, the near pieces with shadows and the far ones without: where each piece is comes from a
    /// buffer, and its texture from an atlas that every material is painted into once. Universal Render Pipeline only.
    /// </summary>
    sealed class DebrisOneCall : IDebrisDrawing
    {
        const int Across = 8, Pixels = 256;             // 64 materials, a patch of 256 pixels each
        const float Patch = 1f / Across;
        const float Inset = 0.3f;                       // of a patch: pieces show its middle, clear of the patches beside it at any distance
        static readonly int MatrixId = Shader.PropertyToID("_RuptureDebrisMatrix"), DataId = Shader.PropertyToID("_RuptureDebrisData"), BaseId = Shader.PropertyToID("_RuptureDebrisBase");

        readonly int room;
        readonly Material fromAtlas;
        readonly RenderTexture atlas;
        readonly Mesh mesh;
        readonly GraphicsBuffer placeBuffer, lookBuffer;
        readonly MaterialPropertyBlock nearProps = new(), farProps = new();
        readonly Dictionary<Material, int> patchOf = new();
        readonly List<Vector4> looks = new();           // per kind: the corner of its patch, the size of a patch, its shape
        NativeArray<Matrix4x4> places;                  // the near pieces from the front, the far ones from the back
        NativeArray<Vector4> look;
        int nearCount, farCount;

        /// <summary>Initializes a new instance of the <see cref="DebrisOneCall"/> class.</summary>
        /// <param name="source">The material that draws from the buffers.</param>
        /// <param name="shapes">The meshes to draw.</param>
        /// <param name="most">Most pieces in a frame.</param>
        DebrisOneCall(Material source, DebrisShapes shapes, int most)
        {
            room = most + 2;                            // (and the two that warm it up)
            fromAtlas = new Material(source) { enableInstancing = true, hideFlags = HideFlags.HideAndDontSave };
            atlas = new RenderTexture(Across * Pixels, Across * Pixels, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            { name = "Rupture debris atlas", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
            atlas.Create();
            var was = RenderTexture.active;
            RenderTexture.active = atlas; GL.Clear(false, true, new Color(0.5f, 0.5f, 0.5f, 1f)); RenderTexture.active = was;
            mesh = shapes.Together();
            placeBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, room, 64);
            lookBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, room, 16);
            places = Room<Matrix4x4>(room); look = Room<Vector4>(room);
            fromAtlas.SetTexture("_BaseMap", atlas);
            fromAtlas.SetBuffer(MatrixId, placeBuffer); fromAtlas.SetBuffer(DataId, lookBuffer);
        }

        /// <summary>Sets it up, if it can be used here.</summary>
        /// <param name="shapes">The meshes to draw.</param>
        /// <param name="most">Most pieces in a frame.</param>
        /// <returns>Null: not in this render pipeline, or not on this graphics card.</returns>
        internal static DebrisOneCall TryMake(DebrisShapes shapes, int most)
        {
            // (Asked of the pipeline, not of the shader: with the Universal package installed the shader counts as supported in
            // the Built-in pipeline as well, and draws nothing there.)
            if (RupturePipeline.Current != RenderPipelineKind.Universal || !SystemInfo.supportsInstancing || !SystemInfo.supportsComputeShaders) return null;
            // (A material asset, not the bare shader: a build keeps a shader's instancing only if a material in it asks for it.)
            var source = Resources.Load<Material>("RuptureDebrisMaterial");
            return source && source.shader && source.shader.isSupported ? new DebrisOneCall(source, shapes, most) : null;
        }

        /// <inheritdoc />
        public bool Learn(Material material, DebrisShape shape)
        {
            if (!patchOf.TryGetValue(material, out int patch))
            {
                patch = patchOf.Count;
                if (patch >= Across * Across) return false;
                patchOf[material] = patch;
                Paint(patch, material);
            }
            looks.Add(new Vector4((patch % Across + Inset) * Patch, 1f - (patch / Across + 1) * Patch + Inset * Patch, Patch, (int)shape));
            return true;
        }

        /// <inheritdoc />
        public void Add(int kind, Matrix4x4 place, bool near)
        {
            int at = near ? nearCount++ : room - ++farCount;
            places[at] = place; look[at] = looks[kind];
        }

        /// <inheritdoc />
        public void AddOneOfEach(Matrix4x4 place)
        {
            // (All kinds are drawn alike: one near and one far prepares them all.)
            if (looks.Count == 0) return;
            Add(0, place, near: true); Add(0, place, near: false);
        }

        /// <inheritdoc />
        public int Draw(Vector3 eye)
        {
            int farStart = room - farCount;
            if (nearCount > 0) { placeBuffer.SetData(places, 0, 0, nearCount); lookBuffer.SetData(look, 0, 0, nearCount); }
            if (farCount > 0) { placeBuffer.SetData(places, farStart, farStart, farCount); lookBuffer.SetData(look, farStart, farStart, farCount); }
            var how = new RenderParams(fromAtlas) { worldBounds = new Bounds(eye, Vector3.one * 4000f), receiveShadows = true };
            int calls = Submit(how, 0, nearCount, nearProps, ShadowCastingMode.On) + Submit(how, farStart, farCount, farProps, ShadowCastingMode.Off);
            nearCount = farCount = 0;
            return calls;
        }

        int Submit(RenderParams how, int start, int count, MaterialPropertyBlock props, ShadowCastingMode shadows)
        {
            if (count == 0) return 0;
            props.SetInteger(BaseId, start);
            how.matProps = props; how.shadowCastingMode = shadows;
            // (Not an indirect draw: Unity does not double those for the second eye of a headset.)
            Graphics.RenderMeshPrimitives(how, mesh, 0, count);
            return 1;
        }

        // A material gets a patch of the atlas: its own texture, in its colour.
        void Paint(int patch, Material material)
        {
            Texture texture = RupturePipeline.TextureOf(material);
            if (!texture) texture = Texture2D.whiteTexture;
            Color tint = RupturePipeline.ColourOf(material);
            var was = RenderTexture.active;
            RenderTexture.active = atlas;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, atlas.width, atlas.height, 0);
            // (The built-in texture drawing doubles the colour it is given: half is neutral.)
            var place = new Rect(patch % Across * Pixels, patch / Across * Pixels, Pixels, Pixels);
            Graphics.DrawTexture(place, texture, new Rect(0, 0, 1, 1), 0, 0, 0, 0, new Color(tint.r * 0.5f, tint.g * 0.5f, tint.b * 0.5f, 0.5f));
            GL.PopMatrix();
            RenderTexture.active = was;
            atlas.GenerateMips();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            placeBuffer.Dispose(); lookBuffer.Dispose();
            if (places.IsCreated) places.Dispose();
            if (look.IsCreated) look.Dispose();
            atlas.Release();
            Disposal.Destroy(atlas); Disposal.Destroy(fromAtlas); Disposal.Destroy(mesh);
        }
    }
}
