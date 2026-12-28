// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>A version of an object broken by hand or in another tool, that it breaks into instead of being cut.</summary>
    sealed class PreparedVersion
    {
        readonly BreakableObject target;
        readonly Transform transform;
        readonly PieceThrow throwing;
        readonly PieceMaker maker;
        readonly WholeObject whole;

        /// <summary>Initializes a new instance of the <see cref="PreparedVersion"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal PreparedVersion(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            throwing = target.Throwing;
            maker = target.Maker;
            whole = target.Whole;
        }

        /// <summary>Breaks into a prepared version: its children with a mesh fly on as the pieces.</summary>
        internal void Break(Vector3 point, Vector3 velocity, float energy)
        {
            var filters = Make().GetComponentsInChildren<MeshFilter>();
            target.IsBroken = true;
            bool moved = target.body && !target.body.isKinematic;
            Vector3 at = transform.position, spin = moved ? target.body.angularVelocity : Vector3.zero, went = moved ? target.body.linearVelocity : Vector3.zero;
            float size = 0f, farthest = 0f, reach = throwing.Reach;
            foreach (var f in filters)
            {
                size += Size(f);
                farthest = Mathf.Max(farthest, (MiddleOf(f) - at).magnitude);
            }

            foreach (var f in filters)
            {
                var rb = MadeSolid(f, target.Mass * Size(f) / Mathf.Max(1e-9f, size));
                Vector3 centre = MiddleOf(f), opening = farthest > 1e-6f ? (centre - at) * (target.openSpeed / farthest) : Vector3.zero;
                rb.linearVelocity = went + throwing.pushed + Vector3.Cross(spin, centre - at) + PieceThrow.Thrown(velocity, centre, point, reach) + opening;
                rb.angularVelocity = spin;
                maker.spawned.Add(rb);
                RuptureRecorder.Made(f.gameObject);
                RuptureManager.Track(rb, target.pieceLife, target.pieceEnd, target.endTime, target.lifeFromRest);
            }

            whole.Gone(point, energy);
        }

        // One of the prepared versions, in the object's place.
        GameObject Make()
        {
            var t = transform;
            var choices = target.brokenVersions.FindAll(v => v);
            var version = Object.Instantiate(choices[Dice.Shared.Below(choices.Count)], t.position, t.rotation, t.parent);
            RuptureWorld.Adopt(version);
            version.name = target.name + " (broken)";
            version.transform.localScale = t.localScale;
            version.SetActive(true);
            maker.made.Add(version);
            RuptureRecorder.Made(version, true);
            return version;
        }

        // A child of a prepared version, given the collider and the body it lacks.
        static Rigidbody MadeSolid(MeshFilter piece, float mass)
        {
            if (!piece.TryGetComponent<Collider>(out _)) piece.gameObject.AddComponent<MeshCollider>().convex = true;
            return piece.TryGetComponent<Rigidbody>(out var body) ? body : PieceMaker.AddBody(piece.gameObject, mass);
        }

        static Vector3 MiddleOf(MeshFilter f) => f.TryGetComponent<Renderer>(out var r) ? r.bounds.center : f.transform.position;

        static float Size(MeshFilter f)
        {
            if (!f.sharedMesh) return 0f;
            Vector3 s = Vector3.Scale(f.sharedMesh.bounds.size, f.transform.lossyScale);
            return Mathf.Abs(s.x * s.y * s.z);
        }
    }
}
