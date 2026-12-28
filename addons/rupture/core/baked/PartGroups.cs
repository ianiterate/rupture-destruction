// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// The order a baked building was built in, and so the order its loose parts break in when they break from large to small:
    /// a part of several storeys into storeys, a storey into rooms, a room into elements, and an element into its pieces.
    /// </summary>
    sealed class PartGroups
    {
        /// <summary>Single storeys: a part of several of them breaks into these first.</summary>
        internal const int Storeys = 1;
        /// <summary>Single rooms.</summary>
        internal const int Rooms = 2;
        /// <summary>Single walls, columns and slabs.</summary>
        internal const int Elements = 3;
        const int Rest = 0;                 // the number of all that was not struck
        const float MostOfIt = 0.8f;        // of its mass in one storey: what else it carries does not make it two
        const float Uneven = 0.6f;          // m: what is so near to the ground it landed on touched it too

        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly HashSet<int> struck = new();       // groups of every level, by their numbers
        readonly Dictionary<int, List<int>> rooms = new();
        readonly Dictionary<int, float> byStorey = new(), byRoom = new();

        /// <summary>Initializes a new instance of the <see cref="PartGroups"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PartGroups(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
        }

        /// <summary>Whether its parts break in that order: it is asked for, and the building was baked with its storeys and rooms.</summary>
        internal bool InOrder => building.largeToSmall && structure.KnowsStoreys;

        /// <summary>What a part breaks into next: the largest groups of which it holds more than one.</summary>
        internal int NextOf(BakedBody body)
        {
            byStorey.Clear();
            byRoom.Clear();
            float all = 0f;
            foreach (int m in body.elements) Add(m, structure.elements[m].mass);
            foreach (int g in body.pieces) Add(pieces.elementOf[g], pieces.mass[g]);
            if (Largest(byStorey) < all * MostOfIt) return Storeys;
            return Largest(byRoom) < all * MostOfIt ? Rooms : Elements;

            void Add(int m, float mass)
            {
                all += mass;
                byStorey[structure.elements[m].storey] = byStorey.GetValueOrDefault(structure.elements[m].storey) + mass;
                byRoom[structure.elements[m].room] = byRoom.GetValueOrDefault(structure.elements[m].room) + mass;
            }
        }

        /// <summary>Adds all pieces of the lowest storey a part has most of, as it stood in the building.</summary>
        internal void AddLowestStorey(BakedBody body, List<int> into)
        {
            NextOf(body);
            float largest = Largest(byStorey);
            int lowest = int.MaxValue;
            foreach (var (storey, mass) in byStorey) if (mass > largest * 0.3f) lowest = Mathf.Min(lowest, storey);
            foreach (int m in body.elements)
            {
                if (structure.elements[m].storey > lowest) continue;
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) into.Add(g);
            }
            foreach (int g in body.pieces) if (structure.elements[pieces.elementOf[g]].storey <= lowest) into.Add(g);
            into.Sort();
        }

        /// <summary>All elements of the room an element is of, itself with them.</summary>
        internal List<int> InRoomOf(int m)
        {
            if (rooms.Count == 0)
                for (int o = 0; o < structure.elements.Length; o++)
                {
                    int room = structure.elements[o].room;
                    if (!rooms.TryGetValue(room, out var all)) rooms[room] = all = new List<int>();
                    all.Add(o);
                }
            return rooms[structure.elements[m].room];
        }

        static float Largest(Dictionary<int, float> masses)
        {
            float largest = 0f;
            foreach (float mass in masses.Values) largest = Mathf.Max(largest, mass);
            return largest;
        }

        /// <summary>
        /// Finds what of a part touched what it landed on: the elements on that side of it, and the storeys and rooms they are in. Of
        /// a part that lands flat that is all along its underside, of one that lands on a corner only what is there.
        /// </summary>
        /// <param name="body">The part.</param>
        /// <param name="at">Where it was struck, in its own space.</param>
        /// <param name="way">Which way it was going, in its own space, of length 1.</param>
        internal void FindStruck(BakedBody body, Vector3 at, Vector3 way)
        {
            struck.Clear();
            float face = Vector3.Dot(at, way) - Uneven;
            foreach (int m in body.elements) if (Reaches(m, way) >= face) Strike(m);
            foreach (int g in body.pieces) if (Vector3.Dot(pieces.centre[g], way) >= face) Strike(pieces.elementOf[g]);
            // (It was struck on its side by something: what is nearest to that.)
            if (struck.Count == 0) Strike(Nearest(body, at));
        }

        // How far an element reaches along a direction, m.
        float Reaches(int m, Vector3 way)
        {
            var box = structure.elements[m].bounds;
            return Vector3.Dot(box.center, way) + Vector3.Dot(box.extents, Geometry.Abs(way));
        }

        void Strike(int m)
        {
            struck.Add(Number(m, Storeys));
            struck.Add(Number(m, Rooms));
        }

        /// <summary>
        /// The group an element goes with when a part breaks. What was not struck stays together and comes down next; what was goes into
        /// groups as large as the first step gives, or smaller a step at a time. Of two elements in one group, and only of those, the numbers are the same.
        /// </summary>
        /// <param name="m">The element.</param>
        /// <param name="next">What the part breaks into first.</param>
        /// <param name="last">What it breaks into where it was struck.</param>
        internal int GroupOf(int m, int next, int last)
        {
            if (next < Elements && !struck.Contains(Number(m, next))) return Rest;
            int level = next;
            while (level < last && level < Elements && struck.Contains(Number(m, level))) level++;
            return Number(m, level);
        }

        // A number of its own for each group of each level.
        int Number(int m, int level) => level * (structure.elements.Length + 1) + level switch
        {
            Storeys => structure.elements[m].storey,
            Rooms => structure.elements[m].room,
            _ => m,
        };

        // The element of a part that is nearest to a point in the part's own space: of two just as near the first, whatever the order they are kept in.
        int Nearest(BakedBody body, Vector3 at)
        {
            int nearest = -1;
            float least = float.PositiveInfinity;
            foreach (int m in body.elements) Look(m, structure.elements[m].bounds.SqrDistance(at));
            foreach (int g in body.pieces) Look(pieces.elementOf[g], (pieces.centre[g] - at).sqrMagnitude);
            return nearest;

            void Look(int m, float far)
            {
                int nearer = far.CompareTo(least);
                if (nearer > 0 || (nearer == 0 && m >= nearest)) return;
                nearest = m;
                least = far;
            }
        }
    }
}
