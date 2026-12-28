using System;
using Godot;
using Rupture.Baked;
using UnityEngine;

namespace Rupture;

/// <summary>
/// A building that can be broken. Put the building's parts under it (each wall, column and slab a MeshInstance3D of its own,
/// closed and with thickness) and press Bake. In play it stands by its joints, breaks where it is struck, and what loses its
/// support comes down.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureBuilding : RuptureNode
{
    /// <summary>Initializes a new instance of the <see cref="RuptureBuilding"/> class.</summary>
    public RuptureBuilding() : base(new BakedBuilding(), settings) { }

    const double LoadsEvery = 0.1;      // s

    static readonly Settings settings = Settings.Of(typeof(BakedBuilding), nameof(BakedBuilding.layer), nameof(BakedBuilding.mergeOnGpu)).Under(headings);

    LoadsView loads;
    double sinceLoads;
    Transform3D stands;     // where it was put in play

    /// <summary>Pieces came loose: how many, and where.</summary>
    /// <param name="count">How many.</param>
    /// <param name="at">Where, in the world.</param>
    [Signal] public delegate void BrokeEventHandler(int count, Godot.Vector3 at);

    /// <summary>The pre-cut building. Bake makes it.</summary>
    [Export] public RuptureStructure Structure { get; set; }

    /// <summary>What its parts are made of, but for those with a RuptureElement that says otherwise. Empty: concrete.</summary>
    [ExportGroup("Bake")]
    [Export] public RuptureMatter Matter { get; set; }

    /// <summary>Drawn on the faces that breaking opens. Empty: a part's second material if it has one, else a rough grey.</summary>
    [Export] public Godot.Material Inside { get; set; }

    /// <summary>Parts are cut into pieces about this heavy, kg.</summary>
    [Export(PropertyHint.Range, "1,5000,1,or_greater")] public float PieceMass { get; set; } = 220f;

    /// <summary>The most pieces one part is cut into, however heavy it is.</summary>
    [Export(PropertyHint.Range, "1,200,1")] public int MaxPieces { get; set; } = 48;

    /// <summary>
    /// Into how many parts a pane of glass is cut, however light it is, so that a shot takes out part of it and the rest stays in its
    /// frame, cracked. 20 is good. The glass then carries nothing of the building's weight. 0: a pane is cut by its weight like
    /// anything else, which leaves a small one whole until it all goes.
    /// </summary>
    [Export(PropertyHint.Range, "0,100,1,or_greater")] public int GlassPieces { get; set; }

    /// <summary>Storeys are grouped into sections about this tall, m; a whole section is drawn as one mesh.</summary>
    [Export] public float SectionHeight { get; set; } = 9f;

    /// <summary>Parts closer than this count as touching, and are joined, m.</summary>
    [Export] public float ContactGap { get; set; } = 0.02f;

    /// <summary>Parts whose bottom is within this height of the building's lowest point stand on the ground, m.</summary>
    [Export] public float GroundHeight { get; set; } = 0.05f;

    /// <summary>
    /// In play: covers each part in the colour of what it carries. Green: no more than it was made for; yellow: half way to its limit;
    /// red: at its limit or over it, and it gives way. For it Strain has to be on. It takes some time: for trying out, and for games that are about it.
    /// </summary>
    [ExportGroup("Loads")]
    [Export] public bool ShowLoads { get; set; }

    /// <summary>The building in play, with everything Rupture can do to it; null in the editor and while it is not baked.</summary>
    public BakedBuilding Live
    {
        get
        {
            Lead();
            return Component as BakedBuilding;
        }
    }

    /// <summary>The share of its mass that still stands, 0 to 1.</summary>
    public float StandingShare => Live ? Live.StandingShare : 0f;

    /// <summary>Breaks loose what is within reach of a point, at once, and gives it a speed.</summary>
    /// <param name="point">Where, in the world.</param>
    /// <param name="radius">How far round it, m.</param>
    /// <param name="velocity">The speed the pieces take, m/s.</param>
    /// <returns>The mass that came loose, kg.</returns>
    public float Break(Godot.Vector3 point, float radius, Godot.Vector3 velocity) => Live ? Live.Break(UnityEngine.Vector3.From(point), radius, UnityEngine.Vector3.From(velocity)) : 0f;

    /// <summary>Breaks loose what is within reach of a point, at once, and lets it drop.</summary>
    /// <param name="point">Where, in the world.</param>
    /// <param name="radius">How far round it, m.</param>
    /// <returns>The mass that came loose, kg.</returns>
    public float Break(Godot.Vector3 point, float radius) => Break(point, radius, Godot.Vector3.Zero);

    /// <summary>Takes away what is within reach of a point.</summary>
    /// <param name="point">Where, in the world.</param>
    /// <param name="radius">How far round it, m.</param>
    /// <returns>The mass that went, kg.</returns>
    public float Remove(Godot.Vector3 point, float radius) => Live ? Live.Remove(UnityEngine.Vector3.From(point), radius) : 0f;

    /// <summary>Takes away what is inside a box: a saw's cut, a demolition charge along a row of columns.</summary>
    /// <param name="box">The box's middle and how it is turned, in the world.</param>
    /// <param name="size">How large it is, m.</param>
    /// <returns>The mass that went, kg.</returns>
    public float RemoveBox(Transform3D box, Godot.Vector3 size)
        => Live ? Live.RemoveBox(UnityEngine.Vector3.From(box.Origin), UnityEngine.Quaternion.From(box.Basis.GetRotationQuaternion()), UnityEngine.Vector3.From(size * 0.5f)) : 0f;

    /// <summary>Brings it down storey by storey, wherever it was struck.</summary>
    /// <param name="share">How much of it, 0 to 1.</param>
    /// <param name="seconds">How long the cutting takes.</param>
    /// <returns>How many storeys will go.</returns>
    public int Collapse(float share, float seconds) => Live ? Live.Collapse(share, seconds) : 0;

    /// <summary>Brings all of it down storey by storey, in three seconds.</summary>
    /// <returns>How many storeys will go.</returns>
    public int Collapse() => Collapse(1f, 3f);

    /// <summary>Puts it back as it stood before the first blow.</summary>
    /// <returns>Whether there was something to put back.</returns>
    public bool Restore() => Live && Live.Restore();

    /// <summary>Puts every building in the scene back as it stood, and clears the rubble and the debris.</summary>
    /// <returns>How many were put back.</returns>
    public static int RestoreAll() => BakedBuilding.RestoreAll();

    /// <summary>Heats what is within reach of a point, all of its heat to half way and nothing at the edge. Call it every physics step for as long as it burns.</summary>
    /// <param name="point">Where, in the world.</param>
    /// <param name="radius">How far round it, m.</param>
    /// <param name="temperature">How hot it is there, degrees C.</param>
    /// <param name="seconds">How long it burned since the last call.</param>
    /// <returns>How many pieces it reached.</returns>
    public static int Heat(Godot.Vector3 point, float radius, float temperature, float seconds) => RuptureHeat.At(UnityEngine.Vector3.From(point), radius, temperature, seconds);

    /// <summary>A blast: breaks what it reaches and throws what is loose.</summary>
    /// <param name="point">Where, in the world.</param>
    /// <param name="energy">J: a hand grenade is about 0.5 MJ, a rocket a few MJ, a demolition charge tens of MJ.</param>
    /// <returns>The mass that came loose, kg.</returns>
    public static float Blast(Godot.Vector3 point, float energy) => RuptureLoop.Instance == null ? 0f : RuptureBlast.At(UnityEngine.Vector3.From(point), energy);

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Godot.Engine.IsEditorHint()) return;
        if (Structure == null && OS.HasFeature("editor") && GetChildCount() > 0) BakeNow();
        if (Structure?.Read() is not { } baked) { GD.PushWarning($"{Name}: not baked yet, so it does not break. Select it and press Bake."); return; }
        RuptureLoop.Need(this);
        HideParts(this);
        var made = new GameObject(Name) { Node = this };
        Lead(made.transform);
        ProcessPhysicsPriority = RuptureLoop.BeforeItsStep;
        Loop.Hold();
        var live = made.AddComponent<BakedBuilding>();
        Component = live;
        HandOver();
        live.structure = baked;
        Loop.Release();
        Tell(live);
        Physics.SyncTransforms();
    }

    void Lead(Transform its)
    {
        stands = GlobalTransform;
        Place(its);
    }

    // The game moved the node: what stands of the building goes along. (Many a game adds it to the scene first and puts it in its place then.)
    void Lead() { if (Component && !GlobalTransform.IsEqualApprox(stands)) Lead(Component.transform); }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta) => Lead();

    // While a game is made, one that was forgotten is baked as it starts. (In an exported game it stands there and does not break: that takes too long there.)
    void BakeNow()
    {
        GD.Print($"{Name}: not baked, so it is baked now, every time the game starts. Select it and press Bake to have it once and for all.");
        try { BakeParts(); }
        catch (InvalidOperationException e) { GD.PushWarning(e.Message); }
    }

    /// <summary>Puts something where it stands.</summary>
    internal void Place(UnityEngine.Transform to)
    {
        var at = ObjectBody.InScene(this);
        to.SetPositionAndRotation(UnityEngine.Vector3.From(at.Origin), UnityEngine.Quaternion.From(at.Basis.GetRotationQuaternion()));
    }

    /// <summary>A stand-in of it that is never in play, for its loads to be worked out on. The caller takes it away again.</summary>
    /// <returns>It, or null when it is not baked.</returns>
    internal BakedBuilding Sample()
    {
        if (Structure?.Read() is not { } baked) return null;
        var made = new GameObject(Name);
        made.SetActive(false);
        var sample = made.AddComponent<BakedBuilding>();
        HandOver(sample);
        sample.structure = baked;
        return sample;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!Live || !(ShowLoads && Live.strain)) { loads?.Dispose(); loads = null; return; }
        sinceLoads += delta;
        if (loads != null && sinceLoads < LoadsEvery) return;
        sinceLoads = 0;
        loads ??= new LoadsView(this);
        loads.Show(Live);
    }

    // The parts it was baked from: the baked building is drawn, and met, in their place.
    static void HideParts(Node of)
    {
        foreach (var child in of.GetChildren())
        {
            if (Bake.BuildingParts.MarkOf(child) is { Ignore: true }) continue;
            if (child is CollisionObject3D body) { body.CollisionLayer = 0; body.CollisionMask = 0; }
            if (child is MeshInstance3D shown) { shown.Layers = 0; shown.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
            HideParts(child);
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        loads?.Dispose();
        loads = null;
        if (Component) UnityEngine.Object.Destroy(Component.gameObject);
        Component = null;
        RequestReady();     // (put in the scene again, it begins anew)
    }

    /// <summary>Pre-cuts the parts under it into <see cref="Structure"/>. The Bake button does this in the editor; a game can too, before the building enters the scene for play.</summary>
    /// <param name="progress">Told what is being cut and how far it is, 0 to 1. It returns true to stop. Null: nobody.</param>
    /// <returns>The baked building.</returns>
    public RuptureStructure BakeParts(Func<string, float, bool> progress)
    {
        Structure = Bake.BuildingBake.Of(this, progress, Structure);
        UpdateConfigurationWarnings();
        return Structure;
    }

    /// <summary>Pre-cuts the parts under it into <see cref="Structure"/>, without telling how far it is.</summary>
    /// <returns>The baked building.</returns>
    public RuptureStructure BakeParts() => BakeParts(null);
}
