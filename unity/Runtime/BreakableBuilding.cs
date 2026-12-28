using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Makes a building breakable. Put it on the root of a building made of solid pieces (every wall panel,
    /// column, slab and pane its own closed mesh), press <b>Bake</b> in its inspector, and press Play: the
    /// building now stands by its joints, breaks where it is struck and falls where it loses its support.
    /// <para>The bake pre-cuts every piece, finds which pieces touch and which stand on the ground, and adds
    /// a <see cref="Baked.BakedBuilding"/> that plays the result. In Play mode the pieces it was baked from are
    /// hidden and the baked building is drawn in their place; in the Editor you keep editing your own pieces
    /// and bake again when you change them.</para>
    /// <para>Everything has a default: pieces are concrete unless they or this component name a
    /// <see cref="RuptureMaterial"/>. Put a <see cref="BreakableElement"/> on a piece to give it its own
    /// material, make it part of the foundation, keep it whole, or leave it out.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Rupture/Breakable Building")]
    [HelpURL(Manual.Components + "BreakableBuilding.md")]
    public class BreakableBuilding : MonoBehaviour
    {
        /// <summary>What the pieces are made of, unless a BreakableElement says otherwise. Empty: concrete.</summary>
        [Tooltip("What the pieces are made of, unless a BreakableElement says otherwise. Empty: concrete.")]
        public RuptureMaterial material;
        /// <summary>Drawn on the faces breaking opens, unless a BreakableElement says otherwise. Empty: a piece's second material if its mesh has one, else the package's Broken Inside (glass keeps its own).</summary>
        [Tooltip("Drawn on the faces breaking opens, unless a BreakableElement says otherwise. Empty: a piece's second material if its mesh has one, else the package's Broken Inside (glass keeps its own).")]
        [UnityEngine.Serialization.FormerlySerializedAs("interior")]
        public Material inside;

        /// <summary>The parts' outside keeps the look of its mesh: its normals (a round column stays round), UVs and vertex colours. Off: flat faces with the texture laid on in metres. The broken faces are the same either way. Parts with vertex colours are drawn one by one, not merged.</summary>
        [Tooltip("The parts' outside keeps the look of its mesh: its normals (a round column stays round), UVs and vertex colours. Off: flat faces with the texture laid on in metres. The broken faces are the same either way. Parts with vertex colours are drawn one by one, not merged.")]
        public bool keepSurface;

        /// <summary>Pieces are cut into parts about this heavy, kg.</summary>
        [Header("Bake")]
        [Tooltip("Pieces are cut into parts about this heavy, kg.")]
        public float pieceMass = 220f;
        /// <summary>The most parts one piece is cut into, however heavy it is.</summary>
        [Tooltip("The most parts one piece is cut into, however heavy it is.")]
        [UnityEngine.Serialization.FormerlySerializedAs("maxParts")]
        public int maxPieces = 48;
        /// <summary>A pane of glass is cut into at least this many parts, however light it is, so that a shot takes out part of it and the rest stays in its frame, cracked. 0: by its weight, as anything else: most windows then go as a whole.</summary>
        [Min(0), Tooltip("A pane of glass is cut into at least this many parts, however light it is, so that a shot takes out part of it and the rest stays in its frame, cracked. 0: by its weight, as anything else: most windows then go as a whole.")]
        public int glassPieces;
        /// <summary>Storeys are grouped into sections about this tall, m; a whole section is drawn as one mesh.</summary>
        [Tooltip("Storeys are grouped into sections about this tall, m; a whole section is drawn as one mesh.")]
        public float sectionHeight = 9f;
        /// <summary>Pieces closer than this (m) count as touching, and are joined.</summary>
        [Tooltip("Pieces closer than this (m) count as touching, and are joined.")]
        public float contactGap = 0.02f;
        /// <summary>Pieces whose bottom is within this height (m) of the building's lowest point stand on the ground.</summary>
        [Tooltip("Pieces whose bottom is within this height (m) of the building's lowest point stand on the ground.")]
        public float groundHeight = 0.05f;

        /// <summary>The baked building (made by Bake). Bake again after changing the pieces.</summary>
        [Tooltip("The baked building (made by Bake). Bake again after changing the pieces.")]
        public Baked.BakedStructure baked;

        /// <summary>The objects the last bake took its pieces from: hidden in Play mode, where the baked building stands in for them.</summary>
        [HideInInspector] public List<GameObject> bakedFrom = new();

        /// <summary>A fingerprint of the pieces and bake settings the last bake was made from, so the Inspector can say when the bake is out of date. Empty: baked before this was kept.</summary>
        [HideInInspector] public string bakedFingerprint = "";

#if UNITY_EDITOR
        // Added in the editor. (Not the default of the field: buildings already in a scene bake as they did.)
        void Reset()
        {
            keepSurface = true;
        }
#endif

        void Awake()
        {
            if (!baked) { Debug.LogWarning($"{name}: not baked yet, so it does not break. Press Bake on its Breakable Building.", this); return; }
            foreach (var go in bakedFrom)
            {
                if (!go) continue;
                foreach (var r in go.GetComponents<Renderer>()) r.enabled = false;
                foreach (var c in go.GetComponents<Collider>()) c.enabled = false;
            }
        }
    }
}
