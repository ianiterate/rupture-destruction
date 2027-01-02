// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// What the pieces of one break are cast in. They are copies of one empty piece, and the last is that piece itself: making
    /// each of them from nothing takes half as long again, and it is most of what the frame of a break costs.
    /// </summary>
    sealed class PieceMould
    {
        readonly GameObject empty;
        int left;

        /// <summary>Whether each piece is a body of its own.</summary>
        internal bool Loose { get; }

        /// <summary>Initializes a new instance of the <see cref="PieceMould"/> class.</summary>
        /// <param name="whole">What breaks: the pieces stand where it stands.</param>
        /// <param name="drawn">What draws it, or null.</param>
        /// <param name="parent">What the pieces hang under, or null.</param>
        /// <param name="count">How many of them there will be.</param>
        /// <param name="loose">Whether each is a body of its own.</param>
        /// <param name="shelf">What they wait under until they hang under that parent. Null: they go there at once.</param>
        internal PieceMould(Transform whole, Renderer drawn, Transform parent, int count, bool loose, Transform shelf = null)
        {
            left = count; Loose = loose;
            empty = new GameObject(whole.name) { layer = whole.gameObject.layer };
            // (Switched off until it is complete, so the physics engine hears of each piece once.)
            empty.SetActive(false);
            var t = empty.transform;
            t.SetParent(shelf ? shelf : parent, false);
            // (On a shelf they lie where that is, and come to their place with it or one by one.)
            if (!shelf) t.SetPositionAndRotation(whole.position, whole.rotation);
            // The pieces are cut at their real size: no scale of their own in the world.
            if (parent) t.localScale = ScaleUnder(parent);
            // (Convex before it has a mesh, or the mesh is cooked twice: once as it is, once as a hull.)
            var solid = empty.AddComponent<MeshCollider>();
            solid.cookingOptions = HullBaker.Cooking;
            solid.convex = true;
            empty.AddComponent<MeshFilter>();
            var look = empty.AddComponent<MeshRenderer>();
            if (drawn) look.shadowCastingMode = drawn.shadowCastingMode;
            if (loose) empty.AddComponent<Rigidbody>();
        }

        /// <summary>The scale that gives something its real size under a parent.</summary>
        internal static Vector3 ScaleUnder(Transform parent)
        {
            Vector3 above = parent.lossyScale;
            return new Vector3(1f / above.x, 1f / above.y, 1f / above.z);
        }

        /// <summary>No more are made: the empty one goes, if no piece became of it.</summary>
        internal void PutAway()
        {
            if (left <= 0) return;
            left = 0;
            empty.transform.SetParent(null, false);
            Disposal.Destroy(empty);
        }

        /// <summary>The next piece, still switched off.</summary>
        /// <param name="mesh">What it is drawn as.</param>
        /// <param name="hull">What it collides as (null: the hull of its mesh).</param>
        /// <param name="worn">Its materials.</param>
        /// <param name="named">Its name (null: that of its mesh, which Unity makes anew each time it is asked for).</param>
        internal GameObject Next(Mesh mesh, Mesh hull, Material[] worn, string named = null)
        {
            left--;
            var piece = left > 0 ? Object.Instantiate(empty, empty.transform.parent) : empty;
            piece.name = named ?? mesh.name;
            piece.GetComponent<MeshCollider>().sharedMesh = hull ? hull : mesh;
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterials = worn;
            RuptureWorld.Adopt(piece);
            return piece;
        }
    }
}
