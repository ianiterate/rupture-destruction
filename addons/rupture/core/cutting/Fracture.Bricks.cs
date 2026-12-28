// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Bricks: cut along the joints of a brick layout.
    public static partial class Fracture
    {
        static BrickLayout defaultBond;

        // (Made on the main thread: whoever cuts on another sets it as the layout first.)
        internal static BrickLayout PlainBond
        {
            get
            {
                if (!defaultBond) defaultBond = BrickLayout.RunningBond(1f, 14, 5, 0.5f, 0.1f);
                return defaultBond;
            }
        }

        /// <summary>
        /// Cut a solid along the joints of a brick layout: first into courses at the bed joints, then each
        /// course into bricks at its head joints. Every brick is a closed solid.
        /// </summary>
        /// <param name="part">The closed part to cut.</param>
        /// <param name="layout">Where the joints are.</param>
        /// <param name="frame">From the part's space to the layout's (x along the courses, y up).</param>
        /// <param name="minVolume">Smaller bits than this are left out, m3.</param>
        /// <param name="patternCentre">The middle of the fine zone, in the layout's space.</param>
        /// <param name="fineRadius">Within this distance of it every brick comes apart, m.</param>
        /// <param name="coarseStep">Further off, cut at every this many bricks (x) and courses (y).</param>
        /// <param name="split">The share of single bricks that break through as well.</param>
        /// <param name="seed">The same seed breaks the same bricks.</param>
        /// <returns>The bricks, and further off the stepped sections of brickwork.</returns>
        public static List<MeshSlicer.Part> Bricks(MeshSlicer.Part part, BrickLayout layout, Matrix4x4 frame, float minVolume,
            Vector3 patternCentre = default, float fineRadius = float.MaxValue, Vector2Int coarseStep = default, float split = 0f, int seed = 0)
        {
            var wall = new Wall
            {
                layout = layout, frame = frame, minVolume = minVolume, centre = patternCentre, fineRadius = fineRadius,
                everyCourse = Mathf.Max(1, coarseStep.x), everyBrick = Mathf.Max(1, coarseStep.y), split = split, rng = new System.Random(seed),
            };
            foreach (var (strip, from, to) in wall.Courses(part)) wall.CutCourse(strip, from, to);
            return wall.bricks;
        }

        // A wall being taken apart along its joints. Heights and places are in the layout's space.
        sealed class Wall
        {
            internal readonly List<MeshSlicer.Part> bricks = new();
            internal BrickLayout layout;
            internal Matrix4x4 frame;
            internal Vector3 centre;
            internal float minVolume, fineRadius, split;
            internal int everyCourse, everyBrick;
            internal System.Random rng;

            bool Fine(float x, float y) => (new Vector2(x, y) - new Vector2(centre.x, centre.y)).sqrMagnitude <= fineRadius * fineRadius;

            // One strip is cut off at each bed joint, from the bottom up (every few joints away from the fine zone, so
            // far-off brickwork comes away in stepped sections).
            internal List<(MeshSlicer.Part strip, float from, float to)> Courses(MeshSlicer.Part rest)
            {
                PatternRange(rest, frame, out Vector3 lo, out Vector3 hi);
                var strips = new List<(MeshSlicer.Part strip, float from, float to)>();
                float below = lo.y;
                int coarse = 0;
                foreach (var (y, _) in layout.BedJoints(lo.y + 1e-4f, hi.y - 1e-4f))
                {
                    if (rest == null) break;
                    if (Mathf.Abs(y - centre.y) > fineRadius && coarse++ % everyCourse != 0) continue;
                    if (!MeshSlicer.Slice(rest, PatternPlane(frame, Vector3.up, y), out var above, out var strip)) continue;
                    strips.Add((strip, below, y));
                    rest = above;
                    below = y;
                }

                if (rest != null) strips.Add((rest, below, hi.y));
                return strips;
            }

            // A strip is cut at its course's head joints (every few, away from the fine zone). One of several courses, far
            // off, is cut at the joints of its bottom course.
            internal void CutCourse(MeshSlicer.Part strip, float from, float to)
            {
                float middle = (from + to) * 0.5f;
                PatternRange(strip, frame, out Vector3 lo, out Vector3 hi);
                int coarse = 0;
                foreach (float x in layout.HeadJoints(layout.CourseAt(from + 1e-3f), lo.x + 1e-4f, hi.x - 1e-4f))
                {
                    if (strip == null) break;
                    bool fine = Fine(x, middle);
                    if (!fine && coarse++ % everyBrick != 0) continue;
                    if (!MeshSlicer.Slice(strip, PatternPlane(frame, Vector3.right, x), out var right, out var left)) continue;
                    Add(left, fine);
                    strip = right;
                }

                if (strip != null) Add(strip, Fine(hi.x, middle));
            }

            // (A single brick, not a stepped section, can break through as well.)
            void Add(MeshSlicer.Part brick, bool single)
            {
                if (MeshSlicer.Volume(brick) < minVolume) return;
                if (single && split > 0f && rng.NextDouble() < split && BreaksThrough(brick, out var one, out var other))
                {
                    bricks.Add(one);
                    bricks.Add(other);
                }
                else
                {
                    bricks.Add(brick);
                }
            }

            // Cut across at a random place along it, the cut leaning a little, so not every brick comes out whole.
            bool BreaksThrough(MeshSlicer.Part brick, out MeshSlicer.Part one, out MeshSlicer.Part other)
            {
                PatternRange(brick, frame, out Vector3 lo, out Vector3 hi);
                float x = Mathf.Lerp(lo.x, hi.x, 0.3f + 0.4f * (float)rng.NextDouble());
                var leaning = new Vector3(1f, ((float)rng.NextDouble() - 0.5f) * 0.8f, ((float)rng.NextDouble() - 0.5f) * 0.4f).normalized;
                var back = frame.inverse;
                var plane = new Plane(back.MultiplyVector(leaning).normalized, back.MultiplyPoint3x4(new Vector3(x, (lo.y + hi.y) * 0.5f, (lo.z + hi.z) * 0.5f)));
                return MeshSlicer.Slice(brick, plane, out one, out other) && MeshSlicer.Volume(one) >= minVolume && MeshSlicer.Volume(other) >= minVolume;
            }
        }

        static void PatternRange(MeshSlicer.Part part, Matrix4x4 frame, out Vector3 lo, out Vector3 hi)
        {
            lo = Vector3.one * float.MaxValue; hi = Vector3.one * float.MinValue;
            foreach (var t in part.tris)
                foreach (var v in t)
                {
                    Vector3 p = frame.MultiplyPoint3x4(v);
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
        }

        /// <summary>The plane {p : dot(n, F p) = d} of pattern space, in the part's own space.</summary>
        static Plane PatternPlane(Matrix4x4 frame, Vector3 n, float d)
        {
            Vector3 np = frame.transpose.MultiplyVector(n);
            float len = np.magnitude;
            float dist = d - Vector3.Dot(n, (Vector3)frame.GetColumn(3));
            // Plane stores the normal and -distance: points p with dot(np, p) - dist = 0.
            return new Plane(np / len, -dist / len);
        }
    }
}
