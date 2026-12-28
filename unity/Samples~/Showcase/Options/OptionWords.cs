using System;
using System.Text.RegularExpressions;

namespace Rupture.Showcase
{
    /// <summary>What a number is counted in, read from what Rupture's own Inspector says of it.</summary>
    static class OptionWords
    {
        static readonly Regex share = Says(@"\b[Ss]hare\b|[Hh]ow many times");
        static readonly Regex volume = Says(@"\b(?:kg|J|kJ)/m3");

        static readonly (Regex words, string unit, string each)[] units =
        {
            (Says(@"\bm/s2\b"), "m/s²", "m/s²"), (Says(@"\bm/s\b"), "m/s", "m/s"), (Says(@"\bdegrees\b(?! C)"), "°", "°"), (Says(@"°C|\bdegrees C|Celsius"), "°C", "°C"),
            (Says(@"(?:, |\()kg\b"), "kg", "kg/m³"), (Says(@"(?:, |\()kJ\b"), "kJ", "kJ/m³"), (Says(@"(?:, |\()J\b"), "J", "J/m³"), (Says(@", Pa\b"), "Pa", "Pa"),
            (Says(@"\bseconds\b|(?:, |\()s\b"), "s", "s"), (Says(@"(?:, |\()m\b(?!/)"), "m", "m"),
        };

        // (None of them takes long; the limit is there for good measure.)
        static Regex Says(string pattern) => new(pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        /// <summary>What a number is counted in; empty for nothing.</summary>
        /// <param name="says">What is said of it.</param>
        internal static string UnitIn(string says)
        {
            int end = says.IndexOf(". ", StringComparison.Ordinal);
            string first = end < 0 ? says : says.Substring(0, end);
            if (share.IsMatch(first)) return "";
            foreach (var (words, unit, each) in units) if (words.IsMatch(first)) return volume.IsMatch(first) ? each : unit;
            return "";
        }
    }
}
