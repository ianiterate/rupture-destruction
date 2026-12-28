using System;

namespace Rupture.Showcase;

/// <summary>From where to where a slider goes.</summary>
/// <param name="Least">The least it may be.</param>
/// <param name="Most">The end of the slider.</param>
/// <param name="Step">The smallest step.</param>
/// <param name="Closed">Whether more than the end makes no sense; else a larger number can be typed.</param>
readonly record struct Span(double Least, double Most, double Step, bool Closed)
{
    /// <summary>A slider for a number that has no end of its own: about four times what it usually is.</summary>
    /// <param name="least">The least it may be.</param>
    /// <param name="usual">What it is by default, or in the chapter if that is more.</param>
    /// <param name="unit">What it is counted in: that says what is much when it is usually nothing.</param>
    /// <param name="whole">Whether it goes in whole numbers.</param>
    internal static Span Open(double least, double usual, string unit, bool whole)
    {
        double most = Round(usual > 0.0 ? usual * 4.0 : unit switch { "s" => 20.0, "kg" => 100.0, "m" => 5.0, "m/s" => 20.0, "°" => 45.0, "°C" => 1500.0, _ => whole ? 10.0 : 2.0 });
        return new Span(least, whole ? Math.Max(most, least + 4.0) : most, whole ? 1.0 : Round(most / 400.0), false);
    }

    /// <summary>The next of 1, 2, 5, 10, 20, 50 and so on.</summary>
    static double Round(double v)
    {
        double ten = Math.Pow(10.0, Math.Floor(Math.Log10(v)));
        foreach (double step in new[] { 1.0, 2.0, 5.0 }) if (v <= step * ten * 1.0001) return step * ten;
        return 10.0 * ten;
    }
}
