using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>Draws the glow of hot things over them, whatever their own materials are.</summary>
    static class HeatGlow
    {
        /// <summary>Colder than this nothing glows, degrees C.</summary>
        internal const float From = 480f;

        /// <summary>The set of texture coordinates that holds how hot each point of a mesh is, and after it where it lay at first.</summary>
        internal const int Channel = 7;

        static readonly int HeatId = Shader.PropertyToID("_Heat"), StrengthId = Shader.PropertyToID("_Strength"), CrustId = Shader.PropertyToID("_Crust");
        static readonly int GrainId = Shader.PropertyToID("_Grain"), MeltsId = Shader.PropertyToID("_Melts");
        static Material material;
        static MaterialPropertyBlock block;
        static bool missing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Disposal.Drop(ref material);
            missing = false;
        }

        /// <summary>The dark crust on what has been molten.</summary>
        internal struct Crust
        {
            /// <summary>How much of it: 0 none, 1 as on a melt.</summary>
            public float much;

            /// <summary>How large its plates are, m.</summary>
            public float plates;

            /// <summary>Where what it lies on melts, degrees C: it begins to form a little under that.</summary>
            public float melts;
        }

        /// <summary>How something glows.</summary>
        internal struct Look
        {
            /// <summary>How hot all of it is at least, degrees C.</summary>
            public float heat;

            /// <summary>How brightly it glows: 1 as usual.</summary>
            public float strength;

            /// <summary>The layer it is drawn in.</summary>
            public int layer;

            /// <summary>The only camera that sees it, or none for all.</summary>
            public Camera camera;

            /// <summary>The crust that forms on it as it cools. Nothing given: none.</summary>
            public Crust crust;
        }

        static bool Ready()
        {
            if (material) return true;
            if (missing) return false;
            var shader = Resources.Load<Shader>("RuptureGlow");
            missing = !shader || !shader.isSupported;
            if (missing) return false;
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            block ??= new MaterialPropertyBlock();
            return true;
        }

        /// <summary>Draws the glow of one part of a mesh for this frame.</summary>
        /// <param name="mesh">The mesh, with its heat in <see cref="Channel"/> or without.</param>
        /// <param name="sub">Which part of it.</param>
        /// <param name="matrix">Where it stands.</param>
        /// <param name="look">How it glows.</param>
        internal static void Draw(Mesh mesh, int sub, Matrix4x4 matrix, Look look)
        {
            if ((look.strength <= 0f && look.crust.much <= 0f) || !Ready()) return;
            block.SetFloat(CrustId, look.crust.much);
            block.SetFloat(GrainId, look.crust.plates);
            block.SetFloat(MeltsId, look.crust.melts);
            block.SetFloat(HeatId, look.heat);
            block.SetFloat(StrengthId, look.strength);
            var how = new RenderParams(material) { layer = look.layer, camera = look.camera, matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            Graphics.RenderMesh(how, mesh, sub, matrix);
        }
    }
}
