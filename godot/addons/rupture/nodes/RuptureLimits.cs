using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// How much may go on at once, over all buildings and objects together, and what it does when it becomes too much. One anywhere in the
/// scene; without it the usual limits hold.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureLimits : RuptureTool
{
    static RuptureLimits ruling;
    int vehicles;
    Camera3D eye;

    // (Which layers rubble goes on is Rupture's own affair here, and vehicles and the camera are chosen as Godot does it.)
    static readonly Settings settings = Settings.Of(typeof(RuptureManager), nameof(RuptureManager.rubbleLayer), nameof(RuptureManager.debrisLayer), nameof(RuptureManager.vehicleLayer));

    /// <summary>Initializes a new instance of the <see cref="RuptureLimits"/> class.</summary>
    public RuptureLimits() : base(new RuptureManager(), settings) { }

    /// <summary>The physics layer (1 to 28) that your vehicles are on. Rubble lighter than Vehicle Ignores Below does not stop what is on it. 0: the layer the project calls Vehicle, if there is one.</summary>
    [Export(PropertyHint.Range, "0,28,1")] public int VehicleLayer { get => vehicles; set { vehicles = value; Tell(); } }

    /// <summary>With Freeze Behind: the camera that does not look back. Empty: the one the game is seen through.</summary>
    [Export] public Camera3D BehindCamera { get => eye; set { eye = value; Tell(); } }

    RuptureManager Manager => Component as RuptureManager;

    /// <summary>Loose pieces stopped behind the camera now, which go on when it comes near again (see Freeze Behind).</summary>
    public int HeldBehind => Manager?.HeldBehind ?? 0;

    /// <summary>What the physics took of late in a frame that had a step in it, ms. Measured only while Adapt Bodies is on.</summary>
    public float PhysicsMs => Manager?.PhysicsMs ?? 0f;

    /// <summary>What the processor took of late to draw a frame, all of the scene, ms. Measured only while Adapt Bodies is on.</summary>
    public float DrawMs => Manager?.DrawMs ?? 0f;

    /// <summary>How long the frames of late were from one to the next, ms. Measured only while Adapt Bodies is on.</summary>
    public float FrameMs => Manager?.FrameMs ?? 0f;

    /// <summary>How many draws what is loose or opened up in all buildings took last frame.</summary>
    public static int LooseDraws => RuptureManager.LooseDraws;

    /// <summary>Whether settled rubble is merged sooner than usual: with Adapt Bodies on, while the limit is as low as it goes and frames are still too long.</summary>
    public static bool MergesSooner => RuptureManager.MergesSooner;

    /// <summary>How many parts of buildings may move at once as it is now: less than Max Bodies while Adapt Bodies holds it down.</summary>
    public static int BodyLimit => RuptureManager.BodyLimit;

    /// <summary>Game time lost to slow motion under load so far, s.</summary>
    public float SlowedSeconds => Manager?.SlowedSeconds ?? 0f;

    /// <inheritdoc />
    private protected override string Doing
    {
        get
        {
            if (!Manager) return null;
            string says = $"Parts moving: {RuptureBuilding.MovingParts} of {BodyLimit}. Settled: {RuptureBuilding.SettledParts} of {Baked.BakedBuilding.MaxSettled}.";
            if (Manager.piecesAhead > 0 && ReadyPieces.Waiting > 0) says += $" Pieces made ahead: {ReadyPieces.Waiting} of {Manager.piecesAhead}.";
            if (Manager.freezeBehind) says += $" Stopped behind the camera: {HeldBehind}.";
            if (PhysicsMs > 0f) says += $" The physics takes {PhysicsMs:0.0} ms of a frame, drawing {DrawMs:0.0} ms with {LooseDraws} draws for loose parts, and the whole frame {FrameMs:0.0} ms.";
            return MergesSooner ? says + " Settled rubble is merged sooner: frames are still too long." : says;
        }
    }

    // (What belongs to a setting that is switched off is not shown.)
    private protected override bool Applies(string setting, bool within) => setting switch
    {
        nameof(RuptureManager.behindTime) or nameof(RuptureManager.behindDistance) or nameof(RuptureManager.removeBehind) => ((RuptureManager)Asked).freezeBehind,
        nameof(RuptureManager.fewestBodies) or nameof(RuptureManager.physicsShare) or nameof(RuptureManager.frameRateToKeep) => ((RuptureManager)Asked).adaptBodies,
        nameof(RuptureManager.piecesAheadTime) => ((RuptureManager)Asked).piecesAhead > 0,
        _ => true,
    };

    /// <summary>Puts back all that Rupture has broken, cut, heated or melted, and clears the rubble it left: a level restarted without loading it again.</summary>
    /// <returns>How many objects and buildings were put back.</returns>
    public static int RestoreAll() => RuptureManager.RestoreAll();

    // (One that Rupture made for itself, before this was there, makes way.)
    private protected override MonoBehaviour AddTo(GameObject host)
    {
        if (!IsInstanceValid(ruling))
        {
            var usual = UnityEngine.Object.FindAnyObjectByType<RuptureManager>();
            if (usual) UnityEngine.Object.Destroy(usual.gameObject);
            ruling = this;
        }

        return host.AddComponent<RuptureManager>();
    }

    private protected override void Prepare() => Tell();

    void Tell()
    {
        if (Manager is not { } manager) return;
        manager.vehicleLayer = vehicles - 1;
        manager.behindCamera = eye == null ? null : UnityEngine.Camera.Of(eye);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        if (ruling == this) ruling = null;
        base._ExitTree();
    }
}
