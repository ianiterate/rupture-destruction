// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// On everything cut or bent in play: the meshes made for it. Unity keeps a mesh made in code until someone destroys it, so
    /// who uses one is counted: the object it was cut from (which can be put back whole, and break again), the piece it is drawn
    /// or collides as, and any copy the game makes of that piece. It goes with the last of them.
    /// </summary>
    [AddComponentMenu("")]
    sealed class MadeMeshes : MonoBehaviour
    {
        /// <summary>A mesh with more corners than this counts them with numbers of 32 bits, not 16.</summary>
        internal const int MostShort = 65000;

        static readonly Dictionary<EntityId, int> counts = new();

        // (Serialized, so that a copy of the piece knows them too. Two by name, and a list only for what has more: it is made for
        // every piece in the frame of the break.)
        [SerializeField, HideInInspector] Mesh drawn, solid;
        [SerializeField, HideInInspector] List<Mesh> more;
        bool counted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => counts.Clear();

        /// <summary>Says that something uses a mesh made in play.</summary>
        /// <param name="mesh">The mesh, or null.</param>
        internal static void Take(Mesh mesh)
        {
            if (!mesh) return;
            var id = mesh.GetEntityId();
            counts[id] = counts.GetValueOrDefault(id) + 1;
        }

        /// <summary>Says that it no longer does. The mesh goes with its last user.</summary>
        /// <param name="mesh">The mesh, or null.</param>
        internal static void Give(Mesh mesh)
        {
            if (ReferenceEquals(mesh, null) || !counts.TryGetValue(mesh.GetEntityId(), out int users)) return;
            if (users > 1) { counts[mesh.GetEntityId()] = users - 1; return; }
            counts.Remove(mesh.GetEntityId());
            Disposal.Destroy(mesh);
        }

        /// <summary>Has an object use meshes for as long as it is there.</summary>
        /// <param name="user">The object.</param>
        /// <param name="mesh">What it is drawn as.</param>
        /// <param name="hull">What it collides as, or null.</param>
        /// <returns>For its other meshes, if it has any.</returns>
        internal static MadeMeshes On(GameObject user, Mesh mesh, Mesh hull = null)
        {
            var on = user.AddComponent<MadeMeshes>();
            on.drawn = mesh;
            on.solid = hull;
            if (!on.counted) return on;
            Take(mesh);
            Take(hull);
            return on;
        }

        /// <summary>One more.</summary>
        /// <param name="mesh">The mesh.</param>
        internal void Use(Mesh mesh)
        {
            (more ??= new List<Mesh>()).Add(mesh);
            if (counted) Take(mesh);
        }

        // (Unity calls OnDestroy only on what was awake once, so they are counted from here on.)
        void Awake()
        {
            counted = true;
            Take(drawn);
            Take(solid);
            if (more != null) foreach (var mesh in more) Take(mesh);
        }

        void OnDestroy()
        {
            Give(drawn);
            Give(solid);
            if (more != null) foreach (var mesh in more) Give(mesh);
        }
    }
}
