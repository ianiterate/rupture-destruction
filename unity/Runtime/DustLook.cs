using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>What the dust and the chips Rupture makes itself look like: made in code, once, so that the package ships no texture or mesh for them.</summary>
    static class DustLook
    {
        const int DotSize = 64;     // pixels

        static Material puff, chip;
        static Texture2D dot;
        static Mesh wedge;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Disposal.Drop(ref puff);
            Disposal.Drop(ref chip);
            Disposal.Drop(ref dot);
            Disposal.Drop(ref wedge);
        }

        /// <summary>A soft round puff.</summary>
        internal static Material Puff
        {
            get
            {
                if (puff) return puff;
                if (!dot) dot = MakeDot();
                puff = Make("Rupture dust", dot);
                puff.renderQueue = (int)RenderQueue.Transparent;
                return puff;
            }
        }

        /// <summary>A chip, in the shades of its mesh.</summary>
        internal static Material Chip
        {
            get
            {
                if (!chip) chip = Make("Rupture chips", Texture2D.whiteTexture);
                return chip;
            }
        }

        /// <summary>A small uneven wedge.</summary>
        internal static Mesh Wedge
        {
            get
            {
                if (!wedge) wedge = MakeWedge();
                return wedge;
            }
        }

        // (From a material asset, not Shader.Find: a build keeps a shader only if something in it uses it.)
        static Material Make(string name, Texture texture)
        {
            var source = Resources.Load<Material>("RuptureDustMaterial");
            var made = source ? new Material(source) : new Material(Shader.Find("Sprites/Default"));
            made.name = name;
            made.mainTexture = texture;
            return made;
        }

        static Texture2D MakeDot()
        {
            var texture = new Texture2D(DotSize, DotSize, TextureFormat.RGBA32, true) { name = "Rupture dust", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[DotSize * DotSize];
            const float middle = (DotSize - 1) * 0.5f;
            for (int y = 0; y < DotSize; y++)
                for (int x = 0; x < DotSize; x++)
                {
                    float left = Mathf.Clamp01(1f - new Vector2(x - middle, y - middle).magnitude / (DotSize * 0.5f));
                    pixels[y * DotSize + x] = new Color(1f, 1f, 1f, left * left);
                }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        // Each face has its own shade, so it reads as a solid without being lit.
        static Mesh MakeWedge()
        {
            var corners = new[] { new Vector3(-0.5f, -0.3f, -0.4f), new Vector3(0.5f, -0.35f, -0.3f), new Vector3(0.1f, 0.4f, -0.5f), new Vector3(0f, -0.1f, 0.5f) };
            var faces = new[] { 0, 2, 1, 0, 1, 3, 1, 2, 3, 2, 0, 3 };
            var shades = new[] { 1f, 0.6f, 0.85f, 0.72f };
            var vertices = new Vector3[faces.Length];
            var colours = new Color[faces.Length];
            var triangles = new int[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                float shade = shades[i / 3];
                vertices[i] = corners[faces[i]];
                colours[i] = new Color(shade, shade, shade, 1f);
                triangles[i] = i;
            }

            var mesh = new Mesh { name = "Rupture chip", vertices = vertices, colors = colours, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
