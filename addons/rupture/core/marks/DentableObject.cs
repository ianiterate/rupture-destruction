// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Something of metal that blows dent and nothing breaks: a car, a container, a lamp post, a tank. Put it on the object
    /// with the Rigidbody or the collider; every readable mesh on it and under it dents. What strikes it, what it strikes and
    /// the blasts near it push its surface in, and that stays until <see cref="Restore"/>. A long thin part also bends. Only the
    /// look changes: it collides as before. A <see cref="BreakableObject"/> of steel and the steel in a building dent by
    /// themselves and do not need it.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Rupture/Dentable Object")]
    [HelpURL(Manual.Components + "DentableObject.md")]
    public class DentableObject : RuptureComponent, IRuptureBlastTarget, IStruck
    {
        /// <inheritdoc />
        public override string Hint => "What strikes it dents every mesh on it and under it. The meshes need Read/Write in their import settings.";

        /// <inheritdoc />
        public override string Status => $"{Dents} dents";

        /// <summary>What it is made of: the stronger it is (Tensile), the less it dents. Empty: steel.</summary>
        [Tooltip("What it is made of: the stronger it is (Tensile), the less it dents. Empty: steel.")]
        public RuptureMaterial material;
        /// <summary>How deep blows dent it: 1 as steel plate would, 2 twice as deep.</summary>
        [Range(0f, 10f), Tooltip("How deep blows dent it: 1 as steel plate would, 2 twice as deep.")]
        public float softness = 1f;
        /// <summary>A blow slower than this leaves nothing, m/s.</summary>
        [Min(0f), Tooltip("A blow slower than this leaves nothing, m/s.")]
        public float leastSpeed = 2f;
        /// <summary>How many dents each of its meshes may have. Past that a blow only deepens those near it.</summary>
        [Range(1, 100), Tooltip("How many dents each of its meshes may have. Past that a blow only deepens those near it.")]
        public int mostDents = 24;
        /// <summary>What may dent it, by layer.</summary>
        [Tooltip("What may dent it, by layer.")]
        public LayerMask dentedBy = ~0;

        /// <summary>Raised when a blow has dented it: the object, and where in the world.</summary>
        public event System.Action<DentableObject, Vector3> Dented;

        const float Steel = 250e6f;             // Pa
        const float BlastSize = 0.6f;           // m: how large a blast is where it lands
        static readonly List<DentableObject> all = new();

        readonly List<DentedMesh> meshes = new();
        bool looked, changed;

        /// <summary>How many dents are in it.</summary>
        public int Dents
        {
            get
            {
                int n = 0;
                foreach (var mesh in meshes) n += mesh.Dents;
                return n;
            }
        }

        const float FeltOfABlast = 0.1f;    // the share of a blast that dents: most of it goes past
        const float DentsAsOne = 0.05f;     // m: a door and the frame round it

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();

        void OnEnable() { all.Add(this); RuptureBlast.Register(this); }

        void OnDisable() { all.Remove(this); RuptureBlast.Unregister(this); }

        /// <inheritdoc />
        public Bounds WorldBounds
        {
            get
            {
                var round = new Bounds(transform.position, Vector3.zero);
                bool any = false;
                foreach (var shown in GetComponentsInChildren<MeshRenderer>())
                {
                    if (any) round.Encapsulate(shown.bounds);
                    else round = shown.bounds;
                    any = true;
                }

                return round;
            }
        }

        void OnCollisionEnter(Collision collision) => NearMiss.Tell(this, collision);

        /// <inheritdoc />
        void IStruck.Struck(in Meeting blow)
        {
            if (!enabled || blow.closing.magnitude < leastSpeed || (dentedBy.value & (1 << blow.theirs.gameObject.layer)) == 0) return;
            // (Only the part of it that goes into the surface: a scrape along it leaves nothing.)
            float into = Mathf.Abs(Vector3.Dot(blow.closing, blow.normal));
            Dent(blow.point, blow.normal, ObjectBlows.BlowEnergy(blow.Body, blow.Striker, into), Colliders.RadiusOf(blow.theirs));
        }

        /// <inheritdoc />
        float IRuptureBlastTarget.Blasted(Vector3 point, float energy, float radius, List<Rigidbody> thrown)
        {
            float away = Colliders.Nearest(this, point, out var at);
            if (away < radius) Dent(at, at - point, RuptureBlast.Share(energy, away, radius) * FeltOfABlast, BlastSize);
            return 0f;
        }

        /// <summary>Dent it, for a blow of a game's own. Collisions and blasts do so by themselves.</summary>
        /// <param name="point">Where it is struck, world space.</param>
        /// <param name="way">The way the blow goes, of any length.</param>
        /// <param name="energy">What the blow brings, J: a hammer about 100, a car at walking pace a few thousand.</param>
        /// <param name="radius">How large what strikes it is, m.</param>
        /// <returns>Whether it left a dent.</returns>
        public bool Dent(Vector3 point, Vector3 way, float energy, float radius = 0.15f)
        {
            if (energy <= 0f || way == Vector3.zero) return false;
            Find();
            var blow = new SteelGives.Blow { at = point, way = way.normalized, energy = energy, radius = radius };
            var metal = new SteelGives.Metal { yield = material ? material.tensile : Steel, softer = softness, dents = mostDents };
            int before = Changes();
            float near = float.PositiveInfinity;
            foreach (var mesh in meshes) near = Mathf.Min(near, mesh.AwayFrom(point));
            if (float.IsPositiveInfinity(near)) return false;       // (its meshes are gone)
            foreach (var mesh in meshes) if (mesh.AwayFrom(point) <= near + DentsAsOne) mesh.Take(blow, metal);
            if (Changes() == before) return false;
            changed = true;
            Dented?.Invoke(this, point);
            return true;
        }

        int Changes()
        {
            int n = 0;
            foreach (var mesh in meshes) n += mesh.Shape.Changes;
            return n;
        }

        // Its meshes, at the first blow: what is never struck costs nothing.
        void Find()
        {
            if (looked) return;
            looked = true;
            foreach (var filter in GetComponentsInChildren<MeshFilter>())
            {
                var mesh = DentedMesh.Of(filter);
                if (mesh != null) meshes.Add(mesh);
                else if (filter.sharedMesh && !filter.sharedMesh.isReadable) Debug.LogWarning($"{filter.name}: its mesh {filter.sharedMesh.name} is not readable, so it does not dent. Tick Read/Write in the mesh's import settings.", this);
            }
        }

        void LateUpdate()
        {
            if (!changed) return;
            changed = false;
            using var perf = RupturePerf.Measure("Dents.Follow");
            foreach (var mesh in meshes) mesh.Follow();
        }

        /// <summary>Take every dent out of it.</summary>
        public void Restore()
        {
            changed = false;
            foreach (var mesh in meshes) mesh.SetBack();
        }

        /// <summary>Take the dents out of every enabled Dentable Object in the loaded scenes (see <see cref="Restore"/>).</summary>
        /// <returns>How many had any.</returns>
        public static int RestoreAll()
        {
            int n = 0;
            foreach (var one in all.ToArray()) if (one && one.meshes.Exists(m => m.Shape.IsBent)) { one.Restore(); n++; }
            return n;
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) mesh.Dispose();
            meshes.Clear();
        }
    }
}
