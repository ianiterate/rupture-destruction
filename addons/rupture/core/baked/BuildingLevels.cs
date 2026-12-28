// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>The level planes through a baked building, the joints that cross each, and what stands on them.</summary>
    sealed class BuildingLevels
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;

        /// <summary>Per level: the joints that cross its lower plane.</summary>
        internal List<int>[] across;
        /// <summary>Per piece: the level it is in.</summary>
        internal int[] of;
        /// <summary>Where the lowest level starts, m, in the building's own space.</summary>
        internal float foot;
        /// <summary>What each level carried and could carry while the building was whole, kg: the measure of its damage.</summary>
        internal float[] intactAbove, intactCapacity;
        /// <summary>What stands in each level, kg, as last weighed.</summary>
        internal float[] mass;
        /// <summary>And that times where it stands, kg m.</summary>
        internal Vector2[] moment;

        /// <summary>Initializes a new instance of the <see cref="BuildingLevels"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingLevels(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
        }

        /// <summary>Sorts the pieces into levels.</summary>
        internal void Build()
        {
            var s = structure;
            foot = s.bounds.min.y;
            int levels = Mathf.Max(1, Mathf.CeilToInt(s.bounds.size.y / Mathf.Max(0.25f, building.levelHeight)));
            across = new List<int>[levels];
            for (int k = 0; k < levels; k++) across[k] = new List<int>();
            of = new int[s.pieceCount];
            for (int g = 0; g < s.pieceCount; g++) of[g] = Mathf.Clamp(Mathf.FloorToInt((pieces.centre[g].y - foot) / building.levelHeight), 0, levels - 1);
            // Level k's plane is at its lower edge: a link crosses it when its pieces lie on either side.
            for (int i = 0; i < links.a.Length; i++)
            {
                int lo = Mathf.Min(of[links.a[i]], of[links.b[i]]), hi = Mathf.Max(of[links.a[i]], of[links.b[i]]);
                for (int k = lo + 1; k <= hi; k++) across[k].Add(i);
            }
            mass = new float[levels]; moment = new Vector2[levels];
            // What each level carries and can carry while the building is whole: the measure of its damage later.
            intactAbove = new float[levels]; intactCapacity = new float[levels];
            var own = new float[levels];
            for (int g = 0; g < s.pieceCount; g++) own[of[g]] += pieces.mass[g];
            float above = 0f;
            for (int k = levels - 1; k >= 0; k--)
            {
                above += own[k];
                intactAbove[k] = above;
                foreach (int i in across[k]) intactCapacity[k] += links.crush[i];
            }
        }

        /// <summary>Adds up what still stands in each level.</summary>
        internal void Weigh()
        {
            System.Array.Clear(mass, 0, mass.Length);
            System.Array.Clear(moment, 0, moment.Length);
            for (int g = 0; g < pieces.state.Length; g++)
            {
                if (pieces.state[g] != Standing) continue;
                int k = of[g];
                mass[k] += pieces.mass[g];
                moment[k] += new Vector2(pieces.centre[g].x, pieces.centre[g].z) * pieces.mass[g];
            }
        }

        /// <summary>A height in the building as a height in the world, m.</summary>
        internal float HeightInWorld(float height) => transform.TransformPoint(new Vector3(0f, height, 0f)).y;
    }
}
