using Godot;
using UnityEngine;
using RS = Godot.RenderingServer;

namespace Rupture;

static class HeatGlow
{
    /// <summary>Colder than this nothing glows, degrees C.</summary>
    internal const float From = 480f;

    /// <summary>The set of texture coordinates that holds how hot each point of a mesh is, and after it where it lay at first.</summary>
    internal const int Channel = 7;

    static ShaderMaterial look;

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

        /// <summary>Unity's own way to show it to one camera only.</summary>
        public UnityEngine.Camera camera;

        /// <summary>The crust that forms on it as it cools. Nothing given: none.</summary>
        public Crust crust;
    }

    internal static void Forget() { look?.Dispose(); look = null; }

    internal static void Draw(UnityEngine.Mesh mesh, int sub, Matrix4x4 matrix, Look how)
    {
        if (how.strength <= 0f && how.crust.much <= 0f) return;
        look ??= new ShaderMaterial { Shader = Looks.Shader("glow"), RenderPriority = 1 };
        var one = Drawn.Now(mesh, sub, look, UnityEngine.Rendering.ShadowCastingMode.Off, matrix);
        RS.InstanceGeometrySetShaderParameter(one, "heat", how.heat);
        RS.InstanceGeometrySetShaderParameter(one, "strength", how.strength);
        RS.InstanceGeometrySetShaderParameter(one, "crust", new Godot.Vector3(how.crust.much, how.crust.plates, how.crust.melts));
    }
}
