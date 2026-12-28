// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Says what a building would cost the game before it is put in: how much a frame grows while so many come
    /// down at once, the worst stutter, memory, file size and bake time. It works from whole collapses measured in a
    /// release build and changes nothing in the scene. <c>Window > Rupture > Impact</c> shows the same.
    /// </summary>
    public static partial class RuptureImpact
    {
        const int MostTried = 64;

        /// <summary>What a plan would cost. Nothing in the scene is changed; a building that is not baked as planned has a sample of its parts cut, which takes a second or two.</summary>
        /// <param name="plan">The building, how many, how many at once, and what to try.</param>
        /// <returns>The forecast, or null if there is no building or it has no parts.</returns>
        public static ImpactReport Forecast(ImpactPlan plan)
        {
            var size = ImpactSize.Of(plan);
            return size == null ? null : Of(size, plan);
        }

        /// <summary>Two forecasts side by side, as text: what a change does to each number.</summary>
        /// <param name="before">As it is.</param>
        /// <param name="after">As it would be.</param>
        /// <returns>A line for each number, with the verdicts under them.</returns>
        public static string Compare(ImpactReport before, ImpactReport after)
        {
            var text = new System.Text.StringBuilder();
            text.Append("Before: ").Append(ImpactText.Plan(before)).Append(".\nAfter: ").Append(ImpactText.Plan(after)).Append(".\n");
            using (var old = ImpactText.Rows(before).GetEnumerator())
                foreach (var (name, value, _) in ImpactText.Rows(after))
                {
                    old.MoveNext();
                    text.Append("  ").Append(name).Append(": ").Append(old.Current.value).Append(" to ").Append(value).Append('\n');
                }
            text.Append("Before: ").Append(ImpactText.Verdict(before.Verdict)).Append("\nAfter: ").Append(ImpactText.Verdict(after.Verdict));
            return text.ToString();
        }

        /// <summary>
        /// How many times slower a machine is than the one the forecast was measured on, from a benchmark of this building
        /// made there (its .csv; see <see cref="RuptureBenchmark"/>). Put it in <see cref="MachineFactor"/> and every
        /// later forecast is for that machine.
        /// </summary>
        /// <param name="reportCsv">The benchmark's .csv file.</param>
        /// <param name="baked">The building it brought down.</param>
        /// <returns>The factor, or 0 if the file holds no run to read.</returns>
        public static float MachineFrom(string reportCsv, BakedStructure baked)
        {
            if (!baked || !File.Exists(reportCsv)) return 0f;
            var lines = File.ReadAllLines(reportCsv);
            if (lines.Length < 2) return 0f;
            var heads = new List<string>(lines[0].Split(','));
            int objects = heads.IndexOf("objects"), mean = heads.IndexOf("mean_ms"), standing = heads.IndexOf("standing_ms");
            if (objects < 0 || mean < 0 || standing < 0) return 0f;
            float measured = 0f, forecast = 0f;
            for (int i = 1; i < lines.Length; i++)
            {
                var cells = lines[i].Split(',');
                if (cells.Length < heads.Count) continue;
                int n = (int)Number(cells[objects]);
                if (n <= 0) continue;
                // What the collapse added, the same way the forecast counts it.
                measured += Mathf.Max(0f, Number(cells[mean]) - Number(cells[standing]));
                forecast += Of(ImpactSize.OfBake(baked), new ImpactPlan { copies = n, falling = n, machine = 1f }).FrameMs;
            }
            return forecast > 0f ? measured / forecast : 0f;
        }

        static float Number(string cell) => float.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out float n) ? n : 0f;

        // ---- From size to cost ----

        static ImpactReport Of(ImpactSize size, ImpactPlan plan)
        {
            int copies = Mathf.Max(1, plan.copies), falling = Mathf.Clamp(plan.falling, 0, copies), designs = Mathf.Clamp(plan.designs, 1, copies);
            float machine = plan.machine > 0f ? plan.machine : MachineFactor;
            float frame = 1000f / Mathf.Max(1f, plan.targetFps);
            int most = plan.maxBodies > 0 ? plan.maxBodies : BodiesInScene;
            int moving = Mathf.Min(most, Mathf.RoundToInt(size.pieces * falling));
            var report = new ImpactReport
            {
                copies = copies,
                falling = falling,
                designs = designs,
                Machine = machine,
                Pieces = Mathf.RoundToInt(size.pieces),
                Mass = size.mass,
                SizeEstimated = size.estimated,
                Beyond = size.corners > MostMeasuredCorners || falling > MostMeasuredFalling,
                RoomMs = plan.gameMs >= 0f ? Mathf.Max(0f, frame - plan.gameMs) : frame * 0.5f,
                StandingMs = Standing(copies) * machine,
                FrameMs = Average(size, falling) * machine,
                SlowFrameMs = Slow(size, falling) * machine,
                WorstFrameMs = Worst(size, falling) * machine,
                MostMoving = moving,
                OneThreadStepMs = OneThreadStep(moving) * machine,
                MemoryMb = Memory(size, copies, falling, designs),
                DiskMb = size.storedCorners * DiskPerCorner * designs / Mega,
                BakeSeconds = size.bakeSeconds * designs,
            };
            report.Verdict = Judge(report);
            report.MostAtOnce = MostAtOnce(size, report.RoomMs / machine);
            Advise(report, size);
            return report;
        }

        static ImpactVerdict Judge(ImpactReport r)
        {
            if (r.FrameMs > r.RoomMs) return ImpactVerdict.TooHeavy;
            if (r.SlowFrameMs > r.RoomMs) return ImpactVerdict.Stutters;
            return r.WorstFrameMs > r.RoomMs ? ImpactVerdict.Fits : ImpactVerdict.Smooth;
        }

        // The most that keep ninety-nine frames in a hundred inside the room.
        static int MostAtOnce(ImpactSize size, float room)
        {
            int most = 0;
            while (most < MostTried && Slow(size, most + 1) <= room) most++;
            return most;
        }

        // ---- What to do about it ----

        static void Advise(ImpactReport r, ImpactSize size)
        {
            if (r.Verdict >= ImpactVerdict.Stutters) AdviseOnFalling(r);
            if (r.OneThreadStepMs > r.RoomMs)
                r.advice.Add($"If the game runs on one thread ({ImpactWords.OneThread}), {r.MostMoving} moving parts alone take more than the room there is. A Max Bodies of {BodiesIn(r.RoomMs / r.Machine)} on the {ImpactWords.Limits} fits; collapses look nearly the same, with more of the rubble as visual debris.");
            AdviseOnMemory(r, size);
            if (r.copies > r.falling && r.StandingMs < 1f && r.Verdict >= ImpactVerdict.Stutters)
                r.advice.Add("Fewer buildings in the level would not help: those that only stand cost almost nothing.");
        }

        static void AdviseOnFalling(ImpactReport r)
        {
            if (r.MostAtOnce > 0 && r.MostAtOnce < r.falling)
                r.advice.Add((r.MostAtOnce == 1 ? "Let them come down one at a time" : $"Let at most {r.MostAtOnce} come down at once") + ": start the next when the last has mostly fallen (about five seconds). That keeps 99 frames in 100 inside the target.");
            else if (r.MostAtOnce == 0)
                r.advice.Add("One of these is already too much for the room there is. A lower building, or one split in two that fall one after the other, helps most: what a collapse costs follows how much comes down.");
        }

        static void AdviseOnMemory(ImpactReport r, ImpactSize size)
        {
            const float Much = 500f;        // MB
            if (size.shapes > 100 && size.shapes > size.elements * 0.8f)
                r.advice.Add($"Almost every part has a mesh of its own ({size.shapes} for {size.elements} parts), and each is cut and stored. Build it from copies of the same few meshes at the same size: they are cut once and share the result, so memory, file and bake time shrink with the number of different ones.");
            float perPiece = size.mass / Mathf.Max(1f, size.pieces);
            if (r.MemoryMb > Much && perPiece < 200f)
                r.advice.Add($"Pieces are small (about {perPiece:0} kg). Twice the Piece Mass saves about a third of the memory and of the file. For a finer look without that, lower Chunk Size on the {ImpactWords.Building}: chunks cost next to nothing.");
            if (r.designs > 1 && r.MemoryMb > Much)
                r.advice.Add($"{r.designs} different designs each take their own memory. Copies of one, turned or with other materials, take almost none.");
        }
    }
}
