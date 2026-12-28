// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>One loose piece of a breakable object: how long it stays, and how it leaves the scene.</summary>
    sealed class LoosePiece
    {
        const float Quickly = 0.4f;     // s, that one takes at most to make room for others

        readonly Rigidbody body;
        readonly float life;
        readonly bool fromRest;         // its life begins once it lies still
        Transform piece;
        PieceEnd end;
        float fade, endsAt, started, depth;
        Vector3 scale, from;
        LeftPart left;

        /// <summary>Initializes a new instance of the <see cref="LoosePiece"/> class: a piece that has just come loose.</summary>
        internal LoosePiece(Rigidbody body, float life, PieceEnd end, float fade, bool fromRest)
        {
            this.body = body; this.life = life; this.end = end; this.fromRest = fromRest;
            this.fade = Mathf.Max(0.01f, fade);
            piece = body.transform;
            endsAt = life > 0f && !fromRest ? Time.time + life : float.PositiveInfinity;
        }

        /// <summary>Whether something else took it out of the scene.</summary>
        internal bool IsGone => !piece;

        /// <summary>Whether it is on its way out.</summary>
        internal bool Leaves { get; private set; }

        /// <summary>What is known of it for when the camera leaves it behind. Null: it is on its way out, or no body any more.</summary>
        internal LeftPart Left => IsGone || !body || Leaves ? null : left ??= new LeftPiece(body, TakeAway);

        /// <summary>There are too many: it leaves now, and quickly.</summary>
        internal void MakeRoom(float now)
        {
            if (end == PieceEnd.Freeze) end = PieceEnd.Shrink;
            fade = Mathf.Min(fade, Quickly);
            BeginToLeave(now);
        }

        /// <summary>One frame of it.</summary>
        /// <returns>True once it has left.</returns>
        internal bool Follow(float now)
        {
            if (!Leaves) Live(now);
            return Leaves && Leave(now);
        }

        void Live(float now)
        {
            if (now >= endsAt) BeginToLeave(now);
            else if (fromRest && life > 0f && float.IsPositiveInfinity(endsAt) && LiesStill) endsAt = now + life;
        }

        bool LiesStill => !body || body.IsSleeping() || body.linearVelocity.sqrMagnitude < 0.01f;

        void BeginToLeave(float now)
        {
            Leaves = true; started = now;
            scale = piece.localScale; from = piece.position;
            if (end != PieceEnd.Sink && end != PieceEnd.Shrink) return;
            // It no longer collides or moves by physics.
            if (body) { body.isKinematic = true; body.detectCollisions = false; }
            depth = piece.TryGetComponent<Renderer>(out var drawn) ? drawn.bounds.size.y + 0.05f : 0.2f;
        }

        // One frame of its leaving. True once that is over.
        bool Leave(float now)
        {
            float t = Mathf.Clamp01((now - started) / fade);
            switch (end)
            {
                case PieceEnd.Freeze:
                    if (body) Object.Destroy(body);
                    return true;
                case PieceEnd.Sink:
                    piece.position = from + Vector3.down * (depth * t);
                    break;
                case PieceEnd.Shrink:
                    piece.localScale = scale * (1f - t);
                    break;
                default:
                    t = 1f;
                    break;
            }

            if (t < 1f) return false;
            RuptureRecorder.Remove(piece.gameObject);
            return true;
        }

        void TakeAway()
        {
            RuptureRecorder.Remove(piece.gameObject);
            piece = null;
        }
    }
}
