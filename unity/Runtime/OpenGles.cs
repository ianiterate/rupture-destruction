using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>
    /// Whether the game draws through OpenGL ES, which is what a browser's WebGL is. Unity does two things there that hold up a frame: it makes a shader program for every
    /// size of instanced draw (see <see cref="InstancedSizes"/>), and it copies a whole buffer before it writes a part of one (see <see cref="Baked.MergedDraw"/>).
    /// </summary>
    static class OpenGles
    {
        static readonly bool here = SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLES3;

        static readonly bool sizesApart = here && SystemInfo.graphicsDeviceName.IndexOf("Apple", System.StringComparison.OrdinalIgnoreCase) < 0;

        /// <summary>For the tests: everything goes as in a browser.</summary>
        internal static bool Pretended { get; set; }

        /// <summary>Whether it does.</summary>
        internal static bool InUse => here || Pretended;

        /// <summary>Whether Unity makes another shader program for each size of instanced draw: it does, but on Apple's graphics cards, where one serves all.</summary>
        internal static bool SizesApart => sizesApart || Pretended;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Pretended = false;
    }
}
