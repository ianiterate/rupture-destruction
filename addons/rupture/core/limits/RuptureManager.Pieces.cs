// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // The loose pieces of breakable objects: how long each lives, how it leaves, how many there may be at once,
    // and how much of a frame breaking may take.
    public partial class RuptureManager
    {
        /// <summary>Most loose pieces of breakable objects in the scene at once (0: no limit). Past it, the oldest leave early, shrinking away.</summary>
        [Header("Breakable objects")]
        [Min(0), Tooltip("Most loose pieces of breakable objects in the scene at once (0: no limit). Past it, the oldest leave early, shrinking away.")]
        public int maxLoosePieces = 0;
        /// <summary>The time breaking objects may take in one frame, ms (0: no limit). Once a frame has spent it, objects struck later in that frame break in the next one instead.</summary>
        [Min(0f), Tooltip("The time breaking objects may take in one frame, ms (0: no limit). Once a frame has spent it, objects struck later in that frame break in the next one instead.")]
        public float breakBudget = 0f;
        /// <summary>Most pieces of breakable objects that are made before anything strikes them and wait, switched off (0: none). Making its pieces is most of what the frame costs in which an object breaks. A few are made in each frame while the objects stand, the first to be cut first; an object whose pieces do not fit under the limit any more has them made when it breaks. Each waiting piece takes a few kB of memory.</summary>
        [Min(0), Tooltip("Most pieces of breakable objects that are made before anything strikes them and wait, switched off (0: none). Making its pieces is most of what the frame costs in which an object breaks. A few are made in each frame while the objects stand, the first to be cut first; an object whose pieces do not fit under the limit any more has them made when it breaks. Each waiting piece takes a few kB of memory.")]
        public int piecesAhead = UsualPiecesAhead;

        const int UsualPiecesAhead = 3000;
        // (Asked for in every frame: no manager is made for it.)
        internal static int MostPiecesAhead => instance ? instance.piecesAhead : UsualPiecesAhead;

        /// <summary>Loose pieces of breakable objects in the scene now.</summary>
        public static int LoosePieces => instance ? instance.loose.Count : 0;

        readonly List<LoosePiece> loose = new();
        readonly System.Diagnostics.Stopwatch breaking = new();
        int breakingFrame = -1;

        /// <summary>Whether this frame still has time to break another object (see <see cref="breakBudget"/>).</summary>
        public static bool CanBreakNow
        {
            get
            {
                var m = instance;
                if (!m || m.breakBudget <= 0f || m.breakingFrame != Time.frameCount) return true;
                return m.breaking.Elapsed.TotalMilliseconds < m.breakBudget;
            }
        }

        // Times a break, for the frame's budget.
        internal static void BeginBreak()
        {
            var m = Instance;
            if (!m) return;
            if (m.breakingFrame != Time.frameCount) { m.breakingFrame = Time.frameCount; m.breaking.Reset(); }
            m.breaking.Start();
        }

        internal static void EndBreak()
        {
            if (instance) instance.breaking.Stop();
        }

        // A loose piece from now on: counted, and ended when its life is over (0: it stays until the limit says otherwise).
        internal static void Track(Rigidbody body, float life, PieceEnd end, float fade, bool fromRest)
        {
            var m = Instance;
            if (!m || !body) return;
            m.loose.Add(new LoosePiece(body, life, end, fade, fromRest));
        }

        void UpdatePieces()
        {
            // (A playback holds the pieces: their time goes on after it.)
            if (RuptureRecorder.AnyPlaying) return;
            float now = Time.time;
            int over = maxLoosePieces > 0 ? loose.Count - maxLoosePieces : 0;
            // The list is kept oldest first: what stays is moved down over what has gone.
            int kept = 0;
            for (int i = 0; i < loose.Count; i++)
            {
                var p = loose[i];
                if (p.IsGone) { over--; continue; }
                if (over > 0 && !p.Leaves) { over--; p.MakeRoom(now); }
                if (!p.Follow(now)) loose[kept++] = p;
            }
            loose.RemoveRange(kept, loose.Count - kept);
        }
    }
}
