using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>The base of the nodes that stand for the meshes under them: it makes those into one thing in play, and moves with it or moves it along.</summary>
[Tool]
public abstract partial class RuptureMeshNode : RuptureNode
{
    private protected RuptureMeshNode(MonoBehaviour asked, Settings settings) : base(asked, settings) { }

    /// <summary>What it is made of: how heavy it is, and what a blow or heat does to it.</summary>
    [Export] public RuptureMatter Matter { get; set; }

    /// <summary>It can be pushed, dropped and knocked over: a vase on a table. It weighs what its size and Matter make it weigh. Off: it stands fast.</summary>
    [Export] public bool Moves { get; set; }

    /// <summary>The meshes under it, once they are in play; null before, and without any.</summary>
    private protected ObjectBody Body { get; private set; }

    /// <summary>Whether its body has it now, and the node goes along with that.</summary>
    private protected virtual bool IsCarried => Moves;

    /// <summary>What it cannot do without a mesh.</summary>
    private protected abstract string WithoutMesh { get; }

    /// <summary>Puts the meshes under it in play.</summary>
    /// <returns>False when there is none.</returns>
    private protected bool Enter()
    {
        ProcessPhysicsPriority = RuptureLoop.BeforeItsStep;
        ProcessPriority = RuptureLoop.AfterItsFrame;
        Body = ObjectBody.Of(this);
        if (Body == null) { GD.PushWarning($"{Name}: {WithoutMesh}"); return false; }
        RuptureLoop.Need(this);
        return true;
    }

    /// <summary>What it is in play, where the node is now: a game may move the node and ask something of it in the same step.</summary>
    private protected MonoBehaviour Here
    {
        get
        {
            Body?.Move();
            return Component;
        }
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta) => Body?.Lead();

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (IsCarried) Body?.Follow();
        else Body?.Lead();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Body?.Leave();
        Component = null;
        Body = null;
        RequestReady();     // (put in the scene again, it begins anew)
    }
}
