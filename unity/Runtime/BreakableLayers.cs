using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A wall in layers: tiles on plaster on brick, or any others. Put it on a wall with a closed mesh, and list its layers from the
    /// front to the back. When the game starts the wall is parted into them, each a <see cref="BreakableObject"/> of its own: a light
    /// blow takes off tiles and shows the plaster, a harder one goes through to the brick, and where the brick is gone what was fixed
    /// to it falls (see <see cref="BreakableObject.fixedTo"/>). The layer without a thickness of its own carries the others.
    /// <para>For walls, floors and ceilings that stand still. The wall is parted through its thinnest side.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [AddComponentMenu("Rupture/Breakable Layers")]
    [HelpURL(Manual.Components + "BreakableLayers.md")]
    public class BreakableLayers : RuptureComponent
    {
        /// <summary>Its layers, from the front to the back.</summary>
        [Tooltip("Its layers, from the front to the back.")]
        public List<WallLayer> layers = Usual();

        /// <summary>The front is the other side of the wall: the first layer goes there. (The arrow in the scene view stands on the front.)</summary>
        [Tooltip("The front is the other side of the wall: the first layer goes there. (The arrow in the scene view stands on the front.)")]
        public bool otherSide;

        static List<WallLayer> Usual() => new()
        {
            new WallLayer { name = "Tiles", thickness = 0.01f, toughness = 0.5f },
            new WallLayer { name = "Plaster", thickness = 0.02f, toughness = 0.3f },
            new WallLayer { name = "Brick", thickness = 0f, pieces = 400 },
        };

        readonly List<BreakableObject> parts = new();
        GameObject holder;

        /// <inheritdoc />
        public override string Hint => layers.Count == 0 ? "Add its layers, from the front to the back." : "When the game starts the wall is parted into its layers, from the side of the arrow. Leave the thickness of one layer at 0: it takes the rest and carries the others.";

        /// <inheritdoc />
        public override string Status => parts.Count == 0 ? "Not parted" : $"{parts.FindAll(p => p && p.IsBroken).Count} of {parts.Count} layers broken into";

        /// <summary>Its layers as they stand in the scene, from the front to the back. Empty until the game starts.</summary>
        public IReadOnlyList<BreakableObject> Parts => parts;

        /// <summary>Whether every layer is cut, so that a blow breaks it with no pause.</summary>
        public bool IsReady => parts.TrueForAll(p => p && p.IsReady);

        /// <summary>The layer that carries the others: the one without a thickness, or if all have one, the thickest.</summary>
        internal int Core => LayerCut.CoreOf(layers.ConvertAll(l => l.thickness));

        /// <summary>Puts every layer back whole.</summary>
        public void Restore()
        {
            foreach (var part in parts) if (part) part.Restore();
        }

        void Awake()
        {
            var mesh = GetComponent<MeshFilter>().sharedMesh;
            if (!mesh || layers.Count == 0) { Debug.LogWarning($"{name}: Breakable Layers needs a mesh and at least one layer.", this); return; }
            if (!mesh.isReadable) { Debug.LogWarning($"{name}: its mesh {mesh.name} is not readable, so it cannot be parted into layers. Tick Read/Write in the mesh's import settings.", this); return; }
            Part(mesh);
        }

        void OnEnable() { if (holder) holder.SetActive(true); }

        void OnDisable() { if (holder) holder.SetActive(false); }

        void OnDestroy() { if (holder) Destroy(holder); }

        /// <summary>The way out of the front, in the wall's own space at its real size, and how thick the wall is that way.</summary>
        internal Vector3 Front(Mesh mesh, out Bounds box)
        {
            box = Geometry.Scaled(mesh.bounds, transform.lossyScale);
            return LayerCut.FrontOf(box, otherSide);
        }

        void Part(Mesh mesh)
        {
            var cut = new LayerCut(mesh, transform.lossyScale, otherSide, layers.ConvertAll(l => l.thickness));
            if (cut.Sides >= cut.Across) Debug.LogWarning($"{name}: its layers are {cut.Sides:0.000} m thick together and the wall only {cut.Across:0.000} m, so not all of them fit.", this);
            holder = new GameObject($"{name} (layers)") { layer = gameObject.layer };
            holder.transform.SetParent(transform.parent, false);
            holder.transform.SetPositionAndRotation(transform.position, transform.rotation);
            holder.transform.localScale = transform.parent ? PieceMould.ScaleUnder(transform.parent) : Vector3.one;
            // (Awake only when all of them know what they are fixed to.)
            holder.SetActive(false);
            foreach (var (layer, part) in cut.Cut()) parts.Add(Make(layers[layer], part, cut));
            FixThem(Mathf.Min(cut.Core, parts.Count - 1));
            GetComponent<MeshRenderer>().enabled = false;
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            holder.SetActive(isActiveAndEnabled);
        }

        // Each to its neighbour on the side of the one that carries them all.
        void FixThem(int core)
        {
            for (int i = 0; i < parts.Count; i++)
                if (i != core) parts[i].fixedTo = parts[LayerCut.BackingOf(i, core)];
        }

        BreakableObject Make(WallLayer layer, MeshSlicer.Part part, LayerCut cut)
        {
            var own = GetComponent<MeshRenderer>();
            var worn = own.sharedMaterials;
            var inside = layer.inside ? layer.inside : layer.surface;
            var arrays = cut.ArraysOf(part, layer.surface);
            var looks = new List<Material>();
            for (int sub = 0; sub < arrays.SubMeshes; sub++)
            {
                var face = worn.Length > 0 ? worn[Mathf.Min(arrays.layers != null ? arrays.layers[sub].material : 0, worn.Length - 1)] : null;
                looks.Add(layer.surface ? layer.surface : arrays.IsInside(sub) && inside ? inside : face);
            }

            var go = new GameObject(layer.name) { layer = gameObject.layer, tag = gameObject.tag };
            go.transform.SetParent(holder.transform, false);
            var mesh = arrays.ToMesh($"{name} {layer.name}");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = go.AddComponent<MeshRenderer>();
            drawn.sharedMaterials = looks.ToArray();
            drawn.shadowCastingMode = own.shadowCastingMode;
            drawn.receiveShadows = own.receiveShadows;
            drawn.renderingLayerMask = own.renderingLayerMask;
            MadeMeshes.On(go, mesh);
            Collide(go, mesh, arrays.volume);
            var one = go.AddComponent<BreakableObject>();
            one.material = layer.material;
            one.pieces = layer.pieces;
            one.toughness = layer.toughness;
            one.keepSurface = one.holdTogether = one.looseBricksFall = true;
            one.inside = inside;
            one.insides = looks.ConvertAll(look => inside ? inside : look);
            if (!layer.joints && one.Material.behaviour != BreakBehaviour.Masonry) return one;
            one.bricks = layer.joints;
            one.ownStyle = true;
            one.style = new FractureStyle { pattern = FracturePattern.Bricks };
            return one;
        }

        // As a box when it is one: the nearest point of a mesh with holes in it cannot be asked for.
        static void Collide(GameObject go, Mesh mesh, float volume)
        {
            var size = mesh.bounds.size;
            if (volume > size.x * size.y * size.z * 0.99f)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = size;
            }
            else go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

#if UNITY_EDITOR
        // Added in the editor: the package's own brick, and its rough look for what breaks.
        void Reset()
        {
            string folder = RupturePipeline.MaterialFolder;
            var rough = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"{RupturePipeline.PackageMaterials}/{(folder.Length > 0 ? folder + "/" : "")}{PieceLooks.BrokenInside}.mat");
            foreach (var layer in layers) layer.inside = rough;
            layers[^1].material = UnityEditor.AssetDatabase.LoadAssetAtPath<RuptureMaterial>($"{RupturePipeline.PackageMaterials}/Brick.asset");
        }
#endif
    }
}
