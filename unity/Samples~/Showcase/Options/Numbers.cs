using System;
using System.Globalization;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Numbers as people read and type them, and the numbers in a point or a box.</summary>
    static class Numbers
    {
        /// <summary>A number with no more digits than it needs; large ones with k or M.</summary>
        internal static string Read(double v)
        {
            double size = Math.Abs(v);
            if (size >= 1e6) return Round(v / 1e6, "0.##") + "M";
            if (size >= 1e4) return Round(v / 1e3, "0.##") + "k";
            return Round(v, size >= 100.0 ? "0.#" : "0.###");
        }

        /// <summary>The same with what it is counted in: 2.5 s, 12000 kg, 150 kJ, 3 MPa.</summary>
        /// <param name="v">The number.</param>
        /// <param name="unit">What it is counted in; empty for nothing.</param>
        internal static string Read(double v, string unit)
        {
            if (unit.Length == 0) return Read(v);
            double size = Math.Abs(v);
            if (size < 1e4) return $"{Read(v)} {unit}";
            if (unit[0] is not ('J' or 'P')) return $"{Round(v, "0")} {unit}";
            var (by, much) = size >= 1e9 ? (1e9, "G") : size >= 1e6 ? (1e6, "M") : (1e3, "k");
            return $"{Round(v / by, "0.##")} {much}{unit}";
        }

        static string Round(double v, string how) => v.ToString(how, CultureInfo.InvariantCulture);

        /// <summary>What was typed: "2.5", "2,5", "6M", "10 s".</summary>
        /// <param name="text">It.</param>
        /// <param name="v">The number.</param>
        /// <returns>Whether there is a number in it.</returns>
        internal static bool Hear(string text, out double v)
        {
            string said = text.Trim().Replace(',', '.');
            int end = 0;
            while (end < said.Length && (said[end] is (>= '0' and <= '9') or '.' or '-' or '+')) end++;
            if (!double.TryParse(said.AsSpan(0, end), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return false;
            string after = said.Substring(end).Trim();
            if (after.StartsWith('G')) v *= 1e9;
            else if (after.StartsWith('M')) v *= 1e6;
            else if (after.StartsWith('k') && !after.StartsWith("kg", StringComparison.Ordinal)) v *= 1e3;
            return true;
        }

        /// <summary>The numbers in a point, a box or a part of a picture.</summary>
        internal static float[] Of(object v) => v switch
        {
            Vector2 p => new[] { p.x, p.y },
            Vector3 p => new[] { p.x, p.y, p.z },
            Rect r => new[] { r.x, r.y, r.width, r.height },
            Bounds b => new[] { b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z },
            _ => throw new ArgumentException($"{v.GetType().Name} is not made of numbers", nameof(v)),
        };

        /// <summary>The other way round.</summary>
        /// <param name="n">The numbers.</param>
        /// <param name="like">A value of the kind they are to make.</param>
        internal static object Join(float[] n, object like) => like switch
        {
            Vector2 => new Vector2(n[0], n[1]),
            Rect => new Rect(n[0], n[1], n[2], n[3]),
            Bounds => new Bounds(new Vector3(n[0], n[1], n[2]), new Vector3(n[3], n[4], n[5])),
            _ => new Vector3(n[0], n[1], n[2]),
        };
    }
}
