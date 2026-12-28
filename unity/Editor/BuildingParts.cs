using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Rupture.Editor
{
    /// <summary>What the pieces of a <see cref="BreakableBuilding"/> make as they stand now, for its Inspector and the scene view.</summary>
    sealed class BuildingParts
    {
        const float NoVolume = 1e-4f;         // m3

        /// <summary>The building's pieces.</summary>
        internal readonly List<BakeElement> elements;
        /// <summary>Where they touch each other and the ground.</summary>
        internal readonly List<BakeJoint> joints;
        /// <summary>The box round each piece, in the building's space.</summary>
        internal readonly List<Bounds> boxes = new();
        /// <summary>The pieces that touch nothing.</summary>
        internal readonly List<int> loose = new();
        /// <summary>The pieces with no volume: a plane, a quad, an open mesh.</summary>
        internal readonly List<int> flat = new();
        /// <summary>How many pieces there are of each material and what they weigh, by its name.</summary>
        internal readonly SortedDictionary<string, (int count, float mass, Color colour)> byMaterial = new(System.StringComparer.Ordinal);
        /// <summary>To compare with that of the pieces the building was baked from.</summary>
        internal readonly string fingerprint;

        readonly List<GameObject> from;
        readonly int stood;

        /// <summary>Initializes a new instance of the <see cref="BuildingParts"/> class: looks through the building.</summary>
        /// <param name="building">The building.</param>
        internal BuildingParts(BreakableBuilding building)
        {
            stood = Standing(building);
            BreakableBuildingBaker.Gather(building, out elements, out joints, out from, false);
            fingerprint = BreakableBuildingBaker.Fingerprint(building, from);
            for (int i = 0; i < elements.Count; i++) Add(i);
            var joined = new HashSet<int>();
            foreach (var joint in joints)
            {
                joined.Add(joint.a);
                joined.Add(joint.b);
            }

            for (int i = 0; i < elements.Count; i++) if (!joined.Contains(i)) loose.Add(i);
        }

        /// <summary>What all of it weighs, kg.</summary>
        internal float Mass { get; private set; }

        /// <summary>The object of one of the pieces.</summary>
        /// <param name="piece">Which.</param>
        /// <returns>The object.</returns>
        internal GameObject ObjectOf(int piece) => from[piece];

        /// <summary>Whether a piece was moved, turned or resized since, so that what is here no longer holds.</summary>
        /// <param name="building">The building.</param>
        /// <returns>True if one was.</returns>
        internal bool HasMoved(BreakableBuilding building) => Standing(building) != stood;

        void Add(int i)
        {
            var one = elements[i];
            boxes.Add(Geometry.Seen(one.mesh.bounds, one.toStructure));
            float volume = MeshSlicer.Volume(one.mesh) * Mathf.Abs(one.toStructure.determinant);
            if (volume < NoVolume) flat.Add(i);
            float mass = volume * one.material.density;
            Mass += mass;
            byMaterial.TryGetValue(one.material.name, out var all);
            byMaterial[one.material.name] = (all.count + 1, all.mass + mass, RuptureGUI.ColourOf(one.material));
        }

        // A number that changes when any piece moves, turns or is resized.
        static int Standing(BreakableBuilding building)
        {
            using var kept = ListPool<Transform>.Get(out var all);
            building.GetComponentsInChildren(true, all);
            var sum = default(System.HashCode);
            foreach (var one in all) sum.Add(one.localToWorldMatrix);
            return sum.ToHashCode();
        }
    }
}
