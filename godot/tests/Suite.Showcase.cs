#if TOOLS
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Showcase;

namespace Rupture.Tests;

/// <content>The demo project: it starts, everything in it can be used, and it has every option there is, with what it does.</content>
public partial class Suite
{
    const string ShowcaseScene = "res://showcase/showcase.tscn";

    static bool IsSetting(Godot.Collections.Dictionary one) => ((PropertyUsageFlags)one["usage"].AsInt64()).HasFlag(PropertyUsageFlags.ScriptVariable | PropertyUsageFlags.Editor);

    // What a chapter uses, and what is not for one: there is nothing to turn while it plays.
    static readonly HashSet<string> notShown =
    [
        nameof(RuptureStriker),         // the ball, the rifle and the dozer have its settings among their own
        nameof(RuptureElement),         // read as a building is baked, in the editor
        nameof(RuptureRepeat),          // has no settings
        nameof(RuptureStructure),       // a baked building, in a file
        nameof(RuptureCut),             // pieces that were cut beforehand, in a file
        nameof(RuptureBench),           // measures a building, in a scene of its own
        nameof(RuptureLayers), nameof(RuptureWallLayer), // parts a wall as the scene starts: no chapter has one yet
        nameof(RuptureWatcher),         // Rupture's own
    ];

    // Its first chapter, by way of the title as a player comes to it.
    async Task<Showcase.Showcase> Showcased()
    {
        var made = ResourceLoader.Load<PackedScene>(ShowcaseScene).Instantiate<Showcase.Showcase>();
        AddChild(made);
        if (made.Now == null)
        {
            await Until(() => made.Screen.Title.IsReady, "the hall is furnished behind the title");
            made.Screen.Title.FindChildren("*", "Button", true, false).OfType<Button>().First().EmitSignal(BaseButton.SignalName.Pressed);
            await Steps(2);
        }

        Check(made.Now != null, "it is in a chapter");
        return made;
    }

    /// <summary>Every tool of every chapter can be used and every button pressed without an error, and then all of it is put back.</summary>
    [Test]
    public async Task EverythingInTheShowcaseWorks()
    {
        var wrong = new ErrorCount();
        OS.AddLogger(wrong);
        try
        {
            var made = await Showcased();
            for (int i = 0; i < Chapters.All.Count; i++)
            {
                made.Go(i, false);
                string where = Chapters.All[i].Name;
                Check(made.Now.Subjects.Count > 0 && made.Tools.Hand.Count > 0, $"{where} has options and tools");
                foreach (var tool in made.Tools.Hand.ToArray())
                {
                    made.Tools.Take(tool.Title);
                    await Steps(2);
                    made.Tools.Press(made.Now.ToGlobal(made.Now.View.At));
                    await Steps(30);
                    made.Tools.Let();
                    await Steps(40);
                    Check(wrong.All.Count == 0, $"{where}, {tool.Title}: {string.Join("; ", wrong.All)}");
                }

                foreach (var deed in made.Now.Deeds)
                {
                    deed.Do();
                    await Steps(60);
                    Check(wrong.All.Count == 0, $"{where}, {deed.Name}: {string.Join("; ", wrong.All)}");
                }

                made.Times.PutBack();
                await Steps(3);
                foreach (var one in made.Now.Buildings) Check(one.StandingShare > 0.999f, $"{where}: {one.Name} stands again: {one.StandingShare}");
                Check(wrong.All.Count == 0, $"{where} is put back: {string.Join("; ", wrong.All)}");
            }
        }
        finally { OS.RemoveLogger(wrong); }
    }

