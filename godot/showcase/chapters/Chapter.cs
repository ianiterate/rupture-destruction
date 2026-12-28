using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Rupture.Showcase;

/// <summary>What stands in one bay of the hall, and what is to be tried there. A chapter builds in its own space: +Z faces the aisle.</summary>
public abstract partial class Chapter : Node3D
{
    readonly List<Subject> subjects = new();
    readonly List<Deed> deeds = new();

    /// <summary>How the camera looks at it first.</summary>
    internal virtual View View => new(new Vector3(0f, 2f, 0f), -24f, 6f, 15f);

    /// <summary>The tools at hand, by name; the first is the one taken up.</summary>
    internal abstract IReadOnlyList<string> Tools { get; }

    /// <summary>The things whose options are in the panel.</summary>
    internal IReadOnlyList<Subject> Subjects => subjects;

    /// <summary>The buildings in it.</summary>
    internal IEnumerable<RuptureBuilding> Buildings => GetChildren().OfType<RuptureBuilding>();

    /// <summary>What it does at the press of a button.</summary>
    internal IReadOnlyList<Deed> Deeds => deeds;

    /// <summary>A line on what is going on in it; empty for none.</summary>
    internal virtual string Status => "";

    /// <summary>What its colours mean; null when it has none.</summary>
    internal virtual Legend Legend => null;

    /// <summary>Whether the recording is at hand in it, as a line to draw along.</summary>
    internal virtual bool ShowsReplay => false;

    /// <summary>Whoever walks in it and sees it with their own eyes; null: the camera circles it.</summary>
    internal virtual Walker Walker => null;

    /// <summary>What the whole demo has: dust, rubble, marks, the recorder.</summary>
    internal Common Common { get; set; }

    /// <summary>Puts everything there. The chapter is in the scene, in its bay.</summary>
    protected abstract void Build();

    /// <summary>Someone comes to it.</summary>
    internal virtual void Enter() { }

    /// <summary>Someone leaves it: what still runs stops.</summary>
    internal virtual void Leave() { }

    /// <summary>Everything as it was, options aside. What Rupture can restore itself is whole again already.</summary>
    internal virtual void Restore()
    {
        foreach (var one in FindChildren("*", "", true, false))
        {
            if (one is Loose loose) loose.Home();
            else if (one is Explosion smoke) smoke.Clear();
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        Build();
        foreach (var one in FindChildren("*", "", true, false).OfType<RuptureDentable>()) one.Dented += at => Common.Sounds.Dent(at);
    }

    /// <summary>Has a thing's options in the panel.</summary>
    /// <param name="title">What it is called there.</param>
    /// <param name="of">Its node.</param>
    /// <param name="first">The options the chapter is about.</param>
    private protected void Offer(string title, GodotObject of, params string[] first) => Offer(title, [of], first);

    /// <summary>The same for several alike, that are set as one.</summary>
    private protected void Offer(string title, IReadOnlyList<GodotObject> all, params string[] first) => subjects.Add(new Subject(title, all, first));

    /// <summary>The same for a part of things that break: what they are made of, what holds them.</summary>
    /// <param name="title">What it is called there.</param>
    /// <param name="of">The things.</param>
    /// <param name="part">Finds it in one of them.</param>
    /// <param name="first">The options the chapter is about.</param>
    private protected void Offer(string title, Recut of, Func<RuptureObject, GodotObject> part, params string[] first) => subjects.Add(of.With(title, part, first));

    /// <summary>Has a button.</summary>
    /// <param name="name">What it says.</param>
    /// <param name="what">What it does.</param>
    private protected void Offer(string name, Action what) => deeds.Add(new Deed(name, () =>
    {
        Common.Stir();
        what();
    }));

    /// <summary>Changes options of a thing as the panel does, where they are then seen changed.</summary>
    /// <param name="of">Its node.</param>
    /// <param name="to">The options and what to.</param>
    private protected void Set(GodotObject of, params (string Name, Variant Value)[] to)
    {
        var subject = subjects.First(one => one.Of == of);
        foreach (var (name, value) in to) subject.Options.First(one => one.Name == name).Value = value;
    }

    /// <summary>Puts things there that break, and has their options in the panel, one for all of them.</summary>
    /// <param name="title">What they are called there.</param>
    /// <param name="made">Makes one, by its place in the list.</param>
    /// <param name="at">Where they stand.</param>
    /// <param name="first">The options the chapter is about.</param>
    private protected Recut Breaks(string title, Func<int, RuptureObject> made, IReadOnlyList<Vector3> at, params string[] first) => BreaksOn(this, title, made, Array.ConvertAll(at.ToArray(), one => new Transform3D(Basis.Identity, one)), first);

    /// <summary>The same for a single thing.</summary>
    private protected Recut Breaks(string title, Func<RuptureObject> made, Vector3 at, params string[] first) => Breaks(title, _ => made(), [at], first);

    /// <summary>The same on something that is turned, where each may be turned as well.</summary>
    /// <param name="on">That.</param>
    /// <param name="title">What they are called in the panel.</param>
    /// <param name="made">Makes one, by its place in the list.</param>
    /// <param name="at">Where they stand on it.</param>
    /// <param name="first">The options the chapter is about.</param>
    private protected Recut BreaksOn(Node3D on, string title, Func<int, RuptureObject> made, IReadOnlyList<Transform3D> at, params string[] first)
    {
        var all = new Recut { Name = title };
        on.AddChild(all);
        all.Stand(title, at, made, first);
        subjects.Add(all.Subject);
        return all;
    }

    /// <summary>Puts up one of the buildings that are baked for the showcase.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="at">Where its foot goes.</param>
    private protected RuptureBuilding Raise(string name, Vector3 at)
    {
        var made = Frames.Make(name);
        made.Position = at;
        AddChild(made);
        return made;
    }

    /// <summary>Puts one of the sample buildings there, which are baked already.</summary>
    /// <param name="name">building or domino.</param>
    /// <param name="at">Where it stands, and how it is turned.</param>
    private protected RuptureBuilding Sample(string name, Transform3D at)
    {
        var made = GD.Load<PackedScene>($"res://demo/kit/sample_{name}.tscn").Instantiate<RuptureBuilding>();
        made.Transform = at;
        AddChild(made);
        return made;
    }

    /// <summary>Takes nodes out of a scene of the plain demos and puts them here.</summary>
    /// <param name="scene">The scene's name.</param>
    /// <param name="moved">How far they are moved.</param>
    /// <param name="nodes">Their names.</param>
    /// <returns>They, in that order.</returns>
    private protected Node3D[] Lend(string scene, Vector3 moved, params string[] nodes)
    {
        var all = GD.Load<PackedScene>($"res://demo/{scene}.tscn").Instantiate();
        var lent = Array.ConvertAll(nodes, name => all.GetNode<Node3D>(name));
        foreach (var one in lent)
        {
            all.RemoveChild(one);
            one.Owner = null;
            one.Position += moved;
            AddChild(one);
        }

        all.Free();
        return lent;
    }
}
