using Rupture.Editor;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A building that is being put up, part by part.</summary>
    sealed class Site
    {
        readonly BreakableBuilding made;

        /// <summary>Initializes a new instance of the <see cref="Site"/> class.</summary>
        /// <param name="material">What its parts are made of unless they say otherwise.</param>
        /// <param name="inside">The look of their broken faces.</param>
        internal Site(string material, string inside)
        {
            made = new GameObject("Site").AddComponent<BreakableBuilding>();
            (made.material, made.inside) = (BreakableBuildingBaker.Preset(material), BuildingMaker.Look(inside));
        }

        /// <summary>The building so far.</summary>
        internal GameObject Whole => made.gameObject;

        /// <summary>A place in it, for the parts of a storey or a bay.</summary>
        /// <param name="name">What it is called.</param>
        /// <param name="at">Where, in the building.</param>
        /// <param name="turn">How it is turned, degrees.</param>
        internal Transform Place(string name, Vector3 at, float turn = 0f)
        {
            var place = Made.Place(made.transform, name, at);
            place.localRotation = Quaternion.Euler(0f, turn, 0f);
            return place;
        }

        /// <summary>Puts up a part.</summary>
        /// <param name="under">The place it goes to.</param>
        /// <param name="name">What it is called.</param>
        /// <param name="at">Its middle, in that place.</param>
        /// <param name="size">m.</param>
        /// <param name="look">What it looks like.</param>
        /// <param name="material">What it is made of; none: as the building.</param>
        /// <param name="inside">The look of its broken faces; none: as the building.</param>
        internal static void Part(Transform under, string name, Vector3 at, Vector3 size, string look, string material = "", string inside = "")
        {
            // (Its picture is laid on from the place, not from its own middle: rows of bricks run on from part to part.)
            var box = new MeshMaker();
            box.Box(new Pose(at, Quaternion.identity), size);
            var mesh = box.Make(name);
            mesh.vertices = System.Array.ConvertAll(mesh.vertices, one => one - at);
            mesh.RecalculateBounds();
            var part = Made.Place(under, name, at).gameObject;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = BuildingMaker.Look(look);
            if (material.Length == 0) return;
            var element = part.AddComponent<BreakableElement>();
            element.material = BreakableBuildingBaker.Preset(material);
            if (inside.Length > 0) element.inside = BuildingMaker.Look(inside);
        }
    }
}
