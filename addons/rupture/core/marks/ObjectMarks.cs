// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>The marks on one object: on its mesh, or on what one bone of it carries. They go where it goes, and with it.</summary>
    sealed class ObjectMarks : IMarked, IDisposable
    {
        const float Whole = 0.9f;       // of what it covered: with less of it left its surface has moved out of its reach

        static readonly MarkPress press = new();

        readonly Transform frame;
        readonly Renderer shown;
        readonly List<(Mark mark, MarkCorner[] corners)> marks = new();
        readonly MarkMesh mesh = new();
        bool changed;

        /// <summary>Initializes a new instance of the <see cref="ObjectMarks"/> class.</summary>
        /// <param name="frame">What they move with.</param>
        /// <param name="shown">What draws the object: they show while it does.</param>
        internal ObjectMarks(Transform frame, Renderer shown)
        {
            this.frame = frame;
            this.shown = shown;
        }

        /// <summary>Whether the object is still there, with a mark on it.</summary>
        internal bool Lives => frame && shown && marks.Count > 0;

        /// <summary>What draws the object.</summary>
        internal Renderer Shown => shown;

        /// <summary>Its marks.</summary>
        internal IReadOnlyList<(Mark mark, MarkCorner[] corners)> All => marks;

        /// <summary>From its marks' space to the world.</summary>
        internal Matrix4x4 Frame => frame.localToWorldMatrix;

        /// <summary>Presses a mark onto it.</summary>
        /// <param name="mark">The mark. It becomes one of this object's.</param>
        /// <param name="inWorld">Where it goes, in the world.</param>
        /// <param name="points">What the object is drawn from, in the space of what draws it.</param>
        /// <param name="triangles">The corners of its triangles.</param>
        /// <returns>False if it touches nothing of the object.</returns>
        internal bool Take(Mark mark, MarkStamp inWorld, Vector3[] points, int[] triangles)
        {
            var toFrame = frame.worldToLocalMatrix;
            Lay(mark, inWorld.In(toFrame));
            press.Begin(mark.stamp, mark.Laid);
            press.Onto(points, triangles, toFrame * shown.localToWorldMatrix);
            return Keep(mark);
        }

        /// <summary>The object has another shape: its marks are pressed onto that.</summary>
        /// <param name="points">What it is drawn from now, in the space of what draws it.</param>
        /// <param name="triangles">The corners of its triangles.</param>
        /// <param name="deeper">How far its surface may have moved, m.</param>
        internal void PressAnew(Vector3[] points, int[] triangles, float deeper)
        {
            var toFrame = frame.worldToLocalMatrix * shown.localToWorldMatrix;
            for (int i = 0; i < marks.Count; i++)
            {
                var (mark, before) = marks[i];
                // (Only as deep as it takes: what lies behind the surface is not to get a mark too.)
                press.Begin(mark.stamp, mark.Laid);
                press.Onto(points, triangles, toFrame);
                var now = press.Take();
                if (AreaOf(now) < AreaOf(before) * Whole)
                {
                    press.Begin(mark.stamp.In(frame.localToWorldMatrix).Deeper(deeper).In(frame.worldToLocalMatrix), mark.Laid);
                    press.Onto(points, triangles, toFrame);
                    now = press.Take();
                }

                if (now.Length == 0) continue;
                marks[i] = (mark, now);
                changed = true;
            }
        }

        static float AreaOf(MarkCorner[] corners)
        {
            float twice = 0f;
            for (int i = 0; i + 2 < corners.Length; i += 3) twice += Vector3.Cross(corners[i + 1].at - corners[i].at, corners[i + 2].at - corners[i].at).magnitude;
            return twice;
        }

        /// <summary>Puts a mark on it as a flat picture, where its mesh cannot be read.</summary>
        /// <param name="mark">The mark. It becomes one of this object's.</param>
        /// <param name="inWorld">Where it goes, in the world.</param>
        /// <returns>True.</returns>
        internal bool TakeFlat(Mark mark, MarkStamp inWorld)
        {
            Lay(mark, inWorld.In(frame.worldToLocalMatrix));
            press.Begin(mark.stamp, mark.Laid);
            press.Onto(Square, SquareTriangles, mark.stamp.box);
            return Keep(mark);
        }

        static readonly Vector3[] Square = { new(-1f, -1f, 0f), new(1f, -1f, 0f), new(1f, 1f, 0f), new(-1f, 1f, 0f) };
        static readonly int[] SquareTriangles = { 0, 1, 2, 0, 2, 3 };

        void Lay(Mark mark, MarkStamp stamp)
        {
            mark.stamp = stamp;
            mark.under = 0;
            foreach (var (other, _) in marks) if (stamp.LiesOn(other.stamp)) mark.under++;
        }

        bool Keep(Mark mark)
        {
            if (press.Empty) return false;
            mark.on = this;
            marks.Add((mark, press.Take()));
            return changed = true;
        }

        /// <inheritdoc />
        public void Drop(Mark mark)
        {
            if (marks.RemoveAll(m => m.mark == mark) > 0) changed = true;
        }

        /// <summary>Draws them for this frame.</summary>
        internal void Draw()
        {
            if (changed)
            {
                changed = false;
                MarkMesh.Begin();
                foreach (var (mark, corners) in marks) MarkMesh.Add(corners, mark.InGlass);
                mesh.End();
            }

            if (shown.enabled && !shown.forceRenderingOff && shown.gameObject.activeInHierarchy) mesh.Draw(frame.localToWorldMatrix, shown.gameObject.layer);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            marks.Clear();
            mesh.Dispose();
        }
    }
}
