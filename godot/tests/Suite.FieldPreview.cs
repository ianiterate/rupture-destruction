using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Editor;
using Rupture.EditorSide;

namespace Rupture.Tests;

/// <content>What the editor shows of a zone before the game plays.</content>
public partial class Suite
{
    /// <summary>The slider runs a wave through a row of panels: what is red then is what breaks in play.</summary>
    [Test]
    public async Task PreviewShowsWhatAFieldWillBreak()
    {
        Ground();
        var row = new RuptureBuilding { Name = "Row", Position = new Vector3(0f, 0f, 3f) };
        string[] matters = { "glass", "brick", "concrete" };
        for (int i = 0; i < matters.Length; i++) Part(row, matters[i], new Vector3(i * 6f, 1f, 0f), new Vector3(3f, 2f, 0.2f), matters[i]);
        var far = Frame();
        far.Position = new Vector3(100f, 0f, 0f);
        row.BakeParts(); far.BakeParts();
        var zone = Zone(FieldShape.Ball, new Vector3(-4f, 1f, 3f), 40f, ("outward", 0f), ("damage", 50f), ("wave_speed", 10f), ("wave_length", 2f), ("from_start", false));
        var scene = Level(row, far, zone);
        AddChild(scene);
        using (var preview = new FieldPreview(zone, scene))
        {
            Check(preview.Trials.Count() == 1, "it reaches one building");
            Check(Mathf.IsEqualApprox(preview.Ends, 4.2f, 1e-3f), $"it is over once the wave has gone through: {preview.Ends}");
            var trial = preview.Trials.First();
            float[] Shares(float seconds) { preview.Show(seconds); return Enumerable.Range(0, 3).Select(trial.ShareOf).ToArray(); }
            var none = Shares(0f);
            Check(none.All(share => share < 0.5f), $"at first nothing: {string.Join(" ", none)}");
            var first = Shares(0.8f);
            Check(first[0] >= 1f && first[1] < 0.5f && trial.Broken == 1, $"the wave has come to the glass: {string.Join(" ", first)}");
            var all = Shares(4f);
            Check(all[0] >= 1f && all[1] >= 1f && Mathf.Abs(all[2] - 1f / 3f) < 0.01f, $"glass and brick break, concrete has a third: {string.Join(" ", all)}");
            Check(string.Join(" ", trial.BreakingLast) == "2 0 1", "what breaks is drawn over the rest");
            Check(preview.Text().Contains("2 of 3 parts break", StringComparison.Ordinal), preview.Text());
            Check(row.GetChildren(true).Any(one => one.Name == "Loads"), "it is drawn over the building");
        }

        zone.Fire();
        await Steps(260);
        bool[] stand = row.Live.structure.elements.Select((_, m) => row.Live.structure.PiecesOf(m)).Select(p => Enumerable.Range(p.first, p.end - p.first).Any(row.Live.pieces.StandsYet)).ToArray();
        Check(!stand[0] && !stand[1] && stand[2], "and that is what goes");
        await Steps(2);
        Check(!row.GetChildren(true).Any(one => one.Name == "Loads"), "nothing of the preview is left");
    }

    /// <summary>The loads in an earthquake, seen before play, are those of play. Weak, loaded and hot parts show as well.</summary>
    [Test]
    public async Task PreviewShowsLoadsInAnEarthquake()
    {
        Ground();
        var frame = StandStrained(3, new Vector3(40f, 0f, 0f));      // (not at the origin: where it stands counts)
        var quake = Quake(0.12f, 3f, ("from_start", false));
        var scene = Level(quake);
        AddChild(scene);
        await Steps(20);
        float Seen(RuptureZone zone, float seconds)
        {
            using var preview = new FieldPreview(zone, this);
            preview.Show(seconds);
            return preview.Trials.First().Worst;
        }

        float before = Seen(quake, 0f), foreseen = Seen(quake, 8f), most = 0f;
        quake.Fire();
        for (int i = 0; i < 450; i++) { await Steps(1); most = Mathf.Max(most, frame.Live.Stress); }
        Check(foreseen > before * 1.3f && Mathf.Abs(foreseen - most) < most * 0.06f, $"at rest {before}, foreseen {foreseen}, in play {most}");
        float loaded = Seen(Within(scene, ("load", 0.5f)), 1f), weak = Seen(Within(scene, ("weaken", 0.5f)), 1f), hot = Seen(Within(scene, ("temperature", 700f)), 20f);
        Check(Mathf.Abs(loaded - before * 1.5f) < 0.02f && Mathf.Abs(weak - before * 2f) < 0.02f && hot > before * 1.1f, $"loaded {loaded}, weak {weak}, hot {hot}");
        Check(frame.StandingShare > 0.9999f, "and the building itself has none of it");
    }

