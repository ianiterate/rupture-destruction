using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>
/// The demo of Rupture: a testing hall with a bay for every chapter, each with its tools and every option of what stands in it. This puts
/// it all together and takes the keys.
/// </summary>
public partial class Showcase : Node3D
{
    readonly Eye eye = new() { Name = "Eye" };
    readonly Rig rig = new() { Name = "Light" };
    readonly Screen screen = new() { Name = "Screen" };
    readonly List<Chapter> chapters = new();
    Common common;
    Toolbox tools;
    Times times;
    Take take;
    Choices choices;
    int here = -1;
    bool stood;     // time stood still before the menu was opened

    /// <summary>The chapter that is played.</summary>
    internal Chapter Now => here < 0 ? null : chapters[here];

    /// <summary>The tools.</summary>
    internal Toolbox Tools => tools;

    /// <summary>What is on screen.</summary>
    internal Screen Screen => screen;

    /// <summary>The camera.</summary>
    internal Eye Eye => eye;

    /// <summary>Time.</summary>
    internal Times Times => times;

    /// <inheritdoc />
    public override void _Ready()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;    // (one kind of decimal point, in the panel as in code)
        ProcessPriority = 2000;     // (drawn, and filmed, once everything has moved)
        var window = GetWindow();
        (window.ContentScaleSize, window.ContentScaleMode, window.ContentScaleAspect) = (new Vector2I(1920, 1080), Window.ContentScaleModeEnum.CanvasItems, Window.ContentScaleAspectEnum.Expand);
        common = new Common { Name = "Common", Eye = eye };
        tools = new Toolbox { Name = "Tools", Eye = eye };
        times = new Times { Name = "Times", Replay = common.Replay };
        // (What shows, and what moves what shows, goes on while the rest stands still.)
        foreach (var one in new Node[] { this, eye, rig, screen, times }) one.ProcessMode = ProcessModeEnum.Always;
        common.ProcessMode = tools.ProcessMode = ProcessModeEnum.Pausable;
        // (What the physics moves is drawn between its steps too, by Godot and by Rupture. The camera and all that goes by frames is not.)
        (GetTree().PhysicsInterpolation, PhysicsInterpolationMode) = (true, PhysicsInterpolationModeEnum.Off);
        HallLooks.Shade();
        HallLooks.Deepen();
        AddChild(new Hall { Name = "Hall" });
        foreach (var one in new Node[] { eye, rig, common, tools, times, screen }) AddChild(one);
        eye.MakeCurrent();
        Wire();
        take = Take.Asked(this);
        choices = new Choices(GetViewport(), rig.Air, take?.Picture, take == null);
        if (take is { AtTitle: false }) Furnish();
        else Open();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        GetTree().PhysicsInterpolation = false;
        GetWindow().FocusExited -= LetGo;
        if (caught) Input.MouseMode = Input.MouseModeEnum.Visible;
        choices.Dispose();
    }

    void Stand(int which)
    {
        var made = Chapters.All[which].Make();
        (made.Name, made.Common, made.Transform, made.ProcessMode) = ($"Chapter{which + 1}", common, Hall.Of(which), ProcessModeEnum.Pausable);
        AddChild(made);
        chapters.Add(made);
    }

    void Wire()
    {
        screen.List.Chosen += which => Go(which, true);
        screen.Tools.Chosen += which => tools.Take(which);
        screen.List.Menu += Pause;
        screen.Title.Entered += Enter;
        screen.Title.Menu += Pause;
        screen.Menu.Closed += Resume;
        screen.Menu.Title += ToTitle;
        foreach (var one in new System.Action<System.Action>[] { what => screen.Title.Left += what, what => screen.Menu.Left += what }) one(() => GetTree().Quit());
        screen.Time.Rewind += times.Rewind;
        screen.Time.PutBack += times.PutBack;
        screen.Replay.Play += times.Play;
        screen.Replay.Seek += times.Seek;
        tools.Used += common.Stir;
        common.Stirred += times.Wake;
        tools.Changed += () =>
        {
            screen.Tools.Mark(tools);
            Tell();
            ShowOptions();
        };
        times.Restored += () => { tools.Clear(); Now?.Restore(); };
        GetWindow().FocusExited += LetGo;
    }

    // Those of the chapter's things, and of the tool in hand.
    void ShowOptions()
    {
        var all = new List<Subject>(Now.Subjects);
        if (tools.Now != null) all.Add(tools.Now.Subject);
        screen.Options.Show(all);
    }

    /// <summary>Goes to a chapter.</summary>
    /// <param name="which">Its number, from 0.</param>
    /// <param name="fly">Flies there.</param>
    internal void Go(int which, bool fly)
    {
        if (which == here || which < 0 || which >= chapters.Count) return;
        Now?.Leave();
        Catch(false);
        here = which;
        eye.Walker = Now.Walker;
        times.PutBack();
        eye.Go(Hall.Of(which), Now.View, fly);
        rig.Light(Hall.Of(which), !fly);
        tools.Serve(Now);
        screen.List.Show(which);
        screen.List.Explain(Now.Legend);
        screen.Replay.Visible = Now.ShowsReplay;
        screen.Tools.Serve(tools, Now);
        Tell();
        Now.Enter();
        // (Whatever stands here is cut before the rest of the hall, the first of it first.)
        foreach (var one in Now.FindChildren("*", "", true, false).OfType<RuptureObject>().Reverse()) one.CutNext();
        ShowOptions();
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel")) { Back(); return; }
        if (here < 0 || screen.Menu.Open || (eye.Walker != null ? Aim(@event, eye.Walker) : tools.Use(@event) || eye.Take(@event))) return;
        if (@event is InputEventKey { Pressed: true, Echo: false } key) Press(key.Keycode);
    }

    /// <summary>A key was pressed.</summary>
    /// <param name="key">Which.</param>
    internal void Press(Key key)
    {
        switch (key)
        {
            case >= Key.Key0 and <= Key.Key9: tools.Take(((int)(key - Key.Key0) + 9) % 10); break;
            case Key.E: tools.Turn(); break;
            case Key.T: times.Rewind(); break;
            case Key.R: times.PutBack(); break;
            case Key.Space: times.Stand(!times.Stands); break;
            case Key.H: screen.Shown = !screen.Shown; break;
            case Key.F: eye.Home(); break;
            case Key.Q: screen.Time.Speed = screen.Time.Speed > 0.5 ? 0.2 : 1.0; break;
            case Key.Pageup: Go(Mathf.PosMod(here - 1, chapters.Count), true); break;
            case Key.Pagedown: Go(Mathf.PosMod(here + 1, chapters.Count), true); break;
            default: break;
        }
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta) => take?.Step();

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (screen.Title.Open) AtTitle((float)Clock.Real(delta));
        if (here < 0) { take?.Drawn(); return; }
        times.Speed = screen.Time.Speed;
        screen.Time.Tell(times.Stands);
        tools.Usable = !times.RunsBack && !eye.Flies;
        if (eye.Walker != null) eye.Walker.Follows = !screen.Menu.Open && !screen.IsTyping;
        if (screen.Replay.Visible) screen.Replay.Tell(common.Replay);
        screen.Rewinds(times.RunsBack ? common.Replay.Moment : null);
        screen.Tell(Now.Status);
        take?.Drawn();
    }
}
