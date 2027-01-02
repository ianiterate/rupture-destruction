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
        /// <summary>Most pieces of breakable objects that are made before anything strikes them, and wait out of sight (0: none). Making its pieces is most of what the frame costs in which an object breaks. A few are made in each frame while the objects stand, the first to be cut first; an object whose pieces do not fit under the limit any more has them made when it breaks. Each waiting piece takes a few kB of memory.</summary>
        [Min(0), Tooltip("Most pieces of breakable objects that are made before anything strikes them, and wait out of sight (0: none). Making its pieces is most of what the frame costs in which an object breaks. A few are made in each frame while the objects stand, the first to be cut first; an object whose pieces do not fit under the limit any more has them made when it breaks. Each waiting piece takes a few kB of memory.")]
        public int piecesAhead = UsualPiecesAhead;

        /// <summary>The time a frame spends on making pieces ahead, over all objects, ms. More of it has them ready sooner after a level starts, and makes each frame until then that much longer.</summary>
        [Min(0.05f), Tooltip("The time a frame spends on making pieces ahead, over all objects, ms. More of it has them ready sooner after a level starts, and makes each frame until then that much longer.")]
        public float piecesAheadTime = UsualAheadTime;
#if GODOT
        // (Not in Godot: there it made no frame shorter, and pieces that come into its physics a few at a time let the same blow bring another collapse.)
        internal static bool ReadyForFirstBlow => false;
        internal static bool ReadyToBurst => false;
#else
        /// <summary>The pieces made ahead of an object that stands still and holds together wait complete, with their colliders, out of reach of everything and not drawn, and all come in at the first blow: the frame of that blow is much shorter. What breaks, and how, is the same. Off: that frame has to put each of them up, and they take less memory until then.</summary>
        [Tooltip("The pieces made ahead of an object that stands still and holds together wait complete, with their colliders, out of reach of everything and not drawn, and all come in at the first blow: the frame of that blow is much shorter. What breaks, and how, is the same. Off: that frame has to put each of them up, and they take less memory until then.")]
        public bool readyForFirstBlow = true;

        internal static bool ReadyForFirstBlow => !instance || instance.readyForFirstBlow;

        /// <summary>The same for objects that do not hold together: their pieces wait as sleeping bodies, out of reach of everything and not drawn, and all come in at the blow. The blow itself takes less than half the time, and the longest frame is a fifth shorter. What breaks is the same; where the rubble comes to rest can differ a little. Each frame until then pays for it: about 0.1 ms for 3,000 waiting pieces on a fast computer. Code that looks through all bodies in the scene finds them too, 10 km up: leave out what is above 9 km. Off: they wait switched off, and the blow switches each of them on. Not with a <see cref="RuptureWorld"/>.</summary>
        [Tooltip("The same for objects that do not hold together: their pieces wait as sleeping bodies, out of reach of everything and not drawn, and all come in at the blow. The blow itself takes less than half the time, and the longest frame is a fifth shorter. What breaks is the same; where the rubble comes to rest can differ a little. Each frame until then pays for it: about 0.1 ms for 3,000 waiting pieces on a fast computer. Code that looks through all bodies in the scene finds them too, 10 km up: leave out what is above 9 km. Off: they wait switched off, and the blow switches each of them on. Not with a Rupture World.")]
        public bool readyToBurst = true;

        internal static bool ReadyToBurst => !instance || instance.readyToBurst;

        /// <summary>Draws the pieces of broken objects together, in one mesh for each material, where the graphics card has compute shaders. By themselves each takes a draw or more and again for its shadow, which is most of what many pieces cost the processor. They join a few in a frame, from 150 pieces in the scene on. See-through ones, and those that can break again, go on drawing themselves. What the game changes about a piece's renderer shows after a moment; for at once, see <see cref="DrawAlone"/>.</summary>
        [Tooltip("Draws the pieces of broken objects together, in one mesh for each material, where the graphics card has compute shaders. By themselves each takes a draw or more and again for its shadow, which is most of what many pieces cost the processor. They join a few in a frame, from 150 pieces in the scene on. See-through ones, and those that can break again, go on drawing themselves. What the game changes about a piece's renderer shows after a moment; for at once, see DrawAlone in the manual.")]
        public bool mergeLoosePieces = true;

        /// <summary>Has a piece of a broken object drawn by its own renderer again, at once: call it before you give the piece another material or hide it. Left as it was, it is drawn with the others again after a moment.</summary>
        /// <param name="piece">The piece. Nothing happens if it is not drawn with others.</param>
        public static void DrawAlone(GameObject piece) => Baked.MergedLoose.Alone(piece);
#endif

        // An object is in pieces now: they may be drawn with others. (Told once for all of them: this is in the frame of the break.)
        internal static void MayMerge(BreakableObject broken)
        {
#if !GODOT
            if (!instance || instance.mergeLoosePieces) Baked.MergedLoose.Ask(broken);
#endif
        }

        // The same for one that came loose, which can put it on another layer.
        internal static void MayMerge(GameObject piece)
        {
#if !GODOT
            if (!instance || instance.mergeLoosePieces) Baked.MergedLoose.Ask(piece);
#endif
        }

        // A piece got another mesh.
        internal static void Reshaped(GameObject piece)
        {
#if !GODOT
            Baked.MergedLoose.Alone(piece);
#endif
        }

        const float UsualAheadTime = 0.5f;
        internal static float PiecesAheadTime => instance ? instance.piecesAheadTime : UsualAheadTime;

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

#if !GODOT
        bool merging;

        // There is something that can break: what draws its pieces is made before the blow, which has enough to do.
        internal static void StandIn()
        {
            if (instance || FindAnyObjectByType<RuptureManager>()) return;
            new GameObject("RuptureManager").AddComponent<RuptureManager>().standsIn = true;
        }

        void FollowMerging()
        {
            if (mergeLoosePieces && BreakableObject.Everything.Count > 0) Baked.MergedLoose.Begin(this);
            if (merging == mergeLoosePieces) return;
            merging = mergeLoosePieces;
            if (merging) Baked.MergedLoose.AskAll();
        }
#endif

        void UpdatePieces()
        {
#if !GODOT
            FollowMerging();
#endif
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
