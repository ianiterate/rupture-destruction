using UnityEngine;

namespace Rupture
{
    /// <summary>One layer of a wall with <see cref="BreakableLayers"/>: tiles, plaster, brick.</summary>
    [System.Serializable]
    public class WallLayer
    {
        /// <summary>What it is called, in the scene and here.</summary>
        [Tooltip("What it is called, in the scene and here.")]
        public string name = "Layer";
        /// <summary>What it is made of: how heavy and tough it is, and how it breaks. Empty: as concrete.</summary>
        [Tooltip("What it is made of: how heavy and tough it is, and how it breaks. Empty: as concrete.")]
        public RuptureMaterial material;
        /// <summary>How thick it is, m. 0: all that the other layers leave of the wall. One layer is that: the one that carries the others.</summary>
        [Min(0f), Tooltip("How thick it is, m. 0: all that the other layers leave of the wall. One layer is that: the one that carries the others.")]
        public float thickness = 0.02f;
        /// <summary>What it is drawn in, its texture laid in metres. Empty: the wall's own look, as the wall wears it.</summary>
        [Tooltip("What it is drawn in, its texture laid in metres. Empty: the wall's own look, as the wall wears it.")]
        public Material surface;
        /// <summary>What its broken faces are drawn in. Empty: as its surface.</summary>
        [Tooltip("What its broken faces are drawn in. Empty: as its surface.")]
        public Material inside;
        /// <summary>How many pieces it breaks into.</summary>
        [Min(2), Tooltip("How many pieces it breaks into.")]
        public int pieces = 200;
        /// <summary>How many times its material's own breaking energy it takes. Below 1 it breaks more easily.</summary>
        [Min(0f), Tooltip("How many times its material's own breaking energy it takes. Below 1 it breaks more easily.")]
        public float toughness = 1f;
        /// <summary>Where its joints are: how large its bricks or tiles are and how they are laid. Empty: a layer of brick breaks along the joints of a plain running bond, bricks of 20 x 7 cm, and any other in the pattern of its material.</summary>
        [Tooltip("Where its joints are: how large its bricks or tiles are and how they are laid. Empty: a layer of brick breaks along the joints of a plain running bond, bricks of 20 x 7 cm, and any other in the pattern of its material.")]
        public BrickLayout joints;
    }
}
