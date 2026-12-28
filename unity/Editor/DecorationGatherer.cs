using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Finds a building's decoration (<see cref="BreakableDecoration"/>) and the piece each of it sits on.</summary>
    static class DecorationGatherer
    {
        /// <summary>The meshes under a building that are marked as decoration and switched on below it, in the order of its hierarchy. The building itself may be switched off.</summary>
        public static List<MeshFilter> Find(BreakableBuilding building)
        {
            var found = new List<MeshFilter>();
            foreach (var mark in building.GetComponentsInChildren<BreakableDecoration>(true))
                foreach (var filter in mark.GetComponentsInChildren<MeshFilter>(true))
                    if (MarkOf(filter.gameObject) == mark && IsShown(filter, building)) found.Add(filter);
            return found;
        }

        // Whether a mesh is there to be seen on a building, and not in an element that the bake leaves out.
        static bool IsShown(MeshFilter filter, BreakableBuilding building)
        {
            if (!filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled) return false;
            return SwitchedOn.Below(building.transform, filter.transform) && filter.GetComponentInParent<BreakableElement>(true) is not { ignore: true };
        }

        /// <summary>What marks an object as decoration: on itself or the nearest of its parents. Null if nothing does.</summary>
        public static BreakableDecoration MarkOf(GameObject go) => go.GetComponentInParent<BreakableDecoration>(true);

        /// <summary>Gives each piece of the building its decoration.</summary>
        /// <param name="building">The building.</param>
        /// <param name="elements">Its pieces.</param>
        /// <param name="from">The object of each piece.</param>
        public static void Share(BreakableBuilding building, List<BakeElement> elements, List<GameObject> from)
        {
            if (elements.Count == 0) return;
            var found = Find(building);
            if (found.Count == 0) return;
            var numberOf = new Dictionary<GameObject, int>();
            for (int i = 0; i < from.Count; i++) numberOf[from[i]] = i;
            var toBuilding = building.transform.worldToLocalMatrix;
            foreach (var filter in found)
            {
                var place = toBuilding * filter.transform.localToWorldMatrix;
                int on = Parent(filter.transform, building.transform, numberOf);
                if (on < 0) on = NearestElement.To(place.MultiplyPoint3x4(filter.sharedMesh.bounds.center), elements);
                var element = elements[on];
                element.decorations ??= new List<BakeDecoration>();
                element.decorations.Add(new BakeDecoration
                {
                    mesh = filter.sharedMesh,
                    materials = filter.GetComponent<MeshRenderer>().sharedMaterials,
                    toElement = element.toStructure.inverse * place,
                    wholeBelow = MarkOf(filter.gameObject).wholeBelow,
                });
            }
        }

        // The piece it is a child of, however deep.
        static int Parent(Transform t, Transform root, Dictionary<GameObject, int> numberOf)
        {
            for (; t; t = t.parent)
            {
                if (numberOf.TryGetValue(t.gameObject, out int i)) return i;
                if (t == root) break;
            }
            return -1;
        }
    }
}
