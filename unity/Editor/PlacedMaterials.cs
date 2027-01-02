using System.Collections.Generic;
using System.Linq;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Says for a build for the web which of a building's materials can put its loose pieces in their places on the graphics card (Shaders/RupturePlaced.hlsl).</summary>
    static class PlacedMaterials
    {
        /// <summary>Which can and which cannot, and what to do about those.</summary>
        /// <param name="structure">The baked asset.</param>
        /// <returns>The line for the Inspector.</returns>
        internal static string Describe(BakedStructure structure)
        {
            var solid = structure.materials.Where(BuildingDraw.CanMerge).Distinct().ToList();
            var others = solid.Where(m => !PlacedTable.IsReadBy(m)).ToList();
            if (others.Count == 0) return "On the web its shaders place the loose pieces: their shapes are sent once, and in a frame only where they are.";
            string which = others.Count == solid.Count ? "its loose pieces" : $"what is made of {Names(others)}";
            return $"On the web the shapes of {which} are sent in every frame while they move. A few lines in a shader of your own avoid that: see the manual, Performance, In a browser.";
        }

        static string Names(List<Material> materials)
        {
            const int Most = 3;
            var names = materials.Take(Most).Select(m => m.name).ToList();
            if (materials.Count > Most) names.Add($"{materials.Count - Most} more");
            return names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
        }
    }
}
