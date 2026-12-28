// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Where the mortar joints of a masonry surface are, over one texture tile: the bed joints (course
    /// boundaries) and, per course, the head joints between bricks. Measured from the surface's height map
    /// (<c>Rupture/Brick Layout From Height Map</c> in the editor), so a wall breaks along the joints you see.
    /// All positions are in tile units (0..1); <see cref="tileSize"/> is the tile's real size in metres.
    /// </summary>
    [CreateAssetMenu(menuName = "Rupture/Brick Layout", fileName = "BrickLayout")]
    public class BrickLayout : ScriptableObject
    {
        /// <summary>One course of bricks: its bed joints and its head joints.</summary>
        [System.Serializable]
        public class Course
        {
            /// <summary>Bottom and top bed joints, tile units (top may pass 1: the course wraps).</summary>
            [Tooltip("Bottom and top bed joints, tile units (top may pass 1: the course wraps).")]
            public float bottom, top;
            /// <summary>Head joints along the course, tile units, ascending in 0..1.</summary>
            [Tooltip("Head joints along the course, tile units, ascending in 0..1.")]
            public List<float> joints = new();
        }

        /// <summary>Real size of one texture tile, m.</summary>
        [Tooltip("Real size of one texture tile, m.")]
        public float tileSize = 1f;
        /// <summary>The courses up the tile, from the bottom.</summary>
        [Tooltip("The courses up the tile, from the bottom.")]
        public List<Course> courses = new();

        /// <summary>A plain running bond (half-brick offset), for when there is no height map.</summary>
        /// <param name="tileSize">Real size of one texture tile, m.</param>
        /// <param name="coursesPerTile">Courses up one tile.</param>
        /// <param name="bricksPerCourse">Bricks along one course of the tile.</param>
        /// <param name="rowOffset">Shift of every other course, in bricks (0.5: half a brick, so no head joints line up).</param>
        /// <param name="sizeVariation">Random change of each brick's length, as a share of it.</param>
        /// <param name="seed">The same seed makes the same layout.</param>
        public static BrickLayout RunningBond(float tileSize, int coursesPerTile, int bricksPerCourse, float rowOffset = 0.5f, float sizeVariation = 0f, int seed = 1)
        {
            var l = CreateInstance<BrickLayout>();
            l.tileSize = tileSize;
            var rng = new System.Random(seed);
            float brick = 1f / bricksPerCourse;
            for (int c = 0; c < coursesPerTile; c++)
            {
                var course = new Course { bottom = c / (float)coursesPerTile, top = (c + 1) / (float)coursesPerTile };
                float off = (c % 2) * rowOffset * brick;
                for (int k = 0; k < bricksPerCourse; k++)
                {
                    // Joint 0 stays put so the course still repeats across tiles.
                    float jitter = k == 0 ? 0f : ((float)rng.NextDouble() - 0.5f) * sizeVariation * brick;
                    course.joints.Add(off + k * brick + jitter);
                }
                l.courses.Add(course);
            }
            return l;
        }

        /// <summary>Bed joint heights (m, pattern space) between y0 and y1.</summary>
        public List<(float y, int course)> BedJoints(float y0, float y1)
        {
            var list = new List<(float, int)>();
            if (courses.Count == 0 || tileSize <= 0) return list;
            int t0 = Mathf.FloorToInt(y0 / tileSize) - 1, t1 = Mathf.CeilToInt(y1 / tileSize) + 1;
            for (int t = t0; t <= t1; t++)
                for (int c = 0; c < courses.Count; c++)
                {
                    float y = (t + courses[c].bottom) * tileSize;
                    if (y > y0 && y < y1) list.Add((y, c));
                }
            list.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return list;
        }

        /// <summary>The course a height (m, pattern space) lies in.</summary>
        public int CourseAt(float y)
        {
            if (courses.Count == 0) return -1;
            float v = Mathf.Repeat(y / tileSize, 1f);
            for (int c = 0; c < courses.Count; c++)
            {
                float b = courses[c].bottom, t = courses[c].top;
                if (v >= b && v < t) return c;
                if (t > 1f && v < t - 1f) return c;   // a course that wraps past the tile's top
            }
            return courses.Count - 1;
        }

        /// <summary>Head joint positions (m, pattern space) along a course between x0 and x1.</summary>
        public List<float> HeadJoints(int course, float x0, float x1)
        {
            var list = new List<float>();
            if (course < 0 || course >= courses.Count) return list;
            var j = courses[course].joints;
            int t0 = Mathf.FloorToInt(x0 / tileSize) - 1, t1 = Mathf.CeilToInt(x1 / tileSize) + 1;
            for (int t = t0; t <= t1; t++)
                foreach (float u in j)
                {
                    float x = (t + u) * tileSize;
                    if (x > x0 && x < x1) list.Add(x);
                }
            list.Sort();
            return list;
        }

        /// <summary>
        /// Measure a layout from a height map: mortar is low. Rows whose mean height is a local low are bed
        /// joints; inside each course, columns whose mean height is low are head joints.
        /// </summary>
        /// <param name="height">The height map, [x, y] across and up the tile.</param>
        /// <param name="tileSize">Real size of the tile, m.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "S2368", Justification = "A height map is a grid: a 2D array is its plain form.")]
        public static BrickLayout FromHeight(float[,] height, float tileSize)
        {
            int w = height.GetLength(0), h = height.GetLength(1);
            var l = CreateInstance<BrickLayout>();
            l.tileSize = tileSize;
            // Bed joints: mean height per row, smoothed, local minima well below the median.
            var row = new float[h];
            for (int y = 0; y < h; y++)
            {
                float s = 0;
                for (int x = 0; x < w; x++) s += height[x, y];
                row[y] = s / w;
            }
            var beds = Lows(row, minGap: h / 40);
            if (beds.Count < 2) return RunningBond(tileSize, 14, 5);
            for (int i = 0; i < beds.Count; i++)
            {
                int b = beds[i], t = i + 1 < beds.Count ? beds[i + 1] : beds[0] + h;
                var course = new Course { bottom = b / (float)h, top = t / (float)h };
                // Head joints: mean over the middle half of the course's rows.
                int r0 = b + (t - b) / 4, r1 = b + 3 * (t - b) / 4;
                var col = new float[w];
                for (int x = 0; x < w; x++)
                {
                    float s = 0; int n = 0;
                    for (int y = r0; y <= r1; y++) { s += height[x, y % h]; n++; }
                    col[x] = s / Mathf.Max(1, n);
                }
                foreach (int x in Lows(col, minGap: w / 30)) course.joints.Add(x / (float)w);
                l.courses.Add(course);
            }
            return l;
        }

        /// <summary>Indices of the joint lines in a 1D profile: runs clearly below the profile's median, by their middles.</summary>
        static List<int> Lows(float[] v, int minGap)
        {
            int n = v.Length;
            var sorted = (float[])v.Clone();
            System.Array.Sort(sorted);
            float median = sorted[n / 2], low = sorted[n / 100];   // (mortar can be a few hundredths of the tile)
            float cut = low + (median - low) * 0.5f;
            var result = new List<int>();
            // Start at a point above the cut so a run that wraps round the tile's edge is seen whole.
            int start = 0;
            for (int i = 0; i < n; i++) if (v[i] > cut) { start = i; break; }
            int runStart = -1;
            for (int k = 1; k <= n; k++)
            {
                int i = (start + k) % n;
                bool lowHere = v[i] <= cut;
                if (lowHere && runStart < 0) runStart = k;
                if (!lowHere && runStart >= 0)
                {
                    int mid = (start + (runStart + k - 1) / 2) % n;
                    if (result.Count == 0 || Mathf.Abs(mid - result[^1]) >= minGap) result.Add(mid);
                    runStart = -1;
                }
            }
            result.Sort();
            return result;
        }
    }
}
