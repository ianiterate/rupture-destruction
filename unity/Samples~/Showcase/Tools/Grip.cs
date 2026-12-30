using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A gun as whoever walks holds it, and what it does to them.</summary>
    sealed class Grip
    {
        /// <summary>The name of its mesh.</summary>
        internal string Model { get; set; } = "";

        /// <summary>What its parts look like, in the order of the mesh.</summary>
        internal Material[] Looks { get; set; }

        /// <summary>Where it is, seen from the eyes, m.</summary>
        internal Vector3 At { get; set; }

        /// <summary>Where its round leaves, seen from it, m.</summary>
        internal Vector3 Muzzle { get; set; }

        /// <summary>Where it throws out its empty cases, seen from it, m; none: it keeps them.</summary>
        internal Vector3? Port { get; set; }

        /// <summary>How far a shot throws up the view, degrees.</summary>
        internal float Kick { get; set; }

        /// <summary>How far a shot pushes it back, m.</summary>
        internal float Push { get; set; }

        /// <summary>How large the fire of a shot is, m.</summary>
        internal float Flare { get; set; }
    }
}
