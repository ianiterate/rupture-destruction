using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Editor;

namespace Rupture.Tests;

/// <content>What the parts of a building carry, before the game plays and in it.</content>
public partial class Suite
{
    // A frame that follows its loads, baked, and never in play.
    static RuptureBuilding Strained()
    {
        var frame = Frame();
        frame.Set("strain", true);
        frame.Set("uneven", 0f);
        if (frame.Structure == null) frame.BakeParts();
        return frame;
    }

    static int Element(Baked.BakedBuilding of, Func<string, bool> named)
    {
        var elements = of.structure.elements;
        for (int m = 0; m < elements.Length; m++) if (named(elements[m].name)) return m;
        throw new InvalidOperationException("there is no such part");
    }

    /// <summary>Whole, nothing is over its limit. Without a column those beside it carry more; without any nothing holds the rest up.</summary>
    [Test]
    public static void LoadsAreSeenBeforePlay()
    {
        var frame = Strained();
        var copy = frame.Sample();
        using var trial = new LoadTrial(copy, Array.Empty<int>());
        Check(trial.Over == 0 && trial.Worst is > 0.05f and < 1f, $"whole: {trial.Text()}");
        float whole = trial.Worst;
        int column = Element(copy, name => name.StartsWith("Column", StringComparison.Ordinal));
        var box = copy.structure.elements[column].bounds;
        int hit = trial.Under(new UnityEngine.Ray(box.center + new UnityEngine.Vector3(-20f, 0f, 0f), UnityEngine.Vector3.right));
        Check(hit >= 0 && copy.structure.elements[hit].name.StartsWith("Column", StringComparison.Ordinal), "a click on a column finds one");
        trial.Toggle(column);
        Check(trial.Gone.Count == 1 && trial.Worst > whole * 1.2f, $"without a column the others carry more: {whole} and {trial.Worst}");
        for (int m = 0; m < copy.structure.elements.Length; m++)
            if (m != column && copy.structure.elements[m].bounds.min.y < 0.1f) trial.Toggle(m);
        Check(trial.Falls.Count == copy.structure.elements.Length - trial.Gone.Count, $"without its foot all of it falls: {trial.Falls.Count}");
        var drawn = LoadsMesh.Of(trial);
        Check(drawn.GetSurfaceCount() == 2, "what is gone and what falls is outlined");
        trial.Whole();
        Check(Mathf.IsEqualApprox(trial.Worst, whole, 1e-4f), $"put back it carries what it did: {trial.Worst}");
        UnityEngine.Object.DestroyImmediate(copy.gameObject);
        frame.Free();
    }

    /// <summary>In play the colours lie over what stands, and go with the setting.</summary>
    [Test]
    public async Task LoadsAreShownInPlay()
    {
        Ground();
        var frame = Strained();
        frame.ShowLoads = true;
        Stand(frame);
        await Steps(30);
        MeshInstance3D Shown() => frame.GetChildren(true).OfType<MeshInstance3D>().FirstOrDefault(one => one.Name == "Loads" && !one.IsQueuedForDeletion());
        Check(Shown()?.Mesh != null, "it is there");
        var box = Shown().Mesh.GetAabb();
        var real = frame.Live.structure.bounds;
        Check((box.Size - real.size.G).Length() < 0.1f, $"over all of it: {box.Size}, {real.size.G}");
        frame.ShowLoads = false;
        await Steps(2);
        Check(Shown() == null, "and gone again");
    }

    /// <summary>The colours of a load: green, yellow, red.</summary>
    [Test]
    public static void LoadColoursAreGreenToRed()
    {
        var whole = LoadColour.Of(1f / 3f, 3f);
        var over = LoadColour.Of(1.2f, 3f);
        Check(whole.g > whole.r * 2f && over.r > over.g * 2f, "green for what it was made for, red over the limit");
    }

    /// <summary>For a look at its pieces in the editor an object is cut without being in play.</summary>
    [Test]
    public static void ObjectIsCutForALook()
    {
        var column = Column();
        int before = column.Look();
        var sample = column.Sample();
        var cut = sample.Cutting.CutToSave();
        Check(cut.arrays.Count > 10, $"pieces: {cut.arrays.Count}");
        float volume = 0f;
        foreach (var piece in cut.arrays) volume += piece.volume;
        const float Whole = 0.838f;     // m3: 24 sides, 0.3 m, 3 m tall
        Check(Mathf.Abs(volume - Whole) < Whole * 0.02f, $"they fill it: {volume} m3");
        UnityEngine.Object.DestroyImmediate(sample.gameObject);
        Check(column.Look() == before, "it looks the same");
        column.Set("pieces", 60);
        Check(column.Look() != before, "with another setting it does not");
        column.Free();
    }
}
