// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Rupture
{
    // The benchmark's results as a report to read, a table to chart, and a few lines for the screen.
    static class BenchmarkReport
    {
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        static readonly (string head, int width)[] Columns =
        {
            ("objects", 8), ("pieces", 8), ("ready s", 9), ("standing", 10), ("break", 9), ("mean", 9), ("fps", 8), ("median", 9),
            ("1% worst", 10), ("worst", 9), ("GPU", 8), ("GPU worst", 11), ("physics", 9), ("draws", 8), ("triangles", 11),
            ("moving", 8), ("size", 6), ("amount", 8), ("debris", 8), ("MB whole", 10), ("MB broken", 11), ("per 1000", 10), ("checksum", 10),
        };

        static string N(float value, string format = "F1") => value > 0f ? value.ToString(format, Plain) : "-";

        // The frame time each thousand loose pieces added, over the empty stage, ms.
        static float PerThousand(RuptureBenchmarkResult r, float emptyMs) => r.pieces > 0 ? Mathf.Max(0f, r.meanMs - emptyMs) * 1000f / r.pieces : 0f;

        static string[] Cells(RuptureBenchmarkResult r, float emptyMs) => new[]
        {
            r.objects.ToString(Plain), r.pieces.ToString(Plain), N(r.readySeconds, "F2"), N(r.standingMs, "F2"), N(r.breakMs), N(r.meanMs, "F2"),
            N(r.Fps, "F0"), N(r.medianMs, "F2"), N(r.onePercentMs), N(r.worstMs), N(r.gpuMs, "F2"), N(r.gpuWorstMs), N(r.physicsMs, "F2"),
            N(r.drawCalls, "F0"), N(r.triangles, "F0"), r.movingAtEnd.ToString(Plain), F(r.chunkSize), F(r.chunkAmount), r.debris.ToString(Plain),
            N(r.standingMb), N(r.memoryMb), N(PerThousand(r, emptyMs), "F2"), r.checksum.ToString("x8", Plain),
        };

        public static string Text(IBenchmarkRun benchmark, float emptyMs, float emptyGpuMs)
        {
            var sb = new StringBuilder();
            sb.Append("Rupture benchmark, ").AppendLine(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm", Plain));
            sb.AppendLine(benchmark.Where);
            sb.Append("Broken: ").AppendLine(benchmark.Broken);
            sb.Append("Empty stage: ").Append(N(emptyMs, "F2")).Append(" ms a frame, graphics card ").Append(N(emptyGpuMs, "F2")).AppendLine(" ms");
            sb.AppendLine();
            foreach (var (head, width) in Columns) sb.Append(head.PadLeft(width));
            sb.AppendLine();
            foreach (var r in benchmark.Results)
            {
                var cells = Cells(r, emptyMs);
                for (int i = 0; i < cells.Length; i++) sb.Append(cells[i].PadLeft(Columns[i].width));
                sb.AppendLine();
            }
            sb.AppendLine();
            sb.AppendLine("Times in ms. ready s: cutting the objects after they were made. standing: a frame with all of them whole. break: the calls that");
            sb.AppendLine("broke them, all in one frame. mean, median, 1% worst, worst: the frames after the break. GPU: the graphics card's time for a frame.");
            sb.AppendLine("physics, draws (draw calls) and triangles: in a frame after the break. moving: pieces not yet at rest when measuring ended.");
            sb.AppendLine("MB whole, MB broken: memory in use over the empty stage with the objects standing, and with every piece loose. per 1000:");
            sb.AppendLine("frame time each thousand loose pieces added. checksum: where the pieces ended; two runs that did the same work share it.");
            sb.AppendLine("size, amount: the chunks a building crumbles into, 1 the usual. debris: the most of them in the scene at once.");
            sb.AppendLine("A dash: not available here (physics and memory are read in development builds and the Editor only).");
            bool any = false;
            foreach (var r in benchmark.Results)
            {
                if (r.steps.Length == 0) continue;
                if (!any) { sb.AppendLine(); sb.AppendLine("Rupture's own steps after the break, ms a frame:"); any = true; }
                sb.Append(r.objects.ToString(Plain).PadLeft(8));
                if (benchmark.OfBuildings) sb.Append(" (size ").Append(F(r.chunkSize)).Append(", amount ").Append(F(r.chunkAmount)).Append(')');
                sb.Append("  ").AppendLine(r.steps);
            }
            return sb.ToString();
        }

        static string Csv(IBenchmarkRun benchmark, float emptyMs)
        {
            var sb = new StringBuilder();
            sb.AppendLine(
                "objects,pieces,ready_s,standing_ms,break_ms,mean_ms,fps,median_ms,one_percent_worst_ms,worst_ms,gpu_ms,gpu_worst_ms,"
                + "main_thread_ms,render_thread_ms,physics_ms,draw_calls,batches,set_pass_calls,triangles,shadow_casters,moving_at_end,"
                + "standing_mb,broken_mb,ms_per_1000_pieces,checksum,chunk_size,chunk_amount,debris");
            foreach (var r in benchmark.Results)
                sb.AppendLine(string.Join(
                    ",",
                    r.objects.ToString(Plain), r.pieces.ToString(Plain), F(r.readySeconds), F(r.standingMs), F(r.breakMs), F(r.meanMs), F(r.Fps), F(r.medianMs), F(r.onePercentMs),
                    F(r.worstMs), F(r.gpuMs), F(r.gpuWorstMs), F(r.mainThreadMs), F(r.renderThreadMs), F(r.physicsMs), F(r.drawCalls), F(r.batches), F(r.setPassCalls),
                    F(r.triangles), F(r.shadowCasters), r.movingAtEnd.ToString(Plain), F(r.standingMb), F(r.memoryMb), F(PerThousand(r, emptyMs)), r.checksum.ToString("x8", Plain),
                    F(r.chunkSize), F(r.chunkAmount), r.debris.ToString(Plain)));
            return sb.ToString();
        }

        internal static string F(float value) => value.ToString("0.###", Plain);

        // The report to its file, and the table beside it as .csv. A folder that cannot be written is said, not thrown.
        public static void Write(IBenchmarkRun benchmark, float emptyMs)
        {
            string path = benchmark.ReportPath;
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.WriteAllText(path, benchmark.Report);
                File.WriteAllText(Path.ChangeExtension(path, ".csv"), Csv(benchmark, emptyMs));
            }
            catch (IOException e) { Debug.LogWarning($"Rupture benchmark: the report could not be written to {path} ({e.Message})."); }
            catch (System.UnauthorizedAccessException e) { Debug.LogWarning($"Rupture benchmark: the report could not be written to {path} ({e.Message})."); }
        }

        // A few lines for the screen: one for each run.
        public static string Lines(IBenchmarkRun benchmark)
        {
            var sb = new StringBuilder("Rupture benchmark, ");
            sb.AppendLine(benchmark.WhereShort);
            foreach (var r in benchmark.Results)
            {
                sb.Append(r.objects.ToString(Plain)).Append(benchmark.OfBuildings ? $" buildings, chunk size {F(r.chunkSize)}, amount {F(r.chunkAmount)}, " : " objects, ")
                    .Append(r.pieces.ToString(Plain)).Append(" pieces: ").Append(N(r.meanMs)).Append(" ms (")
                    .Append(N(r.Fps, "F0")).Append(" fps), worst ").Append(N(r.worstMs)).Append(" ms, graphics card ").Append(N(r.gpuMs)).AppendLine(" ms");
            }
            if (benchmark.Comparison.Length > 0) sb.AppendLine(benchmark.IsSlower ? "Slower than the earlier run: see the report." : "No slower than the earlier run.");
            sb.Append("Report: ").Append(benchmark.ReportPath);
            return sb.ToString();
        }
    }
}
