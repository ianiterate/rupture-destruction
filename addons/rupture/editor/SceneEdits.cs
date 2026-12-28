#if TOOLS
using System.Collections.Generic;
using Godot;

namespace Rupture.EditorSide;

/// <summary>Changes the open scene so that Ctrl+Z takes it back: what the Rupture menu puts in, and what the fixes of the scene check put right.</summary>
[Tool]
public partial class SceneEdits : RefCounted, IFixes
{
    readonly EditorUndoRedoManager past;

    /// <summary>Initializes a new instance of the <see cref="SceneEdits"/> class. (Godot makes one without anything while it reloads our code.)</summary>
    public SceneEdits() { }

    /// <summary>Initializes a new instance of the <see cref="SceneEdits"/> class.</summary>
    /// <param name="past">The editor's own undo.</param>
    internal SceneEdits(EditorUndoRedoManager past) => this.past = past;

    /// <summary>The root of the scene that is open, or null.</summary>
    internal static Node Root => EditorInterface.Singleton.GetEditedSceneRoot();

    /// <summary>How many changes were made or taken back by it: another number, and what was found out about the scene may no longer hold.</summary>
    internal int Count { get; private set; }

    /// <summary>Selects one node and shows it in the inspector.</summary>
    internal static void Choose(Node one)
    {
        var chosen = EditorInterface.Singleton.GetSelection();
        chosen.Clear();
        chosen.AddNode(one);
        EditorInterface.Singleton.EditNode(one);
    }

    /// <summary>Says what is in the way, in the corner of the editor.</summary>
    internal static void Complain(string what) => EditorInterface.Singleton.GetEditorToaster().PushToast(what, EditorToaster.Severity.Warning);

    /// <inheritdoc />
    public void Put(Node under, Node made)
    {
        past.CreateAction($"Create {made.Name}", customContext: Root);
        past.AddDoMethod(this, MethodName.Add, under, made);
        past.AddDoReference(made);
        past.AddUndoMethod(this, MethodName.Take, under, made);
        past.CommitAction();
    }

    /// <summary>Puts one node round another, in its place in the scene.</summary>
    /// <param name="round">The outer one, new.</param>
    /// <param name="inner">The one that goes under it.</param>
    internal void PutRound(Node3D round, Node3D inner)
    {
        past.CreateAction($"Put {round.Name} round {inner.Name}", customContext: Root);
        past.AddDoMethod(this, MethodName.Wrap, round, inner);
        past.AddDoReference(round);
        past.AddUndoMethod(this, MethodName.Unwrap, round, inner);
        past.CommitAction();
    }

    /// <inheritdoc />
    public void Set(Node of, StringName setting, Variant value)
    {
        past.CreateAction($"Set {setting} of {of.Name}", customContext: Root);
        past.AddDoProperty(of, setting, value);
        past.AddUndoProperty(of, setting, of.Get(setting));
        past.CommitAction();
        Count++;
    }

    // (What was baked from the parts as they are now is right whatever is undone after: there is nothing to take back.)
    /// <inheritdoc />
    public void Bake(RuptureBuilding building)
    {
        SavedBeside.KeepBake(building);
        Count++;
    }

    /// <inheritdoc />
    public void SaveCut(RuptureObject one)
    {
        if (one.SaveCut() > 0) SavedBeside.KeepCut(one);
        one.NotifyPropertyListChanged();
        Count++;
    }

    /// <summary>Undo's own step: a node goes into the scene, with all that is under it.</summary>
    /// <param name="under">Under what.</param>
    /// <param name="made">The node.</param>
    public void Add(Node under, Node made)
    {
        under.AddChild(made, true);
        Own(made, Root);
        Count++;
    }

    /// <summary>Undo's own step: it goes out again.</summary>
    /// <param name="under">Under what it is.</param>
    /// <param name="made">The node.</param>
    public void Take(Node under, Node made)
    {
        under.RemoveChild(made);
        Count++;
    }

    /// <summary>Undo's own step: one node goes round another.</summary>
    /// <param name="round">The outer one.</param>
    /// <param name="inner">The one that goes under it.</param>
    public void Wrap(Node3D round, Node3D inner)
    {
        var parent = inner.GetParent();
        int place = inner.GetIndex();
        round.Transform = new Transform3D(inner.Basis.Orthonormalized(), inner.Position);
        parent.AddChild(round, true);
        parent.MoveChild(round, place);
        round.Owner = Root;
        Move(inner, round);
        Count++;
    }

    /// <summary>Undo's own step: it is taken off again.</summary>
    /// <param name="round">The outer one.</param>
    /// <param name="inner">The one under it.</param>
    public void Unwrap(Node3D round, Node3D inner)
    {
        var parent = round.GetParent();
        int place = round.GetIndex();
        Move(inner, parent);
        parent.RemoveChild(round);
        parent.MoveChild(inner, place);
        Count++;
    }

    static void Own(Node one, Node root)
    {
        one.Owner = root;
        foreach (var child in one.GetChildren()) Own(child, root);
    }

    // (What is under a node of an instanced scene keeps belonging to that scene.)
    static void Move(Node3D one, Node to)
    {
        var owned = new List<Node>();
        Find(one);
        one.Reparent(to);
        foreach (var node in owned) node.Owner = Root;

        void Find(Node node)
        {
            if (node.Owner == Root) owned.Add(node);
            foreach (var child in node.GetChildren()) Find(child);
        }
    }
}
#endif
