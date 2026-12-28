using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>
    /// Draws marks and cracks over whatever a thing is drawn with. On what is solid one only darkens and brightens what is there,
    /// so the surface's own light, shadow and colour stay in it, under every render pipeline. In glass it is a picture of its own.
    /// </summary>
    static class MarkDrawing
    {
        /// <summary>The ways there are to draw them: which part of a mesh, and which material.</summary>
        internal const int MarkOnSolid = 0, MarkInGlass = 1, CrackInSolid = 2, CrackInGlass = 3;

        const float LightLasts = 1f;        // s, that the sun is not looked for again
        const int OverSolid = (int)RenderQueue.Transparent - 40, OverGlass = (int)RenderQueue.Transparent + 1;

        static readonly int SunId = Shader.PropertyToID("_RuptureSun"), LightId = Shader.PropertyToID("_RuptureLight");
        static readonly int FromId = Shader.PropertyToID("_From"), ToId = Shader.PropertyToID("_To"), CullId = Shader.PropertyToID("_Cull"), GlassId = Shader.PropertyToID("_Glass");
        static readonly Material[] materials = new Material[4];
        static readonly bool[] missing = new bool[4];

        static Light sun;
        static float sunUntil;
        static int litIn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            for (int i = 0; i < materials.Length; i++) Disposal.Drop(ref materials[i]);
            sun = null;
            sunUntil = 0f;
            litIn = -1;
            System.Array.Clear(missing, 0, missing.Length);
        }

        /// <summary>The material that marks or cracks are drawn with.</summary>
        /// <param name="sub">Which way they are drawn.</param>
        /// <returns>Null where there is none (its shader does not run here).</returns>
        internal static Material MaterialOf(int sub) => Ready(sub) ? materials[sub] : null;

        /// <summary>Makes the materials for cracks now: the first crack comes with a blow, when there is no time for that.</summary>
        internal static void Prepare()
        {
            for (int sub = CrackInSolid; sub <= CrackInGlass; sub++) MaterialOf(sub);
        }

        /// <summary>Draws one part of a mesh of marks or cracks for this frame.</summary>
        /// <param name="mesh">The mesh.</param>
        /// <param name="sub">Which part: the way it is drawn.</param>
        /// <param name="at">Where it is.</param>
        /// <param name="layer">The layer it is drawn in.</param>
        internal static void Draw(Mesh mesh, int sub, Matrix4x4 at, int layer)
        {
            if (Ready(sub)) Graphics.RenderMesh(new RenderParams(materials[sub]) { layer = layer, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, mesh, sub, at);
        }

        /// <summary>The marks have another look from now on. (The same materials get it: merged rubble is drawn with them too.)</summary>
        internal static void Renew()
        {
            for (int sub = MarkOnSolid; sub <= MarkInGlass; sub++)
            {
                missing[sub] = false;
                if (materials[sub]) Dress(sub);
            }
        }

        static bool Ready(int sub)
        {
            if (!materials[sub] && !missing[sub]) Dress(sub);
            return !missing[sub];
        }

        static void Dress(int sub)
        {
            var source = SourceOf(sub);
            missing[sub] = !source || !source.shader.isSupported;
            if (missing[sub]) return;
            bool glass = sub is MarkInGlass or CrackInGlass;
            if (glass) Mix(ref materials[sub], source, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, sub == MarkInGlass ? OverGlass : OverGlass - 1);
            else Mix(ref materials[sub], source, BlendMode.DstColor, BlendMode.SrcColor, sub == MarkOnSolid ? OverSolid : OverSolid - 1);
            materials[sub].SetFloat(CullId, (float)(sub == MarkOnSolid ? CullMode.Back : CullMode.Off));
            materials[sub].SetFloat(GlassId, glass ? 1f : 0f);
        }

        static Material SourceOf(int sub)
        {
            if (sub >= CrackInSolid) return Resources.Load<Material>("RuptureCracksMaterial");
            var own = RuptureMarks.Sheet;
            return own ? own : Resources.Load<Material>("RuptureMarksMaterial");
        }

        static void Mix(ref Material one, Material source, BlendMode from, BlendMode to, int queue)
        {
            if (!one) one = new Material(source) { name = "Rupture marks", hideFlags = HideFlags.HideAndDontSave };
            one.shader = source.shader;
            one.CopyPropertiesFromMaterial(source);
            one.SetFloat(FromId, (float)from);
            one.SetFloat(ToId, (float)to);
            one.renderQueue = queue;
        }

        /// <summary>Every frame: where the light comes from, for the hollows in a mark, and how bright it is, for the cracks in glass.</summary>
        internal static void FollowLight()
        {
            if (litIn == Time.frameCount) return;
            litIn = Time.frameCount;
            if (Time.unscaledTime >= sunUntil || Time.unscaledTime < sunUntil - LightLasts)
            {
                sunUntil = Time.unscaledTime + LightLasts;
                sun = FindSun();
            }

            bool shines = sun && sun.isActiveAndEnabled && sun.intensity > 0f;
            Vector3 from = shines ? -sun.transform.forward : Vector3.up;
            Shader.SetGlobalVector(SunId, new Vector4(from.x, from.y, from.z, shines ? 1f : 0.35f));
            Shader.SetGlobalVector(LightId, Brightness(shines));
        }

        static Light FindSun()
        {
            if (RenderSettings.sun) return RenderSettings.sun;
            Light best = null;
            foreach (var light in Object.FindObjectsByType<Light>())
                if (light.type == LightType.Directional && (!best || light.intensity > best.intensity)) best = light;
            return best;
        }

        // How bright white is here, about. (The High Definition pipeline tells its light in lux and brings the picture to a middling grey itself.)
        static Color Brightness(bool shines)
        {
            if (RupturePipeline.Current == RenderPipelineKind.HighDefinition) return Color.white * 0.6f;
            var sky = RenderSettings.ambientProbe;
            var white = new Color(sky[0, 0], sky[1, 0], sky[2, 0]) * RenderSettings.ambientIntensity;
            if (shines) white += sun.color.linear * (sun.intensity * 0.6f);
            return new Color(Mathf.Clamp(white.r, 0.04f, 1.2f), Mathf.Clamp(white.g, 0.04f, 1.2f), Mathf.Clamp(white.b, 0.04f, 1.2f));
        }
    }
}
