#if TOOLS
using System;
using System.Collections.Generic;
using Godot;

namespace Rupture.EditorSide;

/// <summary>The pieces of an object, drawn in its place: whole, cracked or torn apart.</summary>
sealed class BrokenPreview : IDisposable
{
    const float Cracked = 0.25f;        // of the slider: up to here the cracks open, beyond it the pieces tear apart
    const float Open = 0.07f;           // how much smaller a piece is drawn then
    const float Apart = 1.2f, Turn = 50f;       // torn apart: how far, as a share of where it is, and how much it is turned, degrees

    static readonly Color stone = new(0.86f, 0.83f, 0.76f), cut = new(0.95f, 0.55f, 0.12f);

    readonly RuptureObject one;
    readonly HiddenParts hidden;
    readonly MeshInstance3D shown;
    readonly List<MeshSlicer.Part.Arrays> pieces = new();
    readonly Transform3D place;
    readonly UnityEngine.Vector3 middle;
    readonly int look;
    readonly LinksMesh links;
    MeshInstance3D linked;

    /// <summary>Initializes a new instance of the <see cref="BrokenPreview"/> class: cuts the object as it is set now.</summary>
    /// <param name="one">The object.</param>
    internal BrokenPreview(RuptureObject one)
    {
        this.one = one;
        look = one.Look();
        if (one.Sample() is { } sample)
        {
            // (The pieces are cut at their real size: placed without the object's scale.)
            place = new Transform3D(new Basis(sample.transform.rotation.G), sample.transform.position.G);
            if (sample.Cutting.CutToSave() is { } made)
            {
                pieces.AddRange(made.arrays);
                links = new LinksMesh(made, FixedOf(sample, made));
            }

            UnityEngine.Object.DestroyImmediate(sample.gameObject);
        }

        if (pieces.Count == 0) return;
        middle = Middle();
        hidden = new HiddenParts(one);
        shown = new MeshInstance3D { TopLevel = true, MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.9f } };
        // (Of no owner, so it is never saved with the scene.)
        one.AddChild(shown, false, Node.InternalMode.Back);
        shown.GlobalTransform = place;
    }

    /// <summary>How many there are; 0 if it cannot be cut.</summary>
    internal int Count => pieces.Count;

    /// <summary>Whether they are not those of the object as it is now.</summary>
    internal bool IsStale => look != one.Look();

    UnityEngine.Vector3 Middle()
    {
        var all = new UnityEngine.Bounds(pieces[0].Centre, UnityEngine.Vector3.zero);
        foreach (var piece in pieces) all.Encapsulate(piece.Centre);
        return all.center;
    }

    /// <summary>Shows them so far apart, 0 to 1.</summary>
    internal void Show(float share)
    {
        if (!GodotObject.IsInstanceValid(shown)) return;
        var mesh = new PaintedMesh();
        var dice = new Dice(7u);
        float size = 1f - Open * Math.Clamp(share / Cracked, 0f, 1f), apart = Math.Clamp((share - Cracked) / (1f - Cracked), 0f, 1f);
        for (int i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            var at = piece.Centre + (piece.Centre - middle) * (apart * Apart);
            var where = UnityEngine.Matrix4x4.TRS(at, UnityEngine.Quaternion.AngleAxis(apart * Turn, Spin(i)), UnityEngine.Vector3.one * size) * UnityEngine.Matrix4x4.Translate(-piece.Centre);
            float shade = 0.65f + 0.35f * ((dice.Bits() & 0xFFFF) / 65535f);
            mesh.Add(piece.vertices, piece.normals, piece.outer, where, stone * shade);
            mesh.Add(piece.vertices, piece.normals, piece.inner, where, cut * shade);
        }

        shown.Mesh = mesh.Made();
    }

    // Those inside a foundation box, or with none, those at its base.
    bool[] FixedOf(BreakableObject sample, CutPieces cut)
    {
        var boxes = RuptureFoundationBox.Round(one);
        var toNode = one.GlobalTransform.AffineInverse() * place;
        var held = cut.arrays.ConvertAll(piece => boxes.Exists(b => b.Box.Contains(b.Place * (toNode * piece.Centre.G)))).ToArray();
        return Array.IndexOf(held, true) >= 0 ? held : sample.Footing.Anchors(held.Length, i => cut.arrays[i].vertices, i => cut.arrays[i].Centre);
    }

    /// <summary>Shows which pieces touch and which are fixed, or no longer.</summary>
    internal void ShowLinks(bool on)
    {
        if (!GodotObject.IsInstanceValid(shown)) return;
        if (linked == null && on)
        {
            linked = links.Made();
            shown.AddChild(linked, false, Node.InternalMode.Back);
        }

        if (linked != null) linked.Visible = on;
    }

    // A fixed tumbling axis for each piece, so the torn-apart view holds still.
    static UnityEngine.Vector3 Spin(int i)
    {
        const float GoldenAngle = 2.399963f, GoldenShare = 0.618034f;
        float a = i * GoldenAngle, z = i * GoldenShare % 1f * 2f - 1f, r = MathF.Sqrt(1f - z * z);
        return new UnityEngine.Vector3(r * MathF.Cos(a), z, r * MathF.Sin(a));
    }

    /// <summary>The object is seen again as it is.</summary>
    public void Dispose()
    {
        hidden?.Dispose();
        if (GodotObject.IsInstanceValid(shown)) shown.QueueFree();
    }
}
#endif
