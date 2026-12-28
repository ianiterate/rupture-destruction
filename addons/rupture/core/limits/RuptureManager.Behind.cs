// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // For games whose camera does not look back: what it has left behind costs no physics any more.
    public partial class RuptureManager
    {
        /// <summary>Freezes loose pieces that the camera has left behind, those of baked buildings and of breakable objects alike. One that was still falling goes on when the camera comes near again; after 5 seconds a part of a building is put down instead and joins the settled rubble. Left alone is what something rests on that stays, and what may yet hit a building in view. With a low Max Bodies it frees no time: pieces in view take the places of those it stops. Off by default.</summary>
        [Header("Left behind"), Tooltip("Freezes loose pieces that the camera has left behind, those of baked buildings and of breakable objects alike. One that was still falling goes on when the camera comes near again; after 5 seconds a part of a building is put down instead and joins the settled rubble. Left alone is what something rests on that stays, and what may yet hit a building in view. With a low Max Bodies it frees no time: pieces in view take the places of those it stops. Off by default.")]
        public bool freezeBehind;
        /// <summary>The camera that does not look back. None: the main camera.</summary>
        [Tooltip("The camera that does not look back. None: the main camera.")]
        public Camera behindCamera;
        /// <summary>How long a piece has been out of view before it is frozen, s.</summary>
        [Min(0f), Tooltip("How long a piece has been out of view before it is frozen, s.")]
        public float behindTime = 0.7f;
        /// <summary>How far outside the view it is by then, m.</summary>
        [Min(0f), Tooltip("How far outside the view it is by then, m.")]
        public float behindDistance = 6f;
        /// <summary>Nobody comes back there: such pieces are removed, settled ones too, in place of being frozen. <see cref="Baked.BakedBuilding.Restore"/> and <see cref="BreakableObject.Restore"/> still bring everything back.</summary>
        [Tooltip("Nobody comes back there: such pieces are removed, settled ones too, in place of being frozen. Restore still brings everything back.")]
        public bool removeBehind;

        readonly LeftBehind leftBehind = new();
        readonly List<LeftPart> looseParts = new();
        RuptureBehindStep behindStep;

        /// <summary>Pieces stopped behind the camera now, which go on when it comes near again (see <see cref="freezeBehind"/>).</summary>
        public int HeldBehind => leftBehind.Held;

        Camera BehindCamera => behindCamera ? behindCamera : Camera.main;

        void WatchBehind()
        {
            if (freezeBehind == (bool)behindStep) return;
            if (freezeBehind)
            {
                behindStep = gameObject.AddComponent<RuptureBehindStep>();
                behindStep.manager = this;
                return;
            }

            Disposal.Drop(ref behindStep);
            leftBehind.LetAllGoOn(this);
        }

        internal void StepBehind()
        {
            // (A playback holds the pieces, and may well look back.)
            if (!freezeBehind || RuptureRecorder.AnyPlaying) return;
            var camera = BehindCamera;
            if (camera) leftBehind.Step(this, camera);
        }

        // The loose pieces of breakable objects, and their parts that fall as one.
        internal List<LeftPart> LooseParts()
        {
            looseParts.Clear();
            foreach (var piece in loose)
            {
                var left = piece.Left;
                if (left != null) looseParts.Add(left);
            }

            foreach (var one in BreakableObject.Everything) one.Held.AddFallingParts(looseParts);
            return looseParts;
        }

        void OnDrawGizmosSelected()
        {
            var camera = freezeBehind ? BehindCamera : null;
            if (!camera) return;
            var view = new OutOfView();
            view.Look(camera);
            Gizmos.color = new Color(1f, 0.5f, 0.1f);
            view.Draw(behindDistance);
        }
    }
}
