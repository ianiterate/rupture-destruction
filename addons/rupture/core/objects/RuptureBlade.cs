// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A blade: put it on an object with a collider (a trigger, or a solid one) and whatever breakable thing it
    /// passes through is cut along its plane. A <see cref="BreakableObject"/> is sliced in two, the parts
    /// sliceable again; pieces that hold together are struck loose along the cut; a baked building is
    /// left with a slot; a game's own breakable is cut through <see cref="IRuptureBladeTarget"/>.
    /// Move it by hand, by animation or on a vehicle. For one cut from code, call
    /// <see cref="Cut(IRuptureBladeTarget)"/> or <see cref="BreakableObject.Slice"/>.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Blade")]
    [HelpURL(Manual.Components + "RuptureBlade.md")]
    public class RuptureBlade : RuptureComponent, IStruck
    {
        /// <inheritdoc />
        public override string Hint => "Cuts what its collider touches along the orange plane drawn in the scene view. Move it by hand, by animation or on a vehicle.";

        /// <inheritdoc />
        public override string Status => $"{Cuts} cuts made";

        /// <summary>The axis of the blade's own that its cutting plane is square to: a flat disc lying on the ground has Y.</summary>
        [Tooltip("The axis of the blade's own that its cutting plane is square to: a flat disc lying on the ground has Y.")]
        public BladeAxis planeAxis = BladeAxis.X;
        /// <summary>Cut when the blade has passed right through and leaves the object (on), or as soon as it touches (off).</summary>
        [Tooltip("Cut when the blade has passed right through and leaves the object (on), or as soon as it touches (off).")]
        public bool cutOnLeaving;
        /// <summary>The speed the two sides of a cut are pushed apart with, m/s.</summary>
        [Min(0f), Tooltip("The speed the two sides of a cut are pushed apart with, m/s.")]
        public float pushApart = 0.5f;
        /// <summary>The shortest time between two cuts of the same thing, seconds.</summary>
        [Min(0f), Tooltip("The shortest time between two cuts of the same thing, seconds.")]
        public float cooldown = 0.3f;
        /// <summary>The blade cuts only things on these layers.</summary>
        [Tooltip("The blade cuts only things on these layers.")]
        public LayerMask cutLayers = ~0;
        /// <summary>Parts thinner than this are not cut again, m: stops a blade resting in a cut from shaving slivers.</summary>
        [Min(0f), Tooltip("Parts thinner than this are not cut again, m: stops a blade resting in a cut from shaving slivers.")]
        public float thinnestPart = 0.05f;
        /// <summary>How wide a slot the blade takes out of a baked building, m. 0: it leaves buildings alone.</summary>
        [Min(0f), Tooltip("How wide a slot the blade takes out of a baked building, m. 0: it leaves buildings alone.")]
        public float kerfWidth = 0.1f;
        /// <summary>Whether the blade takes every piece of a baked building it touches out whole (on), or saws through them and leaves a slot as wide as its kerf (off). On suits a saw on a vehicle that has to drive through the gap.</summary>
        [Tooltip("Whether the blade takes every piece of a baked building it touches out whole (on), or saws through them and leaves a slot as wide as its kerf (off). On suits a saw on a vehicle that has to drive through the gap.")]
        public bool wholePieces;
        /// <summary>The energy the blade strikes pieces that hold together with, J. 0: it leaves them alone.</summary>
        [Min(0f), Tooltip("The energy the blade strikes pieces that hold together with, J. 0: it leaves them alone.")]
        public float strikeEnergy = 2000f;

        /// <summary>Raised for each cut the blade makes: the blade, and what it cut (a Breakable Object, a held piece, a building, a game's own). A Breakable Object's own Sliced event gives the parts.</summary>
        public event System.Action<RuptureBlade, IRuptureBladeTarget> CutMade;

        /// <summary>How many cuts the blade has made.</summary>
        public int Cuts { get; private set; }

        /// <summary>How fast it goes, m/s.</summary>
        internal Vector3 Moves { get; private set; }

        readonly Dictionary<IRuptureBladeTarget, float> last = new();
        readonly List<IRuptureBladeTarget> gone = new();
        Collider own;
        Vector3 cameFrom;           // where it was a step ago
        int followed;               // steps since it was switched on, up to two
        int round;

        /// <summary>The blade's cutting plane now, world space.</summary>
        public Plane Plane
        {
            get
            {
                var t = transform;
                Vector3 normal = planeAxis == BladeAxis.X ? t.right : planeAxis == BladeAxis.Y ? t.up : t.forward;
                return new Plane(normal, t.position);
            }
        }

        void Awake() { own = GetComponent<Collider>(); }

        void OnTriggerEnter(Collider other) { if (!cutOnLeaving && followed > 1) Meet(other); }   // (switched on in the middle of something, it cuts a step later)
        void OnTriggerExit(Collider other) { if (cutOnLeaving) Meet(other); }
        void OnTriggerStay(Collider other) { if (!cutOnLeaving && followed > 1) Meet(other); }
        void OnCollisionEnter(Collision collision) { if (!cutOnLeaving) NearMiss.Tell(this, collision); }
        void OnCollisionExit(Collision collision) { if (cutOnLeaving) Meet(collision.collider); }

        /// <inheritdoc />
        void IStruck.Struck(in Meeting blow) => Meet(blow.theirs);

        void Meet(Collider other)
        {
            if (!isActiveAndEnabled || !other || (cutLayers.value & (1 << other.gameObject.layer)) == 0) return;
            var target = other.GetComponentInParent<IRuptureBladeTarget>();
            if (target != null) CutNear(target, other.bounds.center, true);
        }

        // (It is moved by hand or by what carries it, so its body need not know how fast it goes.)
        void FixedUpdate()
        {
            var at = transform.position;
            Moves = followed > 0 ? (at - cameFrom) / Time.fixedDeltaTime : Vector3.zero;
            (cameFrom, followed) = (at, Mathf.Min(followed + 1, 2));
        }

        void OnDisable() => followed = 0;

        /// <summary>Cut one thing along the blade's plane, now, wherever the blade is.</summary>
        /// <param name="target">What to cut: a Breakable Object, a baked building, a game's own.</param>
        /// <returns>True if it was cut; false if the blade missed it, it cannot be cut, or it was cut within the cooldown.</returns>
        public bool Cut(IRuptureBladeTarget target) => target != null && CutNear(target, transform.position);

        bool CutNear(IRuptureBladeTarget target, Vector3 near, bool soon = false)
        {
            if (round != RuptureWorld.Round) { round = RuptureWorld.Round; last.Clear(); }
            if (last.TryGetValue(target, out float at) && RuptureWorld.Now - at < cooldown) return false;
            var plane = Plane;
            var t = transform;
            // The slot the blade's own collider sweeps, as thin as the kerfWidth.
            Vector3 half = own ? Vector3.Scale(LocalSize(own), Geometry.Abs(t.lossyScale)) * 0.5f : Vector3.one * 0.5f;
            half[(int)planeAxis] = kerfWidth * 0.5f;
            var cut = new BladeCut(this, plane, plane.ClosestPointOnPlane(near), own ? own.bounds.center : t.position, t.rotation, half, soon);
            if (!target.CutBy(cut)) return false;
            last[target] = RuptureWorld.Now;
            Cuts++;
            CutMade?.Invoke(this, target);
            return true;
        }

        static Vector3 LocalSize(Collider c) => c switch
        {
            BoxCollider b => b.size,
            SphereCollider s => Vector3.one * (s.radius * 2f),
            CapsuleCollider k => Vector3.one * Mathf.Max(k.radius * 2f, k.height),
            MeshCollider m when m.sharedMesh => m.sharedMesh.bounds.size,
            _ => Vector3.one,
        };

        void LateUpdate()
        {
            // Forget what is gone, now and then.
            if (last.Count < 64 || Time.frameCount % 120 != 0) return;
            gone.Clear();
            foreach (var k in last.Keys) if (k is Object o && !o) gone.Add(k);
            foreach (var k in gone) last.Remove(k);
        }

        void OnDrawGizmosSelected()
        {
            var t = transform;
            Vector3 size = Vector3.one;
            size[(int)planeAxis] = 0f;
            Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.9f);
            Gizmos.matrix = t.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, size);
            Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.15f);
            Gizmos.DrawCube(Vector3.zero, size + Vector3.one * 0.001f);
        }
    }
}
