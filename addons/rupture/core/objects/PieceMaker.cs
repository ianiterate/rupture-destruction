// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Makes the pieces an object breaks into, and keeps all it made to be taken away again.</summary>
    sealed class PieceMaker
    {
        readonly PieceBones bones;
        readonly ReadyPieces ahead;

        /// <summary>Everything a break made (pieces and the roots of their groups), to take away again.</summary>
        internal readonly List<GameObject> made = new();
        /// <summary>The bodies of the pieces that came loose.</summary>
        internal readonly List<Rigidbody> spawned = new();

        /// <summary>Initializes a new instance of the <see cref="PieceMaker"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal PieceMaker(BreakableObject target)
        {
            bones = target.Bones;
            ahead = target.Ahead;
        }

        /// <summary>One of the pieces it was cut into, where the whole one stands, or on its bone.</summary>
        /// <param name="i">Which.</param>
        /// <param name="mould">What it is cast in. (Not asked for the pieces that were made ahead.)</param>
        /// <param name="parent">What it hangs under, or null.</param>
        internal GameObject Make(int i, PieceMould mould, Transform parent)
        {
            var go = i < ahead.Count ? ahead.Take(i, parent) : ahead.Cast(i, mould);
            made.Add(go);
            bones.OntoPose(go, i);
            go.SetActive(true);
            return go;
        }

        /// <summary>Whether pieces stand by to come in all at once (see <see cref="ReadyPieces.ComeIn"/>).</summary>
        internal bool SomeStandBy => ahead.StandsBy && ahead.Count > 0;

        /// <summary>What those that stood by hang under, now where the whole one stands.</summary>
        internal Transform ComeIn() => ahead.ComeIn();

        /// <summary>One of those that came in, drawn from here on. Null: it was not made ahead.</summary>
        internal GameObject Show(int i)
        {
            if (!ahead.StandsBy || i >= ahead.Count) return null;
            var go = ahead.At(i);
            made.Add(go);
            ahead.Draw(i);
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
        internal float MassOf(int i) => ahead.MassOf(i);

        /// <summary>The mass of the loose pieces from this one on, kg.</summary>
        internal float FreedMass(int from)
        {
            float mass = 0f;
            for (int i = from; i < spawned.Count; i++) if (spawned[i]) mass += spawned[i].mass;
            return mass;
        }

        /// <summary>What the pieces are cast in that were not made ahead. Null: all were.</summary>
        /// <param name="whole">What breaks.</param>
        /// <param name="drawn">What draws it, or null.</param>
        /// <param name="parent">What they hang under, or null.</param>
        /// <param name="count">How many pieces there are.</param>
        /// <param name="loose">Whether each is a body of its own.</param>
        internal PieceMould MouldForRest(Transform whole, Renderer drawn, Transform parent, int count, bool loose) =>
            count > ahead.Count ? new PieceMould(whole, drawn, parent, count - ahead.Count, loose) : null;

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
