using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>One thing of a chapter whose options can be changed: a node of Rupture, by the name the chapter gives it; or several alike, that are changed together.</summary>
sealed class Subject
{
    const int MostMain = 4;

    readonly List<Option> options;
    IReadOnlyList<GodotObject> all;

    /// <summary>Initializes a new instance of the <see cref="Subject"/> class.</summary>
    /// <param name="title">What it is called on screen.</param>
    /// <param name="all">The node, or all of them.</param>
    /// <param name="first">The options the chapter is about, in the order they come first.</param>
    internal Subject(string title, IReadOnlyList<GodotObject> all, params string[] first)
    {
        Title = title;
        this.all = all;
        First = first;
        options = OptionList.Of(this);
        Main = (First.Count > 0 ? First.Select(Named).Where(one => one != null) : options).Take(MostMain).ToList();
        Look();
    }

    /// <summary>An option was changed, by whoever plays or by a reset.</summary>
    internal event Action<Option> Changed;

    /// <summary>What it is called on screen.</summary>
    internal string Title { get; }

    /// <summary>The names of the options the chapter is about, those that change the most first.</summary>
    internal IReadOnlyList<string> First { get; }

    /// <summary>The few options that are seen at once: the first of those the chapter is about. Where it names none, the first there are.</summary>
    internal IReadOnlyList<Option> Main { get; }

    /// <summary>One of its options.</summary>
    /// <param name="name">Its name, as code has it.</param>
    internal Option Named(string name) => options.Find(one => one.Name == name);

    /// <summary>Everything about it that can be changed.</summary>
    internal IReadOnlyList<Option> Options => options;

    /// <summary>The node; the first where there are more.</summary>
    internal GodotObject Of => all[0];

    /// <summary>All of them. When a chapter makes them again, the new ones are given what was set on the old.</summary>
    internal IReadOnlyList<GodotObject> All
    {
        get => all;
        set => MadeAgain(value);
    }

    void MadeAgain(IReadOnlyList<GodotObject> now)
    {
        var set = options.Where(one => one.IsMoved).Select(one => (one, all.Select(node => node.Get(one.Name)).ToArray())).ToList();
        all = now;
        foreach (var (one, was) in set) one.Give(was);
        Look();
    }

    /// <summary>How many options are not as the chapter began.</summary>
    internal int Moved => options.Count(one => one.IsMoved);

    /// <summary>Puts all of them back to how the chapter began.</summary>
    internal void Reset() { foreach (var one in options.Where(one => one.IsMoved).ToList()) one.Reset(); }

    /// <summary>An option was given another value.</summary>
    internal void Tell(Option one)
    {
        Look();
        Changed?.Invoke(one);
    }

    // Which options do something now: another setting can switch one on.
    void Look()
    {
        var seen = new HashSet<string>();
        foreach (var one in Of.GetPropertyList())
            if ((one["usage"].AsInt64() & (long)PropertyUsageFlags.Editor) != 0) seen.Add(one["name"].AsString());
        foreach (var one in options) one.Does = seen.Contains(one.Name);
    }
}
