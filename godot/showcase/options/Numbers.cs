using System;
using System.Globalization;
using Godot;

namespace Rupture.Showcase;

/// <summary>Numbers as people read and type them, and the numbers in a point or a box.</summary>
static class Numbers
{
    /// <summary>A number with no more digits than it needs; large ones with k or M.</summary>
    internal static string Read(double v)
    {
        double size = Math.Abs(v);
        if (size >= 1e6) return (v / 1e6).ToString("0.##", CultureInfo.InvariantCulture) + "M";
        if (size >= 1e4) return (v / 1e3).ToString("0.##", CultureInfo.InvariantCulture) + "k";
        return v.ToString(size >= 100.0 ? "0.#" : "0.###", CultureInfo.InvariantCulture);
    }

    /// <summary>The same with what it is counted in: 2.5 s, 12000 kg, 150 kJ, 3 MPa.</summary>
    /// <param name="v">The number.</param>
    /// <param name="unit">What it is counted in; empty for nothing.</param>
    internal static string Read(double v, string unit)
    {
        if (unit.Length == 0) return Read(v);
        double size = Math.Abs(v);
        if (size < 1e4) return $"{Read(v)} {unit}";
        if (unit[0] is not ('J' or 'P')) return $"{v.ToString("0", CultureInfo.InvariantCulture)} {unit}";
        var (by, much) = size >= 1e9 ? (1e9, "G") : size >= 1e6 ? (1e6, "M") : (1e3, "k");
        return $"{(v / by).ToString("0.##", CultureInfo.InvariantCulture)} {much}{unit}";
    }

    /// <summary>What was typed: "2.5", "2,5", "6M", "10 s".</summary>
    /// <param name="text">It.</param>
    /// <param name="v">The number.</param>
    /// <returns>Whether there is a number in it.</returns>
    internal static bool Hear(string text, out double v)
    {
        string said = text.Trim().Replace(',', '.');
        int end = 0;
        while (end < said.Length && (char.IsAsciiDigit(said[end]) || said[end] is '.' or '-' or '+')) end++;
        if (!double.TryParse(said[..end], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return false;
        string after = said[end..].Trim();
        if (after.StartsWith('G')) v *= 1e9;
        if (after.StartsWith('M')) v *= 1e6;
        if (after == "k" || (after.StartsWith('k') && !after.StartsWith("kg", StringComparison.Ordinal))) v *= 1e3;
        return true;
    }

    /// <summary>The numbers in a point, a box or a part of a picture.</summary>
    internal static double[] Of(Variant v)
    {
        switch (v.VariantType)
        {
            case Variant.Type.Vector2: { var p = v.AsVector2(); return [p.X, p.Y]; }
            case Variant.Type.Rect2: { var r = v.AsRect2(); return [r.Position.X, r.Position.Y, r.Size.X, r.Size.Y]; }
            case Variant.Type.Aabb: { var b = v.AsAabb(); return [b.Position.X, b.Position.Y, b.Position.Z, b.Size.X, b.Size.Y, b.Size.Z]; }
            default: { var p = v.AsVector3(); return [p.X, p.Y, p.Z]; }
        }
    }

    /// <summary>The other way round.</summary>
    /// <param name="n">The numbers.</param>
    /// <param name="like">A value of the kind they are to make.</param>
    internal static Variant Join(double[] n, Variant like) => like.VariantType switch
    {
        Variant.Type.Vector2 => new Vector2((float)n[0], (float)n[1]),
        Variant.Type.Rect2 => new Rect2((float)n[0], (float)n[1], (float)n[2], (float)n[3]),
        Variant.Type.Aabb => new Aabb((float)n[0], (float)n[1], (float)n[2], (float)n[3], (float)n[4], (float)n[5]),
        _ => new Vector3((float)n[0], (float)n[1], (float)n[2]),
    };
}
