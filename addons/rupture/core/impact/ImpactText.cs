// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rupture.Editor
{
    /// <summary>The words of an impact report.</summary>
    static class ImpactText
    {
        public static string Verdict(ImpactVerdict verdict) => verdict switch
        {
            ImpactVerdict.Smooth => "Smooth: no frame goes over the target.",
            ImpactVerdict.Fits => "Fits: it keeps the target, with a frame or two over it when the most breaks at once.",
            ImpactVerdict.Stutters => "Stutters: the average frame keeps the target, one in a hundred does not.",
            _ => "Too heavy: the average frame misses the target while they fall.",
        };

        /// <summary>What is planned, in a line.</summary>
        public static string Plan(ImpactReport r)
        {
            string buildings = Count(r.copies, "building", "buildings");
            string designs = r.designs > 1 ? $" of {r.designs} designs" : string.Empty;
            return $"{buildings}{designs}, {Number(r.Pieces)} pieces and {Number(r.Mass / 1000f)} t each, {r.falling} coming down at once";
        }

        /// <summary>The numbers, as a name and a value each.</summary>
        public static IEnumerable<(string name, string value, string hint)> Rows(ImpactReport r)
        {
            yield return ("Average frame", $"+{Ms(r.FrameMs)}", "Added to an average frame while they come down.");
            yield return ("Slowest 1 in 100", $"+{Ms(r.SlowFrameMs)}", "Added to the slowest one in a hundred frames while they come down.");
            yield return ("Slowest frame", $"+{Ms(r.WorstFrameMs)}", "Added to the slowest frame of all: the stutter a player may see once.");
            yield return ("Room in a frame", Ms(r.RoomMs), "What the target frame rate leaves for breaking.");
            yield return ("Just standing", $"+{Ms(r.StandingMs)}", "Added to every frame while none of them is broken.");
            yield return ("On one thread", $"{Ms(r.OneThreadStepMs)} a step", $"What {r.MostMoving} moving parts, the most there can be, cost in one physics step when the physics has one thread, {ImpactWords.OneThread}. The limit is Max Bodies on the {ImpactWords.Limits}.");
            yield return ("Memory", Mb(r.MemoryMb), "Meshes and collision of all of them. Copies of one bake share theirs.");
            yield return ("Baked files", Mb(r.DiskMb), "In the project, and in the build before it is compressed.");
            yield return ("Baking", $"{Number(r.BakeSeconds)} s", "How long pressing Bake takes, for all the designs.");
        }

        public static string Of(ImpactReport r)
        {
            var text = new StringBuilder();
            text.Append(Plan(r)).Append(".\n").Append(Verdict(r.Verdict)).Append('\n');
            foreach (var (name, value, _) in Rows(r)) text.Append("  ").Append(name).Append(": ").Append(value).Append('\n');
            text.Append(Most(r)).Append('\n');
            foreach (string line in r.Advice) text.Append("- ").Append(line).Append('\n');
            text.Append(Basis(r));
            return text.ToString();
        }

        /// <summary>How many can fall at once.</summary>
        public static string Most(ImpactReport r) => r.MostAtOnce switch
        {
            0 => "Not even one can come down inside that room.",
            1 => "Only one can come down at a time inside that room.",
            _ => $"Up to {r.MostAtOnce} can come down at once inside that room.",
        };

        /// <summary>What the numbers rest on.</summary>
        public static string Basis(ImpactReport r)
        {
            string machine = r.Machine > 1.01f || r.Machine < 0.99f ? $"a machine {r.Machine.ToString("0.#", CultureInfo.InvariantCulture)} times as slow as {ImpactWords.Machine}" : ImpactWords.Machine;
            string size = r.SizeEstimated ? " The size was found by cutting a sample of its parts." : string.Empty;
            string trust = r.Beyond ? "but this is bigger than anything that was measured, so read it as a direction and not as a number." : ImpactWords.Trust;
            return $"A forecast for {ImpactWords.Measured} on {machine}, from measured collapses: {trust}{size} Measure before you rely on it.";
        }

        public static string Ms(float ms) => ms.ToString(ms < 10f ? "0.0" : "0", CultureInfo.InvariantCulture) + " ms";

        public static string Mb(float mb) => mb >= 1000f ? (mb / 1024f).ToString("0.0", CultureInfo.InvariantCulture) + " GB" : Number(mb) + " MB";

        static string Number(float n) => n.ToString(n < 10f ? "0.#" : "#,0", CultureInfo.InvariantCulture);

        static string Count(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";
    }
}
