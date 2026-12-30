using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace Rupture.Showcase;

/// <summary>
/// Plays the showcase by itself, for a check or a film. After "--" on the command line: --chapter 6 begins in that one, --title yes at the title, --steps n ends it,
/// --picture Medium draws it as fine as that,
/// --shots folder saves a picture every --each steps, and --do "50:tool Ball; 60:use 0,3,4; 200:key T" does things in those physics steps:
/// tool name, use x,y,z (press and let go there, in the bay), hold x,y,z, lead x,y,z, let, wheel notches, key name, down key, up key, seek s, play speed, deed n, view "yaw,pitch,distance",
/// look x,y,z, set option value, tab n, point option, search word, advanced yes or no, list, go n, speed share, say. For whoever walks: catch yes or no, aim x,y,z (to look
/// there), sights up or down, fire (until let).
/// </summary>
sealed class Take
{
    readonly Showcase of;
    readonly List<(int step, string what, string with)> script = new();
    readonly Pace pace = new();
    string folder;
    ulong drawn;
    bool over;
    int step, last, each = 1;

    Take(Showcase of) => this.of = of;

    /// <summary>The chapter it begins in, from 0.</summary>
    internal int Chapter { get; private set; }

    /// <summary>It begins at the title.</summary>
    internal bool AtTitle { get; private set; }

    /// <summary>How fine the picture is; null if it is not said.</summary>
    internal Picture? Picture { get; private set; }

    /// <summary>What the command line asks for; null if it asks for nothing.</summary>
    /// <param name="of">The showcase.</param>
    internal static Take Asked(Showcase of)
    {
        var given = OS.GetCmdlineUserArgs();
        if (!Array.Exists(given, one => one.StartsWith("--", StringComparison.Ordinal))) return null;
        var take = new Take(of);
        for (int i = 0; i + 1 < given.Length; i += 2) take.Hear(given[i], given[i + 1]);
        return take;
    }

    void Hear(string what, string value)
    {
        switch (what)
        {
            case "--chapter": Chapter = Whole(value) - 1; break;
            case "--title": AtTitle = value == "yes"; break;
            case "--picture": Picture = Enum.Parse<Picture>(value); break;
            case "--steps": last = Whole(value); break;
            case "--shots": folder = value; break;
            case "--each": each = Whole(value); break;
            case "--do": foreach (string one in value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) Add(one); break;
            default: GD.PushWarning($"{what} means nothing to the showcase"); break;
        }
    }

    void Add(string line)
    {
        var (at, rest) = (line.Split(':', 2)[0], line.Split(':', 2)[1].Trim());
        var parts = rest.Split(' ', 2);
        script.Add((Whole(at), parts[0], parts.Length > 1 ? parts[1] : ""));
    }

    static int Whole(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    static Vector3 Three(string text)
    {
        var parts = text.Split(',');
        return new Vector3(parts[0].ToFloat(), parts[1].ToFloat(), parts[2].ToFloat());
    }

    Vector3 There(string text) => of.Now.ToGlobal(Three(text));

    /// <summary>A physics step begins.</summary>
    internal void Step()
    {
        step++;
        foreach (var (at, what, with) in script) if (at == step) Do(what, with);
    }

    void Do(string what, string with)
    {
        var eye = of.Eye;
        switch (what)
        {
            case "tool": of.Tools.Take(with); break;
            case "use": of.Tools.Press(There(with)); of.Tools.Let(); break;
            case "hold": of.Tools.Press(There(with)); break;
            case "lead": of.Tools.Lead(There(with)); break;
            case "let": of.Tools.Let(); break;
            case "wheel": of.Tools.Wheel(Whole(with)); break;
            case "key": of.Press(Enum.Parse<Key>(with)); break;
            case "down" or "up": Input.ParseInputEvent(new InputEventKey { Keycode = Enum.Parse<Key>(with), PhysicalKeycode = Enum.Parse<Key>(with), Pressed = what == "down" }); break;
            case "seek": of.Times.Seek(with.ToFloat()); break;
            case "play": of.Times.Play(with.ToFloat()); break;
            case "deed": of.Now.Deeds[Whole(with)].Do(); break;
            case "aim": eye.Walker.LookTo(There(with)); break;
            case "sights": eye.Walker.Aims = with == "up"; break;
            case "catch": of.Catch(with == "yes"); break;
            case "fire": of.Tools.Press(); break;
            case "view": eye.Look(eye.Now with { Yaw = Three(with).X, Pitch = Three(with).Y, Distance = Three(with).Z }); break;
            case "look": eye.Look(eye.Now with { At = Three(with) }); break;
            case "go": of.Go(Whole(with) - 1, true); break;
            case "speed": of.Screen.Time.Speed = with.ToFloat(); break;
            case "tab": of.Screen.Options.Turn(Whole(with)); break;
            case "point": of.Screen.Options.Point(with); break;
            case "advanced": of.Screen.Options.Unfold(with != "no"); break;
            case "search": of.Screen.Options.Search(with); break;
            case "list": foreach (var one in of.Screen.Options.Now.Options) GD.Print($"{one.On.Title} / {one.Heading} / {one.Name} = {one.Read(one.Value)} [{one.Kind} {one.Span}] {(one.IsMoved ? "MOVED " : "")}{(one.Does ? "" : "(does nothing now)")}"); break;
            case "set": Set(with.Split(' ', 2)); break;
            case "say": GD.Print($"{step}: {of.Now?.Status} | {Engine.GetFramesPerSecond()} fps, Rupture {RuptureLoop.Instance?.StepTime:0.0} ms a step, {RuptureLoop.Instance?.FrameTime:0.0} ms a frame, physics {RuptureLoop.Instance?.PhysicsTime:0.0} ms"); break;
            default: GD.PushWarning($"{what} means nothing to the showcase"); break;
        }
    }

    void Set(string[] what)
    {
        foreach (var one in of.Screen.Options.Now.Options)
            if (one.Name == what[0]) one.Value = GD.StrToVar(what[1]);
    }

    /// <summary>A frame is ready to be drawn.</summary>
    internal void Drawn()
    {
        if (folder != null && step > 0 && step % each == 0)
        {
            RenderingServer.ForceDraw(false);
            of.GetViewport().GetTexture().GetImage().SaveJpg($"{folder}/f_{step:0000}.jpg", 0.92f);
        }

        // (Without pictures: how long each frame took, by the clock on the wall.)
        ulong now = Time.GetTicksUsec();
        if (drawn > 0) pace.Add((now - drawn) * 1e-6f, step);
        drawn = now;
        if (last == 0 || step < last || over) return;
        over = true;
        if (folder == null) GD.Print($"Showcase: {pace}");
        of.GetTree().Quit();
    }
}
