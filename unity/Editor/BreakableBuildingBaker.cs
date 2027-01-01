using System.Collections.Generic;
using Rupture.Baked;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Bakes a <see cref="BreakableBuilding"/>: every piece under it becomes an element, pieces that touch are
    /// joined, pieces at its lowest point stand on the ground, and the result is pre-cut by
    /// <see cref="StructureBaker"/>. The inspector's Bake button calls <see cref="Bake"/>; scripts can too.
    /// </summary>
    public static class BreakableBuildingBaker
    {
        const int SmallerPieces = 4;    // that a loose piece breaks into, for a building whose rubble breaks again
        const float Tenths = 10000f;    // of a millimetre in a metre: a part moved less than that is where it was

        /// <summary>Where the package keeps its ready-made materials (Concrete, Brick, Glass, Timber, Steel).</summary>
        public const string MaterialsFolder = RupturePipeline.PackageMaterials;

        /// <summary>One of the package's ready-made materials by name, such as "Concrete".</summary>
        public static RuptureMaterial Preset(string name) => AssetDatabase.LoadAssetAtPath<RuptureMaterial>($"{MaterialsFolder}/{name}.asset");

        static Material InsideOf(BreakableElement piece, BreakableBuilding building, Material[] mats, RuptureMaterial material, Material surface)
        {
            if (piece && piece.inside) return piece.inside;
            if (building.inside) return building.inside;
            if (mats.Length > 1) return mats[1];
            if (material.behaviour == BreakBehaviour.Glass) return surface;
            // (Made for each of the three pipelines; under any other, the surface's own material is used.)
            var inside = BrokenInside;
            return inside && inside.shader && inside.shader.isSupported ? inside : surface;
        }

        /// <summary>The package's own material for broken faces (rough, a little darker than a finished surface), used when nothing else is set.</summary>
        public static Material BrokenInside => PackageMaterial(PieceLooks.BrokenInside);

        /// <summary>One of the package's own materials by name, made for the render pipeline in use; null if there is none.</summary>
        /// <param name="name">The material's name, such as "Broken Inside".</param>
        /// <returns>The material for this pipeline, or the Universal one where the pipeline has none of its own.</returns>
        public static Material PackageMaterial(string name)
        {
            string folder = RupturePipeline.MaterialFolder;
            var fitted = folder.Length > 0 ? AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{folder}/{name}.mat") : null;
            return fitted ? fitted : AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{name}.mat");
        }

        /// <summary>
        /// Bake the building to an asset (its current one, or one next to its scene), add or update the
        /// <see cref="BakedBuilding"/> that plays it, and return the asset.
        /// </summary>
        public static BakedStructure Bake(BreakableBuilding building, string assetPath = null)
        {
            Gather(building, out var elements, out var joints, out var from);
            if (elements.Count == 0) throw new System.InvalidOperationException($"{building.name} has no pieces: give it child objects with a MeshFilter and a MeshRenderer.");
            assetPath ??= AssetPathFor(building);
            var options = new BakeOptions
            {
                pieceMass = Mathf.Max(1f, building.pieceMass),
                maxPieces = Mathf.Max(1, building.maxPieces),
                glassPieces = Mathf.Max(0, building.glassPieces),
                sectionHeight = Mathf.Max(0.5f, building.sectionHeight),
                smallerPieces = RubbleBreaks(building) ? SmallerPieces : 0,
            };
            BakedStructure baked;
            try { baked = StructureBaker.MakeAsset(elements, joints, assetPath, options); }
            finally { DropCopies(elements, from); }
            // What nothing joins to the ground falls the moment anything in the building breaks: say so now.
            var floating = FloatingParts.Find(baked);
            if (floating.Count > 0) Debug.LogWarning($"{building.name}: {FloatingParts.Describe(baked, floating)}", from[floating[0].element]);

            Undo.RecordObject(building, "Bake breakable building");
            building.baked = baked;
            building.bakedFingerprint = Fingerprint(building, from);
            // (Its decoration is hidden in play as well: the baked building draws it.)
            building.bakedFrom = new List<GameObject>(from);
            foreach (var filter in DecorationGatherer.Find(building)) building.bakedFrom.Add(filter.gameObject);
            EditorUtility.SetDirty(building);
            if (!building.TryGetComponent<BakedBuilding>(out var player)) player = Undo.AddComponent<BakedBuilding>(building.gameObject);
            Undo.RecordObject(player, "Bake breakable building");
            player.structure = baked;
            EditorUtility.SetDirty(player);
            if (building.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(building.gameObject.scene);
            return baked;
        }

        /// <summary>
        /// A fingerprint of what a bake is made from: each piece's mesh, place, materials and settings, and the
        /// building's bake settings. It changes when any of them does, and stays the same from one session to the next.
        /// </summary>
        /// <param name="building">The building.</param>
        /// <param name="from">The objects its pieces come from (see <see cref="Gather(BreakableBuilding, out List{BakeElement}, out List{BakeJoint}, out List{GameObject})"/>).</param>
        /// <returns>The fingerprint, as text.</returns>
        public static string Fingerprint(BreakableBuilding building, List<GameObject> from)
        {
            var hash = default(Hash128);
            AppendSettings(ref hash, building);
            var root = building.transform.worldToLocalMatrix;
            var foundations = Foundations(building);
            foreach (var go in from) AppendPiece(ref hash, go, root, foundations);
            foreach (var filter in DecorationGatherer.Find(building)) AppendPiece(ref hash, filter.gameObject, root, foundations);
            return hash.ToString();
        }

        static string Named(Object o) => o ? o.name : "";

        static void AppendSettings(ref Hash128 hash, BreakableBuilding building)
        {
            hash.Append(building.pieceMass);
            hash.Append(building.maxPieces);
            hash.Append(building.sectionHeight);
            hash.Append(building.contactGap);
            hash.Append(building.groundHeight);
            hash.Append(Named(building.material));
            hash.Append(Named(building.inside));
            // (Only when on, so a building baked before there was such a setting keeps its fingerprint.)
            if (building.keepSurface) hash.Append("surface");
            if (building.glassPieces > 0) hash.Append(building.glassPieces);
            if (RubbleBreaks(building)) hash.Append("rubble breaks");
        }

        // What its rubble breaks into when it is struck again is cut now as well, where that is asked for.
        static bool RubbleBreaks(BreakableBuilding building) => building.TryGetComponent<BakedBuilding>(out var player) && player.rubbleBreaks;

        static void AppendPiece(ref Hash128 hash, GameObject go, Matrix4x4 root, List<RuptureFoundation> foundations)
        {
            if (!go) return;
            var mark = DecorationGatherer.MarkOf(go);
            if (mark) hash.Append(mark.wholeBelow);
            var mesh = ShownMesh.Of(go);
            if (mesh) AppendMesh(ref hash, mesh);
            var place = root * go.transform.localToWorldMatrix;
            for (int k = 0; k < 16; k++) hash.Append(Mathf.Round(place[k] * Tenths));
            if (go.TryGetComponent<MeshRenderer>(out var renderer))
            {
                foreach (var material in renderer.sharedMaterials) hash.Append(Named(material));
                // (Only where a foundation box holds it, so a building with none keeps its fingerprint.)
                foreach (var foundation in foundations) if (foundation.Contains(Middle(renderer, mesh))) hash.Append("fixed");
            }

            if (!go.TryGetComponent<BreakableElement>(out var piece)) return;
            hash.Append(Named(piece.material));
            hash.Append(Named(piece.inside));
            hash.Append(piece.foundation ? 1 : 0);
            hash.Append((int)piece.cut);
            hash.Append(piece.pieces);
        }

        static void AppendMesh(ref Hash128 hash, Mesh mesh)
        {
            hash.Append(mesh.name);
            hash.Append(mesh.vertexCount);
            Vector3 size = mesh.bounds.size, middle = mesh.bounds.center;
            for (int k = 0; k < 3; k++)
            {
                hash.Append(Mathf.Round(size[k] * Tenths));
                hash.Append(Mathf.Round(middle[k] * Tenths));
            }
        }

        /// <summary>
        /// The elements and joints a building's pieces make, without baking: what <see cref="Bake"/> hands to
        /// <see cref="StructureBaker.Bake"/>. <paramref name="from"/> lists the object of each element. A piece
        /// that is scaled is given a copy of its mesh at its real size: when you are done with the elements, hand
        /// both lists to <see cref="DropCopies"/>.
        /// </summary>
        public static void Gather(BreakableBuilding building, out List<BakeElement> elements, out List<BakeJoint> joints, out List<GameObject> from)
            => Gather(building, out elements, out joints, out from, true);

        /// <summary>Destroys the copies of meshes that <see cref="Gather(BreakableBuilding, out List{BakeElement}, out List{BakeJoint}, out List{GameObject})"/> made of scaled pieces. A baked asset keeps its own.</summary>
        /// <param name="elements">The elements, which are not to be used after this.</param>
        /// <param name="from">The object of each of them.</param>
        public static void DropCopies(List<BakeElement> elements, List<GameObject> from)
        {
            for (int i = 0; i < elements.Count; i++)
            {
                var mesh = elements[i].mesh;
                if (mesh && mesh != from[i].GetComponent<MeshFilter>().sharedMesh) Object.DestroyImmediate(mesh);
            }
        }

        // The foundation boxes that are there when the building is. (Either may be switched off along with what they are in.)
        static List<RuptureFoundation> Foundations(BreakableBuilding building)
        {
            var boxes = new List<RuptureFoundation>(Object.FindObjectsByType<RuptureFoundation>(FindObjectsInactive.Include));
            boxes.RemoveAll(f => !f.enabled || !SwitchedOn.With(building.transform, f.transform));
            return boxes;
        }

        // The middle of a renderer's box in the scene: worked out from its mesh while it is switched off, when Unity does not keep it.
        static Vector3 Middle(MeshRenderer renderer, Mesh mesh)
            => renderer.gameObject.activeInHierarchy || !mesh ? renderer.bounds.center : renderer.transform.TransformPoint(mesh.bounds.center);

        // forBake false: only where the pieces are and how they join is asked, so scaled pieces keep their own mesh
        // and scale and no mesh copies are made.
        internal static void Gather(BreakableBuilding building, out List<BakeElement> elements, out List<BakeJoint> joints, out List<GameObject> from, bool forBake)
        {
            elements = new List<BakeElement>();
            from = new List<GameObject>();
            var boxes = new List<Bounds>();
            var foundation = new List<bool>();
            var fallback = MaterialOf(building);
            var grounds = Foundations(building);
            var scaled = forBake ? new Dictionary<(EntityId, Vector3Int), Mesh>() : null;
            foreach (var filter in building.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!IsPiece(filter, building, out var renderer)) continue;
                var element = ElementOf(building, filter, renderer, fallback, scaled);
                element.anchor |= grounds.Exists(f => f.Contains(Middle(renderer, filter.sharedMesh)));
                elements.Add(element);
                from.Add(filter.gameObject);
                boxes.Add(Geometry.Seen(element.mesh.bounds, element.toStructure));
                foundation.Add(element.anchor);
            }
            joints = JointFinder.Find(boxes, foundation, Mathf.Max(0f, building.contactGap), building.groundHeight);
            DecorationGatherer.Share(building, elements, from);
        }

        /// <summary>What a building is made of where its pieces do not say.</summary>
        /// <param name="building">The building.</param>
        /// <returns>Its own material, or concrete.</returns>
        internal static RuptureMaterial MaterialOf(BreakableBuilding building)
        {
            if (building.material) return building.material;
            var preset = Preset("Concrete");
            if (preset) return preset;
            // (Only where the package's own materials are missing.)
            if (!plainConcrete) plainConcrete = RuptureMaterial.Create("Concrete", 2400f, 30e6f, 3e6f, 4e6f, 1.5e5f, 2e8f, 1.2e9f, BreakBehaviour.Brittle, null);
            return plainConcrete;
        }

        static RuptureMaterial plainConcrete;

        // Whether an object with a mesh is one of a building's pieces: drawn, switched on, and not something else.
        static bool IsPiece(MeshFilter filter, BreakableBuilding building, out MeshRenderer renderer)
        {
            var go = filter.gameObject;
            if (!filter.sharedMesh || !go.TryGetComponent(out renderer) || !renderer.enabled) { renderer = null; return false; }
            if (!SwitchedOn.Below(building.transform, go.transform)) return false;
            if (go.GetComponentInParent<BakedBuilding>(true) is { } owner && owner.gameObject != building.gameObject) return false;
            if (go.GetComponentInParent<BreakableElement>(true) is { ignore: true }) return false;
            return !DecorationGatherer.MarkOf(go);
        }

        // One piece as the baker takes it. (scaled: the copies made of scaled meshes so far; null: none are to be made.)
        static BakeElement ElementOf(BreakableBuilding building, MeshFilter filter, MeshRenderer renderer, RuptureMaterial fallback, Dictionary<(EntityId, Vector3Int), Mesh> scaled)
        {
            var go = filter.gameObject;
            var mesh = filter.sharedMesh;
            var piece = go.GetComponent<BreakableElement>();
            var material = piece && piece.material ? piece.material : fallback;
            var mats = renderer.sharedMaterials;
            Material surface = mats.Length > 0 ? mats[0] : null;
            var toStructure = building.transform.worldToLocalMatrix * go.transform.localToWorldMatrix;
            // A scaled object (a cube stretched into a wall) is cut at its real size: its scale goes into a
            // copy of the mesh, and the frame keeps only where it stands and which way it faces.
            Vector3 scale = new(toStructure.GetColumn(0).magnitude, toStructure.GetColumn(1).magnitude, toStructure.GetColumn(2).magnitude);
            if (scaled != null && (IsUnitys(mesh) || Mathf.Abs(scale.x - 1f) > 1e-4f || Mathf.Abs(scale.y - 1f) > 1e-4f || Mathf.Abs(scale.z - 1f) > 1e-4f))
            {
                mesh = Scaled(mesh, scale, scaled);
                toStructure *= Matrix4x4.Scale(new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z));
            }
            var cut = piece ? piece.cut : BreakableElement.CutMode.Auto;
            bool whole = cut == BreakableElement.CutMode.KeepWhole || (cut == BreakableElement.CutMode.Auto && material.behaviour == BreakBehaviour.Ductile);
            int pieces = piece ? piece.pieces : 0;
            return new BakeElement
            {
                name = go.name,
                mesh = mesh,
                toStructure = toStructure,
                material = material,
                surface = surface,
                // Broken faces: what is set, else the mesh's second material, else the package's rough inside
                // (glass breaks clean, so it keeps its own).
                inside = InsideOf(piece, building, mats, material, surface),
                meshMaterials = mats,
                uvFrame = toStructure,
                keepSurface = building.keepSurface,
                // Copies of one mesh at one size in one material are cut once and share the result.
                shareKey = $"{mesh.GetEntityId()}/{material.GetEntityId()}/{pieces}/{whole}",
                pieces = pieces,
                whole = whole,
                smoothCuts = material.behaviour == BreakBehaviour.Glass || material.behaviour == BreakBehaviour.Fibrous,
                anchor = piece && piece.foundation,
            };
        }

        static bool IsUnitys(Mesh mesh) => AssetDatabase.GetAssetPath(mesh) == "Library/unity default resources";

        // A copy of a mesh at a scale, made once per mesh and scale (the bake keeps it in the baked asset).
        static Mesh Scaled(Mesh mesh, Vector3 scale, Dictionary<(EntityId, Vector3Int), Mesh> made)
        {
            var key = (mesh.GetEntityId(), Vector3Int.RoundToInt(scale * 1000f));
            if (made.TryGetValue(key, out var copy)) return copy;
            copy = Object.Instantiate(mesh);
            // (Unity's own cube carries a second set of texture coordinates, for baked light on what never moves. With it none of the building could be drawn as one.)
            if (IsUnitys(mesh)) copy.uv2 = null;
            copy.name = $"{mesh.name} {scale.x:0.##}x{scale.y:0.##}x{scale.z:0.##}";
            var v = copy.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], scale);
            copy.vertices = v;
            // Normals of a stretched surface lean the other way: by the inverse scale.
            var n = copy.normals;
            var inverse = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            for (int i = 0; i < n.Length; i++) n[i] = Vector3.Scale(n[i], inverse).normalized;
            copy.normals = n;
            if (copy.tangents.Length > 0) copy.RecalculateTangents();
            copy.RecalculateBounds();
            made[key] = copy;
            return copy;
        }

        // A duplicated building carries the original's baked asset: baking the copy must not overwrite it.
        // Instances of one prefab share theirs on purpose.
        static bool SharedWithAnother(BreakableBuilding building)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(building);
            foreach (var other in Object.FindObjectsByType<BreakableBuilding>(FindObjectsInactive.Include))
            {
                if (other == building || other.baked != building.baked) continue;
                if (source && PrefabUtility.GetCorrespondingObjectFromSource(other) == source) continue;
                return true;
            }
            return false;
        }

        /// <summary>The asset a building bakes to when it has none: next to its scene or prefab, named after it.</summary>
        public static string AssetPathFor(BreakableBuilding building)
        {
            bool own = building.baked && !SharedWithAnother(building);
            if (own && AssetDatabase.GetAssetPath(building.baked) is { Length: > 0 } existing) return existing;
            return AssetPlace.Beside(building.gameObject, "Baked");
        }
    }
}
