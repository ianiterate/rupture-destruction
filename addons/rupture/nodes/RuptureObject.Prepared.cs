using Godot;
using Rupture.Editor;

namespace Rupture;

// What an object is given ready-made, instead of being cut as the scene starts: pieces that were cut beforehand, or broken versions
// of it that somebody made; and where the bricks of a wall are.
public partial class RuptureObject
{
    /// <summary>Its pieces, cut beforehand: then nothing is cut when the scene starts. Save Cut makes it. It has to be saved again when its mesh, its size or how it is cut changes. Empty: it is cut in play.</summary>
    [ExportGroup("Ready-made")]
    [Export] public RuptureCut SavedCut { get; set; }

    /// <summary>It breaks into one of these scenes instead of being cut, picked at random: a broken version made by hand or in another program. Each mesh in one is a piece, and it stands where this node does.</summary>
    [Export] public Godot.Collections.Array<PackedScene> BrokenVersions { get; set; } = new();

    /// <summary>For the Bricks pattern: where the mortar of the wall is. Empty: a plain bond.</summary>
    [Export] public RuptureBricks Bricks { get; set; }

    /// <summary>Cuts it now and keeps the pieces in <see cref="SavedCut"/>, so that nothing is cut in play. Save that as a .res file, or it is kept in the scene.</summary>
    /// <returns>How many pieces; 0 if it cannot be cut.</returns>
    public int SaveCut()
    {
        if (Sample() is not { } sample) return 0;
        var cut = sample.Cutting.CutToSave();
        int pieces = cut?.arrays.Count ?? 0;
        if (pieces > 0)
        {
            SavedCut ??= new RuptureCut();
            SavedCut.Fill(PiecesPacker.Pack(sample, cut, StampOf(sample)));
        }

        UnityEngine.Object.DestroyImmediate(sample.gameObject);
        return pieces;
    }

    /// <summary>Whether its saved cut is that of the object as it is now. It has none: true.</summary>
    /// <returns>False: save it again.</returns>
    public bool IsCutUpToDate()
    {
        if (SavedCut?.Read() is not { } saved || Sample() is not { } sample) return true;
        bool same = saved.fingerprint == StampOf(sample);
        UnityEngine.Object.DestroyImmediate(sample.gameObject);
        return same;
    }

    // (Godot's meshes have no name that lasts: their shape says which it is.)
    static string StampOf(BreakableObject sample) => CutFingerprint.Of(sample, _ => "");

    void GiveReadyMade(BreakableObject live, ObjectBody body)
    {
        live.baked = SavedCut?.Read();
        live.bricks = Bricks?.Layout();
        foreach (var scene in BrokenVersions)
        {
            if (BrokenScene.Of(scene, body.Frame) is { } version) live.brokenVersions.Add(version);
            else GD.PushWarning($"{Name}: one of its broken versions has no mesh in it, so it is left out.");
        }
    }
}
