using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>On a piece of a breakable object that is drawn with others in one mesh: it tells when the piece goes, is switched off or comes back.</summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    sealed class MergedPiece : MonoBehaviour
    {
        /// <summary>One of its materials, and what is drawn in it.</summary>
        internal struct Share
        {
            public MergedPart part;
            public int material;
        }

        /// <summary>The lot it is drawn in. Null: it is drawn by its own renderer.</summary>
        internal MergedLot Lot { get; private set; }

        /// <summary>Its number in that lot.</summary>
        internal int Slot { get; set; }

        /// <summary>What is drawn of it.</summary>
        internal Share[] Shares { get; private set; }

        /// <summary>What draws it when it is alone.</summary>
        internal MeshRenderer Own { get; private set; }

        /// <summary>The mesh it had when it joined.</summary>
        internal Mesh Shape { get; private set; }

        /// <summary>It is drawn in a lot from here on. (Its renderer stays as it is, for whoever asks it for its bounds or materials: it only draws nothing.)</summary>
        internal void Join(MergedLot lot, MeshRenderer own, Mesh shape, Share[] shares)
        {
            Lot = lot; Own = own; Shape = shape; Shares = shares;
            own.forceRenderingOff = true;
        }

        /// <summary>It is drawn by its own renderer again.</summary>
        internal void Leave()
        {
            if (Lot == null) return;
            Lot.Remove(this);
            Lot = null;
            Shares = null;
            if (Own) Own.forceRenderingOff = false;
        }

        // (Switched on again, or a copy the game made of a piece: what it was copied from may have been drawn with others.)
        void OnEnable()
        {
            if (Lot != null || MergedLoose.IsAdding) return;
            if (TryGetComponent<MeshRenderer>(out var own)) own.forceRenderingOff = false;
            MergedLoose.Ask(gameObject);
        }

        void OnDisable() => Leave();
    }
}