    /// <summary>The shooting range is walked with the keys, and looked and shot with the mouse, once it is caught.</summary>
    [Test]
    public async Task TheRangeIsWalkedWithTheMouseAndTheKeys()
    {
        var made = await Showcased();
        made.Go(Chapters.All.Count - 1, false);
        await Frames(5);
        var walker = made.Now.Walker;
        var begun = walker.Sight;
        // (Walking goes by the clock on the wall.)
        Key(Godot.Key.W, true);
        await Until(() => (walker.Sight.Origin - begun.Origin).Dot(-begun.Basis.Z) > 1f, "W walks on");
        Key(Godot.Key.W, false);
        await Frames(3);
        await Click();
        Check(made.Caught, "a click takes hold of the mouse");
        Check(Flying() == 0, "and fires nothing");
        var looked = walker.Sight.Basis;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = OfView, Relative = new Vector2(200f, 0f), ScreenRelative = new Vector2(200f, 0f) });
        await Frames(3);
        Check(looked.Z.AngleTo(walker.Sight.Basis.Z) > 0.08f, "the mouse turns the head");
        Input.ParseInputEvent(Left(true));
        await Steps(2);
        Check(Flying() > 0, "the next click fires");
        Input.ParseInputEvent(Left(false));
        await Frames(2);
        Key(Godot.Key.Key2, true);
        await Frames(2);
        Key(Godot.Key.Key2, false);
        Check(made.Tools.Now.Title == "Cannon", $"2 takes the cannon: {made.Tools.Now.Title}");
        Key(Godot.Key.Escape, true);
        await Frames(2);
        Key(Godot.Key.Escape, false);
        Check(!made.Caught, "Escape lets the mouse go");
        Check(!made.Screen.Menu.Open, "and only that");

        int Flying() => made.FindChildren("*", "", true, false).OfType<RuptureStriker>().Count();
    }

    Vector2 OfView => GetViewport().GetVisibleRect().Size / 2f;

    InputEventMouseButton Left(bool down) => new() { ButtonIndex = MouseButton.Left, Pressed = down, Position = OfView, GlobalPosition = OfView };

    async Task Click()
    {
        Input.ParseInputEvent(Left(true));
        await Frames(2);
        Input.ParseInputEvent(Left(false));
        await Frames(2);
    }

    static void Key(Key which, bool down) => Input.ParseInputEvent(new InputEventKey { Keycode = which, PhysicalKeycode = which, Pressed = down });

    /// <summary>A ball that still rolls where a building stood is gone before that building is back.</summary>
    [Test]
    public async Task WhatWasThrownIsGoneWhenAllIsPutBack()
    {
        var made = await Showcased();
        made.Go(Chapters.All.Select(one => one.Name).ToList().IndexOf("Loads"), false);
        var frame = made.Now.Buildings.First();
        made.Tools.Take("Ball");
        await Steps(2);
        await Until(() => made.Tools.Usable, "the camera has come to the chapter");
        made.Tools.Press(made.Now.ToGlobal(made.Now.View.At));
        await Steps(5);
        var ball = made.FindChildren("*", nameof(RigidBody3D), true, false).OfType<RigidBody3D>().First(one => one.GetParent() is Thrown);
        // (In the place of a column, which is taken away for it.)
        var column = frame.ToGlobal(frame.Live.structure.elements.First(one => one.name.StartsWith("Column", System.StringComparison.Ordinal)).bounds.center.G);
        frame.Remove(column, 6f);
        (ball.GlobalPosition, ball.LinearVelocity) = (column, Vector3.Back * 8f);
        await Steps(1);
        Check(frame.StandingShare < 0.9f, $"the frame is broken: {frame.StandingShare}");
        made.Times.PutBack();
        await Steps(3);
        Check(frame.StandingShare > 0.999f, $"nothing strikes it as it is put back: {frame.StandingShare}");
    }

    /// <summary>Every kind of node that has settings is in some chapter, and every option says what it does and begins as its chapter has it.</summary>
    [Test]
    public async Task ShowcaseHasEveryOption()
    {
        Check(FileAccess.GetFileAsString(OptionWords.Kept) == WordsPage.Text(), "words.json is up to date: run showcase/options/words_page.tscn");
        var made = await Showcased();
        var shown = new HashSet<string>();
        var amiss = new List<string>();
        for (int i = 0; i < Chapters.All.Count; i++)
        {
            made.Go(i, false);
            var subjects = made.Now.Subjects.Concat(made.Tools.Hand.Select(tool => tool.Subject)).ToArray();
            foreach (var one in subjects)
            {
                for (var kind = one.Of.GetType(); kind != null; kind = kind.BaseType) shown.Add(kind.Name);
                string silent = string.Join(", ", one.Of.GetPropertyList().Where(IsSetting).Select(option => option["name"].AsString()).Where(name => string.IsNullOrWhiteSpace(OptionWords.Of(one.Of, name))));
                if (silent.Length > 0) amiss.Add($"{Chapters.All[i].Name}, {one.Title}: nothing is said of {silent}");
                string moved = string.Join(", ", one.Options.Where(option => option.IsMoved).Select(option => option.Name));
                if (moved.Length > 0) amiss.Add($"{Chapters.All[i].Name}, {one.Title}: moved before anyone touched it: {moved}");
                string lost = string.Join(", ", one.First.Where(name => one.Options.All(option => option.Name != name)));
                if (lost.Length > 0) amiss.Add($"{Chapters.All[i].Name}, {one.Title}: it has no {lost}");
            }
        }

        var kinds = typeof(RuptureNode).Assembly.GetTypes().Where(one => one.Namespace == nameof(Rupture) && !one.IsAbstract && one.IsDefined(typeof(GlobalClassAttribute), false));
        string missing = string.Join(", ", kinds.Select(one => one.Name).Where(name => !shown.Contains(name) && !notShown.Contains(name)));
        if (missing.Length > 0) amiss.Add($"no chapter has {missing}");
        Check(amiss.Count == 0, string.Join("\n        ", amiss));
    }
}
#endif
