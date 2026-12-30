// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Makes the pieces an object breaks into, and keeps all it made to be taken away again.</summary>
    sealed class PieceMaker
    {
        readonly BreakableObject target;
        readonly PieceLooks looks;
        readonly ObjectCutting cutting;
        readonly PieceBones bones;

        /// <summary>Everything a break made (pieces and the roots of their groups), to take away again.</summary>
        internal readonly List<GameObject> made = new();
        /// <summary>The bodies of the pieces that came loose.</summary>
        internal readonly List<Rigidbody> spawned = new();

        /// <summary>Initializes a new instance of the <see cref="PieceMaker"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal PieceMaker(BreakableObject target)
        {
            this.target = target;
            looks = target.Looks;
            cutting = target.Cutting;
            bones = target.Bones;
        }

        /// <summary>One of the pieces it was cut into, where the whole one stands, or on its bone.</summary>
        internal GameObject Make(int i, PieceMould mould)
        {
            var go = mould.Next(cutting.meshes[i], cutting.hulls[i], looks.Wear(cutting.arrays[i]), cutting.names[i]);
            made.Add(go);
            bones.OntoPose(go, i);
            if (mould.Loose) AddBody(go, MassOf(i));
            go.SetActive(true);
            if (!cutting.isBaked) MadeMeshes.On(go, cutting.meshes[i], cutting.hulls[i]);
            return go;
        }

        /// <summary>A body for a piece or a group of pieces, kg. (A loose piece comes from its mould with one.)</summary>
        internal static Rigidbody AddBody(GameObject go, float mass)
        {
            if (!go.TryGetComponent<Rigidbody>(out var rb)) rb = go.AddComponent<Rigidbody>();
            rb.mass = Mathf.Max(0.01f, mass);
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            int layer = RuptureManager.LayerFor(rb.mass, false);
            if (layer > 0) go.layer = layer;
            return rb;
        }

        /// <summary>What a piece weighs, kg.</summary>
        internal float MassOf(int i) => cutting.arrays[i].volume * target.Material.density;

        /// <summary>The mass of the loose pieces from this one on, kg.</summary>
        internal float FreedMass(int from)
        {
            float mass = 0f;
            for (int i = from; i < spawned.Count; i++) if (spawned[i]) mass += spawned[i].mass;
            return mass;
        }

        /// <summary>Everything it made goes.</summary>
        internal void Forget()
        {
            // (Switched off at once: an object is destroyed only when the frame ends, and until then a piece
            // would lie inside the object put back, and strike it in a physics step that comes first.)
            foreach (var go in made) if (go) { go.SetActive(false); RuptureRecorder.Remove(go); }
            made.Clear();
            spawned.Clear();
        }
    }
}
