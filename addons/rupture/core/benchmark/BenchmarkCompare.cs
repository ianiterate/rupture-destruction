// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Rupture
{
    // A run of the benchmark against an earlier one, read from that run's .csv: each time now and then, and
    // whether it is slower or faster by more than the tolerance.
    static class BenchmarkCompare
    {
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        // The times that are compared: the .csv's column, the name in the report, and what to read of a result.
        static readonly (string column, string name, System.Func<RuptureBenchmarkResult, float> now)[] Times =
        {
            // (Not the worst frames: one stray frame moves them, so they say little about two runs.)
            ("break_ms", "break", r => r.breakMs), ("mean_ms", "mean", r => r.meanMs), ("median_ms", "median", r => r.medianMs), ("gpu_ms", "GPU", r => r.gpuMs),
        };

        // The comparison as text, empty when there is no earlier run to read. The earlier run is read before
        // this one's report replaces it.
        public static string With(IBenchmarkRun benchmark, out bool slower)
        {
            slower = false;
            string path = string.IsNullOrEmpty(benchmark.Earlier) ? Path.ChangeExtension(benchmark.ReportPath, ".csv") : benchmark.Earlier;
            var earlier = Read(path);
            if (earlier.Count == 0) return string.Empty;
            var sb = new StringBuilder();
            sb.AppendLine();
            sb.Append("Compared with ").Append(path).Append(", written ").AppendLine(File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm", Plain));
            AppendHead(sb, benchmark);
            int compared = 0;
            foreach (var r in benchmark.Results)
            {
                if (!earlier.TryGetValue(Key(r.objects, r.chunkSize, r.chunkAmount), out var then)) continue;
                compared++;
                slower |= AppendRun(sb, benchmark, r, then);
            }

            if (compared == 0) return string.Empty;
            sb.Append("!: slower by more than ").Append((benchmark.Tolerance * 100f).ToString("F0", Plain)).AppendLine("% and half a millisecond (twice that share for the GPU). *: faster by as much.");
            sb.AppendLine("same work NO: the pieces ended elsewhere, so the");
            sb.AppendLine("two runs did not do the same work (another version, other settings, another machine or engine) and their times do not compare.");
            sb.AppendLine(slower ? "Result: SLOWER than the earlier run." : "Result: no slower than the earlier run.");
            return sb.ToString();
        }

        static void AppendHead(StringBuilder sb, IBenchmarkRun benchmark)
        {
            sb.Append("objects".PadLeft(8));
            if (benchmark.OfBuildings) sb.Append("size".PadLeft(6)).Append("amount".PadLeft(8));
            foreach (var (_, name, _) in Times) sb.Append(name.PadLeft(12)).Append("was".PadLeft(9)).Append("change".PadLeft(9));
            sb.AppendLine("  same work");
        }

        // One run, now and then. Returns whether it is slower now.
        static bool AppendRun(StringBuilder sb, IBenchmarkRun benchmark, RuptureBenchmarkResult r, Dictionary<string, string> then)
        {
            sb.Append(r.objects.ToString(Plain).PadLeft(8));
            if (benchmark.OfBuildings) sb.Append(BenchmarkReport.F(r.chunkSize).PadLeft(6)).Append(BenchmarkReport.F(r.chunkAmount).PadLeft(8));
            bool slower = false;
            foreach (var (column, _, now) in Times)
            {
                float value = now(r), was = Number(then, column, 0f);
                // (The graphics card's time wanders twice as far as the rest between two runs of the same build.)
                float allowed = column == "gpu_ms" ? 2f * benchmark.Tolerance : benchmark.Tolerance;
                sb.Append(value.ToString("F2", Plain).PadLeft(12)).Append(was.ToString("F2", Plain).PadLeft(9)).Append(Change(value, was, allowed, ref slower).PadLeft(9));
            }

            bool same = then.TryGetValue("checksum", out string sum) && sum == r.checksum.ToString("x8", Plain);
            sb.AppendLine(same ? "  yes" : "  NO");
            return slower;
        }

        // How much a time has changed, marked where that is more than the tolerance.
        static string Change(float value, float was, float allowed, ref bool slower)
        {
            if (value <= 0f || was <= 0f) return "-";
            float change = value / was - 1f;
            // (Half a millisecond either way is the machine, not the code.)
            bool counts = Mathf.Abs(change) > allowed && Mathf.Abs(value - was) > 0.5f, worse = change > 0f;
            slower |= counts && worse;
            string mark = !counts ? string.Empty : worse ? " !" : " *";
            return $"{(change >= 0f ? "+" : string.Empty)}{(change * 100f).ToString("F0", Plain)}%{mark}";
        }

        // What tells one run of a report from another.
        static string Key(int objects, float size, float amount) => $"{objects.ToString(Plain)}/{BenchmarkReport.F(size)}/{BenchmarkReport.F(amount)}";

        static float Number(Dictionary<string, string> row, string column, float otherwise) =>
            row.TryGetValue(column, out string text) && float.TryParse(text, NumberStyles.Float, Plain, out float f) ? f : otherwise;

        // An earlier run's .csv as its values by column name, for each of its runs. Empty if it cannot be read.
        static Dictionary<string, Dictionary<string, string>> Read(string path)
        {
            var runs = new Dictionary<string, Dictionary<string, string>>();
            if (!File.Exists(path)) return runs;
            try
            {
                var lines = File.ReadAllLines(path);
                if (lines.Length < 2) return runs;
                var heads = lines[0].Split(',');
                for (int i = 1; i < lines.Length; i++)
                {
                    var cells = lines[i].Split(',');
                    var row = new Dictionary<string, string>();
                    for (int c = 0; c < heads.Length && c < cells.Length; c++) row[heads[c]] = cells[c];
                    // (A file from before chunks were measured has the usual ones.)
                    if (row.TryGetValue("objects", out string objects) && int.TryParse(objects, NumberStyles.Integer, Plain, out int n))
                        runs[Key(n, Number(row, "chunk_size", 1f), Number(row, "chunk_amount", 1f))] = row;
                }
            }
            catch (IOException e) { Debug.LogWarning($"Rupture benchmark: the earlier run at {path} could not be read ({e.Message})."); }
            catch (System.UnauthorizedAccessException e) { Debug.LogWarning($"Rupture benchmark: the earlier run at {path} could not be read ({e.Message})."); }
            return runs;
        }
    }
}
