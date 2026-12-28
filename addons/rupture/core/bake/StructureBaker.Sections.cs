// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    // What a building is drawn with while it stands whole: storeys grouped by height, each welded into one mesh, one sub-mesh per material.
    public static partial class StructureBaker
    {
        static List<BakedSection> Sections(Draft draft, float sectionHeight)
        {
            int bands = Mathf.Max(1, Mathf.CeilToInt(draft.bounds.size.y / Mathf.Max(1f, sectionHeight)));
            float bandHeight = draft.bounds.size.y / bands;
            var members = new List<int>[bands];
            for (int k = 0; k < bands; k++) members[k] = new List<int>();
            for (int i = 0; i < draft.elements.Length; i++)
            {
                int k = Mathf.Clamp(Mathf.FloorToInt((draft.elements[i].bounds.center.y - draft.bounds.min.y) / bandHeight), 0, bands - 1);
                draft.elements[i].section = k;
                members[k].Add(i);
            }
            var sections = new List<BakedSection>();
            for (int k = 0; k < bands; k++) sections.Add(SectionOf(draft, $"Section {k}", members[k]));
            return sections;
        }

        static BakedSection SectionOf(Draft draft, string name, List<int> members)
        {
            var section = new BakedSection { name = name, elements = members.ToArray() };
            if (members.Count == 0) return section;
            var byMaterial = new SortedDictionary<int, List<CombineInstance>>();
            section.bounds = draft.elements[members[0]].bounds;
            foreach (int i in members)
            {
                AddDrawn(draft, i, byMaterial);
                section.bounds.Encapsulate(draft.elements[i].bounds);
            }
            section.mesh = Welded(name, byMaterial.Values);
            draft.meshes.Add(section.mesh);
            section.meshMaterials = new int[byMaterial.Count];
            byMaterial.Keys.CopyTo(section.meshMaterials, 0);
            return section;
        }

        // All that is drawn of an element, by the number of the material: itself and its decoration.
        static void AddDrawn(Draft draft, int i, SortedDictionary<int, List<CombineInstance>> byMaterial)
        {
            var element = draft.elements[i];
            var from = draft.from[i];
            for (int sub = 0; sub < from.mesh.subMeshCount; sub++)
                if (MeshTriangles.Has(from.mesh, sub)) Add(draft.MaterialOf(from, draft.shapes[element.shape], sub), from.mesh, sub);
            if (element.decoration == 0) return;
            var worn = draft.decorations.baked[element.decoration - 1].materials;
            for (int sub = 0; sub < worn.Length; sub++) Add(worn[sub], draft.decorations.plain[element.decoration - 1], sub);

            void Add(int material, Mesh mesh, int sub)
            {
                if (!byMaterial.TryGetValue(material, out var list)) byMaterial[material] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = element.toStructure });
            }
        }

        // One mesh of many, with a sub-mesh for each group.
        static Mesh Welded(string name, ICollection<List<CombineInstance>> groups)
        {
            var parts = new List<CombineInstance>();
            foreach (var group in groups)
            {
                var one = new Mesh { indexFormat = IndexFormat.UInt32 };
                one.CombineMeshes(group.ToArray(), true, true);
                parts.Add(new CombineInstance { mesh = one, transform = Matrix4x4.identity });
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), false, false);
            mesh.RecalculateBounds();
            foreach (var part in parts) Object.DestroyImmediate(part.mesh);
            return mesh;
        }
    }
}
