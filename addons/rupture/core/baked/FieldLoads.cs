// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>The fields that put more weight on a baked building as long as they act (see <see cref="RuptureField.load"/>).</summary>
    sealed class FieldLoads
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BuildingPieces pieces;
        readonly FieldReach reach;
        readonly List<RuptureField> acting = new();

        /// <summary>Initializes a new instance of the <see cref="FieldLoads"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal FieldLoads(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            pieces = building.pieces;
            reach = building.fieldReach;
        }

        /// <summary>Whether any does.</summary>
        internal bool IsNone => acting.Count == 0;

        /// <summary>A field loads it from now on.</summary>
        /// <returns>False if that was known.</returns>
        internal bool Take(RuptureField field)
        {
            if (acting.Contains(field)) return false;
            acting.Add(field);
            return true;
        }

        /// <summary>Once a step: those that act no more are let go.</summary>
        /// <returns>Whether what they put on it may be another weight now.</returns>
        internal bool Step()
        {
            if (acting.Count == 0) return false;
            bool changes = acting.RemoveAll(f => !f || !f.Acting || f.load <= 0f || !f.Reaches(building.WorldBounds)) > 0;
            foreach (var field in acting) changes |= field.Shifts;
            return changes;
        }

        /// <summary>What they put on a part, kg.</summary>
        internal float On(int source)
        {
            Vector3 at = transform.TransformPoint(pieces.CentreOf(source));
            float all = 0f;
            foreach (var field in acting) all += reach.IsInside(field, pieces.ElementOf(source)) ? Inside(field, source) : field.LoadAt(at) * pieces.MassOf(source);
            return all;
        }

        // (One that is smaller than the element loads the pieces that it touches.)
        float Inside(RuptureField field, int source)
        {
            var box = building.structure.elements[pieces.ElementOf(source)].bounds;
            if (!field.Nears(transform.TransformPoint(box.center), box.extents.magnitude * Mathf.Abs(transform.lossyScale.x))) return 0f;
            float all = 0f;
            int first = pieces.FirstOf(source), end = first + pieces.CountOf(source);
            for (int g = first; g < end; g++) if (pieces.StandsYet(g)) all += field.LoadAt(reach.PlaceOf(field, g, true)) * pieces.mass[g];
            return all;
        }

        /// <summary>None does.</summary>
        internal void Forget() => acting.Clear();
    }
}
