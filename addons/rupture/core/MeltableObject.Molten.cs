// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupture
{
    // What has melted: the light it gives while it glows, and what it is struck and stood on by once it has set.
    public partial class MeltableObject
    {
        const int CooksIn = 25;              // steps in which its collider is made ready, beside the game

        /// <summary>The share of it that has melted and run off: 0 none, 1 all.</summary>
        public float Melted => hot?.Melted ?? 0f;

        // What a Breakable Object beside it breaks once some of it has melted: a new mesh whenever it has gone on melting.
        internal Mesh Rest
        {
            get
            {
                if (restOf != changes) { rest = hot.Rest(); restOf = changes; }
                return rest;
            }
        }

        Mesh rest;
        int changes, restOf = -1;

        readonly GlowLight shine = new();
        MeshCollider set;
        Mesh setMesh;
        Task cooking;
        int cooks;

        void OnMoltenDisable() => shine.Show(null, 0f, null, default);

        // Everything has set: the pool gets a collider. True once there is nothing left to do.
        bool SetHard()
        {
            if (set && set.enabled) return true;
            if (!hot.Pool || !hot.TryGetPoolBounds(out _)) return true;
            if (cooking == null)
            {
                hot.Follow();
                if (setMesh) Destroy(setMesh);
                setMesh = Instantiate(hot.Pool);
                setMesh.name = name + " (set)";
                var id = setMesh.GetEntityId();
                cooking = Work.Run(() => Physics.BakeMesh(id, false));
                cooks = CooksIn;
            }
            // (Always as many steps, however fast the machine is: the same game goes the same way.)
            if (--cooks > 0) return false;
            cooking.Wait();
            cooking = null;
            if (!set)
            {
                var go = new GameObject(setMesh.name) { layer = gameObject.layer };
                SceneManager.MoveGameObjectToScene(go, gameObject.scene);
                set = go.AddComponent<MeshCollider>();
            }
            set.sharedMesh = setMesh;
            set.enabled = true;
            return true;
        }

        void Soften() { if (set) set.enabled = false; }

        void ForgetMolten()
        {
            Soften();
            cooking?.Wait();
            cooking = null;
            shine.Show(null, 0f, null, default);
        }

        void OnMoltenDestroy()
        {
            cooking?.Wait();
            shine.Remove();
            if (set) Destroy(set.gameObject);
            if (setMesh) Destroy(setMesh);
        }
    }
}
