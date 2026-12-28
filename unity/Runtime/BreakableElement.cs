using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Optional, on one piece of a <see cref="BreakableBuilding"/>: what it is made of and how the bake treats
    /// it. Pieces without one take the building's settings.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Rupture/Breakable Piece")]
    [HelpURL(Manual.Components + "BreakableElement.md")]
    public class BreakableElement : MonoBehaviour
    {
        /// <summary>What this piece is made of. Empty: the building's material.</summary>
        [Tooltip("What this piece is made of. Empty: the building's material.")]
        public RuptureMaterial material;
        /// <summary>Drawn on the faces breaking opens. Empty: the building's inside material.</summary>
        [Tooltip("Drawn on the faces breaking opens. Empty: the building's inside material.")]
        [UnityEngine.Serialization.FormerlySerializedAs("interior")]
        public Material inside;
        /// <summary>Part of the foundation: it never falls for want of support, only when it is struck.</summary>
        [Tooltip("Part of the foundation: it never falls for want of support, only when it is struck.")]
        public bool foundation;
        /// <summary>How the piece is cut. Auto: kept whole if its material bends (ductile), else cut into parts.</summary>
        [Tooltip("How the piece is cut. Auto: kept whole if its material bends (ductile), else cut into parts.")]
        public CutMode cut = CutMode.Auto;
        /// <summary>Parts to cut it into (0: by its weight and the building's part mass).</summary>
        [Tooltip("Parts to cut it into (0: by its weight and the building's part mass).")]
        [UnityEngine.Serialization.FormerlySerializedAs("parts")]
        public int pieces;
        /// <summary>Leave this object out of the building (a light, a trigger): it stays as it is when the building breaks. For tiles or signs that break along, use a Breakable Decoration.</summary>
        [Tooltip("Leave this object out of the building (a light, a trigger): it stays as it is when the building breaks. For tiles or signs that break along, use a Breakable Decoration.")]
        public bool ignore;

        /// <summary>How a piece is cut at bake time.</summary>
        public enum CutMode
        {
            /// <summary>Kept whole if its material bends (ductile), else cut into parts.</summary>
            Auto,
            /// <summary>Always cut it into parts.</summary>
            Cut,
            /// <summary>Never cut it: it breaks off whole.</summary>
            KeepWhole,
        }
    }
}
