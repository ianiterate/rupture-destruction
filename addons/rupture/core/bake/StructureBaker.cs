// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Text;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Pre-cuts a building in the Editor into a <see cref="BakedStructure"/>: every element into its pieces
    /// (drawn mesh with the cut's own ragged outline, simple collision hull, mass), the links inside and between
    /// elements and to the ground, and the sections drawn as one mesh while whole. One call:
    /// <code>var baked = StructureBaker.Bake(elements, joints, "Assets/Tower_Baked.asset");</code>
    /// </summary>
    public static partial class StructureBaker
    {
        /// <summary>
        /// Bake to an asset (replacing one already there) and return it. Warns in the Console of every element that nothing
        /// joins to the ground. GPU Instancing is switched on in the materials the building is drawn with, since its loose
        /// pieces are drawn many at a time.
        /// </summary>
        public static BakedStructure Bake(IList<BakeElement> elements, IList<BakeJoint> joints, string assetPath, BakeOptions options = null)
        {
            var baked = MakeAsset(elements, joints, assetPath, options);
            var floating = FloatingParts.Find(baked);
            if (floating.Count > 0) Debug.LogWarning($"{baked.name}: {FloatingParts.Describe(baked, floating)}", baked);
            return baked;
        }

        /// <summary>A line of numbers about a baked building.</summary>
        public static string Describe(BakedStructure b)
        {
            int inner = 0, boxes = 0, pieces = 0, storeys = 0, rooms = 0;
            foreach (var e in b.elements) { storeys = Mathf.Max(storeys, e.storey); rooms = Mathf.Max(rooms, e.room); }
            foreach (var s in b.shapes) { inner += s.links.Length; foreach (var p in s.pieces) { pieces++; if (p.hull == HullKind.Box) boxes++; } }
            return $"{b.elements.Length} elements of {b.shapes.Length} shapes in {b.sections.Length} sections{(storeys > 0 ? $", {storeys} storeys and {rooms} rooms or bays" : "")}; {b.pieceCount} pieces ({pieces} stored, {boxes} box hulls), " +
                   $"{b.links.Length} links between elements, {inner} inside shapes; {b.totalMass / 1000f:F0} t, {b.bounds.size.x:F0} x {b.bounds.size.y:F0} x {b.bounds.size.z:F0} m";
        }

        /// <summary>Cuts one element as a bake would, says how many pieces and corners that made, and keeps nothing.</summary>
        internal static (int pieces, int corners) Measure(BakeElement m, BakeOptions options)
        {
            var shape = ShapeCutter.Cut(m, options, 0);
            var made = (shape.pieces.Length, shape.pieceMesh.vertexCount);
            Object.DestroyImmediate(shape.pieceMesh);
            Object.DestroyImmediate(shape.smallerMesh);
            return made;
        }

        // A bake under way: what it is made of, and what there is of it so far.
        sealed class Draft
        {
            public readonly IList<BakeElement> from;
            public readonly BakedElement[] elements;
            public readonly List<BakedShape> shapes = new();
            public readonly List<Material> materials = new();
            public readonly List<RuptureMaterial> physical = new();
            public readonly List<Mesh> meshes = new();     // all it has made that the asset is to keep
            public readonly Decorations decorations = new();
            public Bounds bounds;
            public float mass;
            public int pieces;
            readonly Dictionary<string, int> numberOf = new();   // of the shapes that are shared

            public Draft(IList<BakeElement> from)
            {
                this.from = from;
                elements = new BakedElement[from.Count];
            }

            /// <summary>Cuts an element, unless one before it was the same solid, and puts it in its place.</summary>
            public void Place(int i, BakeOptions options)
            {
                var element = from[i];
                int number = ShapeOf(element, i, options);
                var shape = shapes[number];
                var box = Geometry.Seen(shape.bounds, element.toStructure);
                elements[i] = new BakedElement
                {
                    name = element.name, shape = number, toStructure = element.toStructure, firstPiece = pieces, anchor = element.anchor,
                    mass = shape.volume * Mathf.Abs(element.toStructure.determinant) * element.material.density, bounds = box, tag = element.tag,
                    decoration = decorations.NumberOf(element, number, shape, materials, meshes),
                };
                pieces += shape.pieces.Length;
                if (i == 0) bounds = box; else bounds.Encapsulate(box);
                mass += elements[i].mass;
            }

            int ShapeOf(BakeElement element, int seed, BakeOptions options)
            {
                string key = element.shareKey == null ? null : KeyOf(element);
                if (key != null && numberOf.TryGetValue(key, out int number)) return number;
                var shape = ShapeCutter.Cut(element, options, seed);
                meshes.Add(shape.pieceMesh);
                if (shape.smallerMesh) meshes.Add(shape.smallerMesh);
                shape.surface = Index(materials, element.surface);
                shape.inside = Index(materials, element.inside ? element.inside : element.surface);
                shape.physical = Index(physical, element.material);
                shape.wholeMaterials = new int[element.mesh.subMeshCount];
                for (int sub = 0; sub < shape.wholeMaterials.Length; sub++) shape.wholeMaterials[sub] = MaterialOf(element, shape, sub);
                shapes.Add(shape);
                if (key != null) numberOf[key] = shapes.Count - 1;
                return shapes.Count - 1;
            }

            /// <summary>What a sub-mesh of an element's own mesh is drawn with, by its number.</summary>
            public int MaterialOf(BakeElement element, BakedShape shape, int sub)
            {
                var own = element.meshMaterials;
                if (own != null && sub < own.Length && own[sub]) return Index(materials, own[sub]);
                return sub == 0 ? shape.surface : shape.inside;
            }

            // Elements with the same key are cut once: the same solid, made of the same and drawn with the same.
            static string KeyOf(BakeElement element)
            {
                var box = element.mesh.bounds;
                var key = new StringBuilder(element.shareKey).Append('/').Append(element.mesh.vertexCount)
                    .Append('/').Append(Vector3Int.RoundToInt(box.size * 1000f)).Append('/').Append(Vector3Int.RoundToInt(box.center * 1000f));
                Of(element.material); Of(element.surface); Of(element.inside);
                if (element.meshMaterials != null) foreach (var material in element.meshMaterials) Of(material);
                return key.ToString();

                void Of(Object asset) => key.Append('/').Append(asset ? asset.GetEntityId().ToString() : "-");
            }
        }

        // Everything about the building, before there is an asset.
        static BakedStructure Make(Draft draft, IList<BakeJoint> joints, BakeOptions options)
        {
            for (int i = 0; i < draft.from.Count; i++)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Rupture", $"Pre-cutting {draft.from[i].name}", i / (float)draft.from.Count))
                    throw new System.OperationCanceledException("the bake was cancelled; what was baked before is unchanged");
                draft.Place(i, options);
            }
            EditorUtility.ClearProgressBar();
            // Links between elements: each joint is shared out over the pairs of pieces that meet across it.
            var links = Join(joints, draft);
            FindLevels(draft, links, options.roomSize);
            var sections = Sections(draft, options.sectionHeight);
            var baked = ScriptableObject.CreateInstance<BakedStructure>();
            baked.shapes = draft.shapes.ToArray();
            baked.elements = draft.elements;
            baked.decorations = draft.decorations.baked.ToArray();
            baked.sections = sections.ToArray();
            baked.links = links.ToArray();
            baked.materials = draft.materials.ToArray();
            baked.physical = draft.physical.ToArray();
            baked.bounds = draft.bounds;
            baked.pieceCount = draft.pieces;
            baked.totalMass = draft.mass;
            baked.glassCarriesNothing = options.glassPieces > 0;
            return baked;
        }

        // The number of something in a list, which it is added to if it is not there yet.
        static int Index<T>(List<T> list, T item)
            where T : Object
        {
            int i = list.IndexOf(item);
            if (i < 0) { i = list.Count; list.Add(item); }
            return i;
        }
    }
}