    static RuptureZone Within(Node scene, (string name, Variant value) effect)
    {
        var zone = Zone(FieldShape.Ball, new Vector3(40f, 4f, 0f), 12f, ("outward", 0f), ("from_start", false), effect);
        scene.AddChild(zone);
        return zone;
    }

    /// <summary>The inspector shows the settings that do something as the others are.</summary>
    [Test]
    public static void OnlySettingsOfAZoneThatMatterAreShown()
    {
        var zone = new RuptureZone();
        Check(IsShown(zone, "radius") && !IsShown(zone, "size") && !IsShown(zone, "height") && !IsShown(zone, "wave_length") && !IsShown(zone, "noise_size") && !IsShown(zone, "shake_rate"), "a ball without a wave");
        foreach (var (name, value) in new (string, Variant)[] { ("shape", (int)FieldShape.Box), ("wave_speed", 20f), ("noise", 0.5f), ("shake", 0.2f) }) zone.Set(name, value);
        Check(!IsShown(zone, "radius") && IsShown(zone, "size") && IsShown(zone, "wave_length") && IsShown(zone, "noise_size") && IsShown(zone, "shake_rate"), "a box with one");
        zone.Free();
    }

    /// <summary>On top of the inspector it stands in words what the zone does, and follows its settings. A building that is not baked yet is named, with a button that bakes it.</summary>
    [Test]
    public async Task InspectorSaysWhatAZoneDoes()
    {
        var building = Frame();
        var zone = Zone(FieldShape.Ball, Vector3.Zero, 40f, ("outward", 0f), ("from_start", false));
        var scene = Level(building, zone);
        AddChild(scene);
        var panel = new FieldPanel { Zone = zone };
        AddChild(panel);
        Check(panel.Does.StartsWith("It does nothing yet", StringComparison.Ordinal), panel.Does);
        zone.Set("damage", 50f);
        zone.Set("wave_speed", 60f);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(panel.Does.StartsWith("Once fired, a wave goes out from its middle, 40 m far at 60 m/s. Its damage breaks glass and brick.", StringComparison.Ordinal), panel.Does);
        building.Structure = null;      // (as in the editor: a game that starts bakes it by itself)
        using (var preview = new FieldPreview(zone, scene))
        {
            Check(preview.Unbaked.Count == 1 && !preview.Trials.Any() && preview.Text().Length == 0, "the building is not baked yet");
        }

        building.BakeParts();
        using (var preview = new FieldPreview(zone, scene)) Check(preview.Unbaked.Count == 0 && preview.Trials.Count() == 1, "now it is");
        panel.QueueFree();
    }

    /// <summary>The ready-made ones do something, wait for Fire, and say so when a building does not follow its loads.</summary>
    [Test]
    public static void CheckFindsWhatAZoneLacks()
    {
        static RuptureZone Made(Action<RuptureField> kind)
        {
            var zone = new RuptureZone { Name = "Zone" };
            kind(zone.Asks<RuptureField>());
            return zone;
        }

        foreach (var kind in new Action<RuptureField>[] { FieldKinds.Shockwave, FieldKinds.Earthquake, FieldKinds.Gust, FieldKinds.WeakZone, FieldKinds.Hold })
        {
            var one = Made(kind);
            Check(!one.Get("from_start").AsBool() && RuptureChecker.Check(one).Count == 0, $"{string.Join(" | ", RuptureChecker.Check(one).Select(f => f.Message))}");
            one.Free();
        }

        var idle = Made(_ => { });
        idle.Set("outward", 0f);
        idle.Set("shape", (int)FieldShape.Path);
        var building = Frame();
        building.BakeParts();
        var brief = Made(FieldKinds.Earthquake);
        brief.Set("wave_speed", 60f);
        var root = Level(idle, building, brief);
        Finds(root, idle, false, "every effect of this zone is at 0");
        Finds(root, idle, true, "it has no points");
        Finds(root, brief, false, "before the ground has gone to and fro once", fixes: true);
        Check(Mathf.IsZeroApprox(brief.Get("wave_length").AsSingle()) && Mathf.IsEqualApprox(brief.Get("lasts").AsSingle(), 12f), "it goes on as long as before");
        Finds(root, building, false, "its Strain is off", fixes: true);
        building.Set("strain", false);
        building.Position = new Vector3(500f, 0f, 0f);
        Check(!RuptureChecker.Check(root).Any(f => f.About == building), "one that the earthquake does not reach is left alone, also in a scene that is only looked through");
        root.Free();
    }
}
