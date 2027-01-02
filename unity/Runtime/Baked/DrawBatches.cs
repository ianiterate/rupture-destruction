using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>
    /// Things to be drawn, gathered by what they look like: every part of a mesh in one material goes in one call, wherever it
    /// stands. They are found by number, which costs far less for each piece than looking them up by mesh.
    /// </summary>
    sealed class DrawBatches
    {
        // One draw: a part of a mesh in one material, with or without shadow, wherever it stands.
        sealed class Batch
        {
            public Mesh mesh;
            public int sub, material;
            public bool shadow;
            public readonly List<Matrix4x4> at = new();
        }

        readonly Dictionary<long, Batch> batches = new();

        /// <summary>For the tests: draws instanced what stands alone too.</summary>
        internal static bool AlwaysInstanced { get; set; }

        /// <summary>How many calls of the last <see cref="Submit(Material[], ShadowCastingMode, int, bool, Matrix4x4)"/> were for one thing, drawn without instancing.</summary>
        internal int Singles { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AlwaysInstanced = false;

        /// <summary>Nothing is to be drawn any more. (What was drawn before is remembered: it is likely to come again.)</summary>
        internal void Clear()
        {
            foreach (var batch in batches.Values) batch?.at.Clear();
        }

        /// <summary>One more thing to draw.</summary>
        /// <param name="key">Its number: another for every mesh, part of it, material and way it casts shadows.</param>
        /// <param name="mesh">What it is drawn from. One with no mesh or no material draws nothing.</param>
        /// <param name="sub">Which part of the mesh.</param>
        /// <param name="material">Its number in <paramref name="materials"/>.</param>
        /// <param name="shadow">Whether it casts one.</param>
        /// <param name="materials">The materials to draw with, as they are handed to Submit later.</param>
        /// <param name="matrix">Where it stands.</param>
        internal void Add(long key, Mesh mesh, int sub, int material, bool shadow, Material[] materials, Matrix4x4 matrix)
        {
            if (!batches.TryGetValue(key, out var batch))
            {
                // A part with no mesh or no material is found once, and draws nothing from then on.
                bool drawn = mesh && material >= 0 && material < materials.Length && materials[material];
                batches[key] = batch = drawn ? new Batch { mesh = mesh, sub = sub, material = material, shadow = shadow } : null;
            }
            batch?.at.Add(matrix);
        }

        /// <summary>
        /// Draws it all. One thing alone is not drawn instanced: on WebGL2 every instanced call sends some 7.6 KB, however few things
        /// it draws. Not in the Built-in pipeline: there a single draw is lit by every lamp and an instanced one only by the sun, so a
        /// piece would change its looks whenever another of its kind came or went.
        /// </summary>
        /// <param name="materials">The materials to draw with.</param>
        /// <param name="shadows">How what casts a shadow does that.</param>
        /// <param name="layer">The layer it is on.</param>
        /// <param name="bothWays">Each kind instanced and by itself as well: what is prepared on the graphics card differs between the two.</param>
        /// <param name="speck">Where the one by itself goes.</param>
        /// <returns>How many calls that took.</returns>
        internal int Submit(Material[] materials, ShadowCastingMode shadows, int layer, bool bothWays = false, Matrix4x4 speck = default)
        {
            int calls = 0;
            Singles = 0;
            bool mayBeSingle = GraphicsSettings.currentRenderPipeline && !AlwaysInstanced;
            foreach (var batch in batches.Values)
            {
                if (batch == null || batch.at.Count == 0) continue;
                var rp = new RenderParams(materials[batch.material])
                    { shadowCastingMode = batch.shadow ? shadows : ShadowCastingMode.Off, receiveShadows = true, layer = layer };
                calls += Submit(batch, rp, mayBeSingle && !bothWays);
                if (!bothWays) continue;
                if (mayBeSingle) Graphics.RenderMesh(rp, batch.mesh, batch.sub, speck);
                InstancedSizes.Warm(rp, batch.mesh, batch.sub, speck);
            }
            return calls;
        }

        int Submit(Batch batch, RenderParams rp, bool mayBeSingle)
        {
            int calls = 0, count;
            for (int at = 0; at < batch.at.Count; at += count)
            {
                count = InstancedSizes.Next(batch.at.Count - at);
                if (count == 1 && mayBeSingle) { Graphics.RenderMesh(rp, batch.mesh, batch.sub, batch.at[at]); Singles++; }
                else Graphics.RenderMeshInstanced(rp, batch.mesh, batch.sub, batch.at, count, at);
                calls++;
            }
            return calls;
        }

        /// <summary>For the tests: how many corner numbers are drawn in a material.</summary>
        /// <param name="material">Its number.</param>
        /// <returns>The sum over all there is to draw.</returns>
        internal int IndicesOf(int material)
        {
            int n = 0;
            foreach (var batch in batches.Values)
                if (batch != null && batch.material == material) n += (int)batch.mesh.GetIndexCount(batch.sub) * batch.at.Count;
            return n;
        }
    }
}
