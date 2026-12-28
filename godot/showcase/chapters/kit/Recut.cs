using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>
/// Things that are cut as they come. When an option is changed that says how they are cut, new ones stand in their place a moment later,
/// with all that was set.
/// </summary>
public partial class Recut : Node3D
{
    const ulong Pause = 350;    // ms after the last change: a slider is drawn, not set once

    // (What of an object is read as it is cut; the rest it follows as it stands or falls.)
    static readonly HashSet<string> headings = ["The cut", "Pattern", "The mesh", "With a skeleton", "Broken faces"], names = ["pieces", "Matter", "Moves", "hold_together", "again_pieces", "again_min_size", "break_again"];

    readonly List<(Subject subject, Func<RuptureObject, GodotObject> part)> parts = new();
    IReadOnlyList<Transform3D> places;
    Func<int, RuptureObject> make;
    ulong due;

    /// <summary>Their options.</summary>
    internal Subject Subject { get; private set; }

    /// <summary>They, as they are now.</summary>
    internal IEnumerable<RuptureObject> All => Subject.All.Cast<RuptureObject>();

    /// <summary>Puts them there.</summary>
    /// <param name="title">What they are called in the panel.</param>
    /// <param name="at">Where they stand.</param>
    /// <param name="made">Makes one, by its place in that list.</param>
    /// <param name="first">The options that come first.</param>
    internal void Stand(string title, IReadOnlyList<Transform3D> at, Func<int, RuptureObject> made, params string[] first)
    {
        (places, make) = (at, made);
        var all = new RuptureObject[places.Count];
        for (int i = 0; i < all.Length; i++)
        {
            all[i] = make(i);
            all[i].Transform = places[i];
        }

        Subject = new Subject(title, all, first);
        Subject.Changed += one => { if (headings.Contains(one.Heading) || names.Contains(one.Name)) Again(); };
        foreach (var one in all) AddChild(one);
    }

    void Again() => due = Time.GetTicksMsec() + Pause;

    /// <summary>The options of something that is part of them: its material, what decorates it, what holds it. They come again whenever one is changed.</summary>
    /// <param name="title">What it is called in the panel.</param>
    /// <param name="part">Finds it in one of them.</param>
    /// <param name="first">The options that come first.</param>
    internal Subject With(string title, Func<RuptureObject, GodotObject> part, params string[] first)
    {
        var made = new Subject(title, Parts(All, part), first);
        made.Changed += _ => Again();
        parts.Add((made, part));
        return made;
    }

    // (Not each of them needs to have it, and several may share one.)
    static GodotObject[] Parts(IEnumerable<RuptureObject> of, Func<RuptureObject, GodotObject> part) => of.Select(part).Where(one => one != null).Distinct().ToArray();

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (due == 0 || Time.GetTicksMsec() < due) return;
        due = 0;
        var old = All.ToArray();
        var fresh = new RuptureObject[old.Length];
        for (int i = 0; i < old.Length; i++)
        {
            fresh[i] = make(i);
            fresh[i].Transform = places[i];
        }

        Subject.All = fresh;
        foreach (var (subject, part) in parts) subject.All = Parts(fresh, part);
        for (int i = 0; i < old.Length; i++)
        {
            RemoveChild(old[i]);
            old[i].QueueFree();
            AddChild(fresh[i]);
        }
    }
}
