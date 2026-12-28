// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>The object as one: it leaves the scene to its pieces when it breaks, and stands there again as it did when it is put back.</summary>
    sealed class WholeObject
    {
        readonly BreakableObject target;
        readonly Transform transform;
        readonly ObjectSources sources;
        readonly BreakingAgain again;
        readonly HeldPieces held;

        // What a break switched off, and how its body was set just before.
        readonly List<Collider> hidden = new();
        readonly List<Renderer> hiddenAlong = new();
        bool startKinematic, startDetects, hadBody;

        /// <summary>Initializes a new instance of the <see cref="WholeObject"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal WholeObject(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            sources = target.Sources;
            again = target.Again;
            held = target.Held;
        }

        /// <summary>Whether it still stands as it was made, and where. (A piece that can break again is rubble, not a building.)</summary>
        internal bool Stands(out Bounds bounds)
        {
            bool stands = !target.IsBroken && !again.pieceOf && sources.shown;
            bounds = stands ? sources.ShownBounds() : default;
            return stands;
        }

        /// <summary>The whole object is gone; it stays (disabled) only to own its pieces' lifetime.</summary>
        internal void Gone(Vector3 point, float energy, bool tell = true)
        {
            Hide();
            // Holding together, each blow reports what it frees, and each freed piece has its own life (see ObjectBreaking).
            if (held.objects == null) RuptureEvents.RaiseFractured(point, energy, target.Material, target.Volume);
            if (tell) target.TellBroken(point);
            RuptureMarks.HandOver(target);
            again.HandOver();
        }

        /// <summary>The whole object leaves the scene to its pieces: not drawn, not collided with, not moved.</summary>
        internal void Hide()
        {
            if (sources.shown && sources.shown.enabled) { sources.shown.enabled = false; RuptureRecorder.Switched(sources.shown, false); }
            hidden.Clear();
            HideAlong();
            foreach (var c in target.GetComponentsInChildren<Collider>())
                // (Its own pieces can sit among its children: those that stay on its bones. They are what is struck from now on.)
                if (c.enabled && !c.TryGetComponent<RupturePiece>(out _)) { c.enabled = false; hidden.Add(c); }
            hadBody = target.body;
            if (!target.body) return;
            startKinematic = target.body.isKinematic; startDetects = target.body.detectCollisions;
            target.body.isKinematic = true; target.body.detectCollisions = false;
        }

        // What breaks along with it leaves the scene with it...
        void HideAlong()
        {
            hiddenAlong.Clear();
            foreach (var r in sources.Along())
            {
                if (r.enabled) { r.enabled = false; hiddenAlong.Add(r); RuptureRecorder.Switched(r, false); }
                foreach (var c in r.GetComponents<Collider>()) if (c.enabled) { c.enabled = false; hidden.Add(c); }
            }
        }

        /// <summary>Where it stood when the scene started, drawn, solid and at rest: undoes Hide.</summary>
        internal void StandAgain()
        {
            transform.SetLocalPositionAndRotation(target.start.position, target.start.rotation);
            if (sources.shown && !sources.shown.enabled) { sources.shown.enabled = true; RuptureRecorder.Switched(sources.shown, true); }
            ShowAlong();
            foreach (var c in hidden) if (c) c.enabled = true;
            hidden.Clear();
            if (!target.body || !hadBody) return;
            target.body.detectCollisions = startDetects;
            target.body.isKinematic = startKinematic;
            if (startKinematic) return;
            target.body.linearVelocity = Vector3.zero;
            target.body.angularVelocity = Vector3.zero;
        }

        // ...and comes back with it.
        void ShowAlong()
        {
            foreach (var r in hiddenAlong) if (r) { r.enabled = true; RuptureRecorder.Switched(r, true); }
            hiddenAlong.Clear();
        }
    }
}
