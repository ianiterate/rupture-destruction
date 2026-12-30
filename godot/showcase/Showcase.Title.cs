using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <content>The title, the menu, and the hall being furnished behind them.</content>
public partial class Showcase
{
    const float Bright = 0.16f;     // how dark the hall stays behind the title

    readonly List<RuptureObject> first = new();
    Stroll stroll;
    int waited;

    // For a film: all of it at once, and straight into a chapter.
    void Furnish()
    {
        for (int i = 0; i < Chapters.All.Count; i++) Stand(i);
        Go(take.Chapter, false);
    }

    void Open()
    {
        stroll = eye.Strolls = new Stroll();
        rig.Light(Hall.Bay(stroll.Bay), true);
        screen.Blind = 1f;
        screen.Title.Again();
        GetViewport().Disable3D = chapters.Count < Chapters.All.Count;
    }

    // (At its first start a Mac makes the shaders of all that comes into view, and nothing moves until it has. So the hall is not looked at before all
    // of it stands: they are then made at once, by all of its cores.)
    // One chapter after the other comes to stand, a few frames apart, so that the title goes on moving.
    void AtTitle(float time)
    {
        if (!GetViewport().Disable3D && stroll.Go(time)) rig.Light(Hall.Bay(stroll.Bay), true);
        screen.Blind = 1f - stroll.Seen * (1f - Bright);
        if (screen.Title.IsReady) return;
        int all = Chapters.All.Count;
        if (chapters.Count < all)
        {
            if (++waited % 3 != 0) return;
            screen.Title.Tell(0.5f * chapters.Count / all, $"Bay {chapters.Count + 1} of {all}: {Chapters.All[chapters.Count].Name}");
            Stand(chapters.Count);
            // (What the first chapter has is cut first. The rest follows while one looks round.)
            if (chapters.Count == 1) first.AddRange(chapters[0].FindChildren("*", "", true, false).OfType<RuptureObject>());
            return;
        }

        int ready = first.Count(one => !IsInstanceValid(one) || one.IsReady);
        GetViewport().Disable3D = false;
        screen.Title.Tell(ready >= first.Count ? 1f : 0.5f + 0.499f * ready / first.Count, $"Cutting the first {first.Count} things into pieces: {ready} done");
    }

    void Enter()
    {
        screen.Title.Open = false;
        GetViewport().GuiReleaseFocus();
        eye.Strolls = null;
        screen.Blind = 0f;
        Go(Mathf.Max(0, take?.Chapter ?? 0), true);
    }

    void ToTitle()
    {
        Resume();
        Now?.Leave();
        times.PutBack();
        here = -1;
        tools.Serve(null);
        Open();
    }

    void Pause()
    {
        if (screen.Menu.Open) return;
        stood = times.Stands;
        times.Stand(true);
        screen.Menu.Show(choices, screen.Title.Open);
    }

    void Resume()
    {
        if (!screen.Menu.Open) return;
        screen.Menu.Open = false;
        GetViewport().GuiReleaseFocus();
        if (screen.Title.Open) screen.Title.Again();
        times.Stand(stood);
    }

    // Escape: the mouse is let go; else out of a field, out of the menu, or into it.
    void Back()
    {
        if (caught) Catch(false);
        else if (screen.IsTyping) GetViewport().GuiReleaseFocus();
        else if (screen.Menu.Open) Resume();
        else Pause();
    }
}
