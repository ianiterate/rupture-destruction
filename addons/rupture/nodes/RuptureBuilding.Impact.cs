using System;
using Godot;
using Rupture.Editor;

namespace Rupture;

/// <content>What it would cost, asked from GDScript. (In C# see <see cref="RuptureImpact"/>, which says the same.)</content>
public partial class RuptureBuilding
{
    /// <summary>
    /// Says what this building would cost the game: how much a frame grows while so many come down, the worst stutter, memory and file. It
    /// need not be baked, and nothing is changed; one that is not baked as planned has a sample of its parts cut, which takes a second or two.
    /// </summary>
    /// <param name="plan">What is planned. All are optional: copies, falling (at once), designs; piece_mass, max_pieces, pattern (what if it were cut like that); max_bodies, target_fps, game_ms (a frame without any breaking), machine (how many times slower than an Apple M5 Pro).</param>
    /// <returns>summary (all of it in words), verdict (Smooth, Fits, Stutters or TooHeavy), advice, most_at_once, frame_ms, slow_frame_ms, worst_frame_ms, standing_ms, room_ms, memory_mb, disk_mb, bake_seconds, pieces, mass and beyond. Empty if the building has no parts.</returns>
    public Godot.Collections.Dictionary ForecastImpact(Godot.Collections.Dictionary plan)
    {
        var asked = new ImpactPlan { building = this };
        foreach (var (what, value) in plan) Ask(asked, what.AsString(), value);
        if (RuptureImpact.Forecast(asked) is not { } report) return new Godot.Collections.Dictionary();
        return new Godot.Collections.Dictionary
        {
            ["summary"] = report.Summary, ["verdict"] = $"{report.Verdict}", ["advice"] = string.Join('\n', report.Advice), ["most_at_once"] = report.MostAtOnce,
            ["frame_ms"] = report.FrameMs, ["slow_frame_ms"] = report.SlowFrameMs, ["worst_frame_ms"] = report.WorstFrameMs, ["standing_ms"] = report.StandingMs, ["room_ms"] = report.RoomMs,
            ["memory_mb"] = report.MemoryMb, ["disk_mb"] = report.DiskMb, ["bake_seconds"] = report.BakeSeconds, ["pieces"] = report.Pieces, ["mass"] = report.Mass, ["beyond"] = report.Beyond,
        };
    }

    static void Ask(ImpactPlan plan, string what, Variant value)
    {
        switch (what)
        {
            case "copies": plan.copies = value.AsInt32(); break;
            case "falling": plan.falling = value.AsInt32(); break;
            case "designs": plan.designs = value.AsInt32(); break;
            case "piece_mass": plan.pieceMass = value.AsSingle(); break;
            case "max_pieces": plan.maxPieces = value.AsInt32(); break;
            case "pattern": plan.pattern = value.VariantType == Variant.Type.Int ? (FracturePattern)value.AsInt32() : Enum.Parse<FracturePattern>(value.AsString(), ignoreCase: true); break;
            case "max_bodies": plan.maxBodies = value.AsInt32(); break;
            case "target_fps": plan.targetFps = value.AsSingle(); break;
            case "game_ms": plan.gameMs = value.AsSingle(); break;
            case "machine": plan.machine = value.AsSingle(); break;
            default: GD.PushWarning($"A forecast knows nothing of {what}. It knows: copies, falling, designs, piece_mass, max_pieces, pattern, max_bodies, target_fps, game_ms, machine."); break;
        }
    }
}
