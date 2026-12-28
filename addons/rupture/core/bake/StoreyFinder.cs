// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Which storey each element of a building is in. A storey is what stands on one floor, with the floor above it that it carries.
    /// A building without floors (a chimney, a wall) is divided into storeys of the usual height.
    /// </summary>
    static class StoreyFinder
    {
        const float LeastHeight = 2f;           // m, between one floor and the next: of two nearer to each other the larger counts
        const float UsualHeight = 3f;           // m, where there are no floors to go by
        const float LeastFloor = 0.05f;         // of the building's plan, that lies flat at one height
        const float SameFloor = 0.6f;           // m, between slabs of one floor
        const float LeastTop = 1.5f;            // m above the last floor: less is a parapet, and goes with the storey below it
        const float SlabHeight = 0.4f;          // of how wide it is, at the most
        const float SlabWidth = 1f;             // m: narrower is a beam or a sill

        // Slabs that lie at about one height.
        struct Floor
        {
            public float top, area;
        }

        /// <summary>Finds them.</summary>
        /// <param name="elements">What the building is made of.</param>
        /// <param name="bounds">The box round it.</param>
        /// <returns>For each element its storey, from 0 at the ground, with none left out.</returns>
        internal static int[] Find(IReadOnlyList<BakedElement> elements, Bounds bounds)
        {
            var tops = Tops(elements, bounds);
            if (tops.Count == 0) SplitEvenly(tops, bounds);
            var storeys = new int[elements.Count];
            for (int i = 0; i < storeys.Length; i++) storeys[i] = tops.FindAll(top => top < elements[i].bounds.center.y).Count;
            LevelNumbers.Close(storeys);
            return storeys;
        }

        /// <summary>Whether a box is a slab: wide both ways, and far lower than it is wide.</summary>
        /// <param name="size">Its size, m.</param>
        /// <returns>Whether it is.</returns>
        internal static bool IsSlab(Vector3 size)
        {
            float narrow = Mathf.Min(size.x, size.z);
            return narrow >= SlabWidth && size.y <= narrow * SlabHeight;
        }

        // Where one storey ends and the next begins, from the ground up: the tops of the floors, m.
        static List<float> Tops(IReadOnlyList<BakedElement> elements, Bounds bounds)
        {
            var floors = Floors(elements);
            float plan = bounds.size.x * bounds.size.z;
            floors.RemoveAll(f => f.area < plan * LeastFloor || f.top < bounds.min.y + LeastTop);
            // The largest first, and none too near one that counts already.
            floors.Sort((x, y) =>
            {
                int larger = y.area.CompareTo(x.area);
                return larger != 0 ? larger : x.top.CompareTo(y.top);
            });
            var tops = new List<float>();
            foreach (var floor in floors)
                if (!tops.Exists(top => Mathf.Abs(top - floor.top) < LeastHeight)) tops.Add(floor.top);
            tops.Sort();
            if (tops.Count > 1 && bounds.max.y - tops[^1] < LeastTop) tops.RemoveAt(tops.Count - 1);
            return tops;
        }

        static List<Floor> Floors(IReadOnlyList<BakedElement> elements)
        {
            var slabs = new List<Bounds>();
            foreach (var element in elements) if (IsSlab(element.bounds.size)) slabs.Add(element.bounds);
            slabs.Sort((x, y) => x.max.y.CompareTo(y.max.y));
            var floors = new List<Floor>();
            float last = float.NegativeInfinity;
            foreach (var slab in slabs)
            {
                float area = slab.size.x * slab.size.z;
                if (slab.max.y - last > SameFloor) floors.Add(new Floor { top = slab.max.y, area = area });
                else floors[^1] = new Floor { top = slab.max.y, area = floors[^1].area + area };
                last = slab.max.y;
            }

            return floors;
        }

        static void SplitEvenly(List<float> tops, Bounds bounds)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(bounds.size.y / UsualHeight));
            for (int k = 1; k < count; k++) tops.Add(bounds.min.y + bounds.size.y * k / count);
        }
    }
}
