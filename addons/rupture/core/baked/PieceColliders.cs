// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>The boxes and hulls that stand in for the elements and pieces of baked buildings.</summary>
    static class PieceColliders
    {
        /// <summary>
        /// An empty hull on an object. (It is put where it belongs first: a collider given to an object that is already part of a
        /// body is that body's from the start.)
        /// </summary>
        internal static MeshCollider NewHull(Transform on, int layer)
        {
            var host = new GameObject("hull") { layer = layer };
            host.transform.SetParent(on, false);
            var made = host.AddComponent<MeshCollider>();
            made.cookingOptions = HullBaker.Cooking;
            made.convex = true;
            return made;
        }

        /// <summary>Gives a hull its shape and its place, and switches it on.</summary>
        internal static void Fit(MeshCollider one, Mesh mesh, Matrix4x4 place)
        {
            Place(one.transform, place);
            one.sharedMesh = mesh;
            one.gameObject.SetActive(true);
        }

        /// <summary>The box a piece collides as, in the building's space. (One with a hull that could not be made has a box a little smaller than itself.)</summary>
        internal static Bounds BoxOf(BakedPiece p, Matrix4x4 place) =>
            Geometry.Across(p.hull == HullKind.Box ? new Bounds(p.boxCentre, p.boxSize) : new Bounds(p.bounds.center, p.bounds.size * 0.9f), place);

        static void Place(Transform t, Matrix4x4 m)
        {
            t.SetLocalPositionAndRotation(m.GetColumn(3), m.rotation);
            t.localScale = m.lossyScale;
        }

        /// <summary>
        /// A standing element's collider. One that stands square to the building is its box in the building's space, on the
        /// section's own object. One that stands turned (a brace, a pitched roof, a wall at an angle) would fill far more than
        /// itself that way, so it gets its own box, turned with it.
        /// </summary>
        internal static BoxCollider StandingBox(GameObject host, BakedElement element, BakedShape shape)
        {
            var square = element.bounds;
            var to = element.toStructure;
            if (shape.whole && to.ValidTRS())
            {
                var own = shape.whole.bounds;
                Vector3 size = Vector3.Scale(own.size, to.lossyScale);
                float turned = Mathf.Abs(size.x * size.y * size.z), filled = square.size.x * square.size.y * square.size.z;
                if (turned < filled * 0.98f)
                {
                    var go = new GameObject("Turned element") { layer = host.layer };
                    go.transform.SetParent(host.transform, false);
                    go.transform.SetLocalPositionAndRotation(to.GetPosition(), to.rotation);
                    go.transform.localScale = to.lossyScale;
                    var turnedBox = go.AddComponent<BoxCollider>();
                    turnedBox.center = own.center; turnedBox.size = own.size;
                    return turnedBox;
                }
            }
            var box = host.AddComponent<BoxCollider>();
            box.center = square.center; box.size = square.size;
            return box;
        }
    }
}
