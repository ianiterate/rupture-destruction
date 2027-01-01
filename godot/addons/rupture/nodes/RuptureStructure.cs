using Godot;
using Rupture.Baked;

namespace Rupture;

/// <summary>A building that has been pre-cut: what Bake makes, and what a RuptureBuilding plays. Save it as .res: as text it is several times the size.</summary>
[Tool]
[GlobalClass]
public partial class RuptureStructure : Resource
{
    BakedStructure read;

    /// <summary>Initializes a new instance of the <see cref="RuptureStructure"/> class.</summary>
    public RuptureStructure() => Kept.Add(this);

    /// <summary>What it is drawn with.</summary>
    [Export] public Material[] Materials { get; set; } = System.Array.Empty<Material>();

    /// <summary>What it is made of.</summary>
    [Export] public RuptureMatter[] Matter { get; set; } = System.Array.Empty<RuptureMatter>();

    /// <summary>In a line: how many elements and pieces, what it weighs, how large it is.</summary>
    [Export(PropertyHint.MultilineText)] public string Summary { get; set; } = "";

    /// <summary>Its pieces, their hulls and what holds what, packed.</summary>
    [Export] public byte[] Data { get; set; } = System.Array.Empty<byte>();

    /// <summary>What it was baked from, as a short text: by it one that is out of date is known.</summary>
    [Export] public string Stamp { get; set; } = "";

    /// <summary>The building, unpacked the first time it is asked for. Buildings that share this resource share it.</summary>
    /// <returns>It, or null if there is nothing in it.</returns>
    public BakedStructure Read()
    {
        if (read || Data.Length == 0) return read;
        read = StructureReader.Read(Data);
        read.name = ResourcePath.GetFile().GetBaseName();
        read.materials = System.Array.ConvertAll(Materials, m => UnityEngine.Material.Of(m ?? UsualLooks.Plain));
        read.physical = System.Array.ConvertAll(Matter, m => (m ?? RuptureMatter.Concrete).Named());
        return read;
    }

    /// <summary>Takes in a fresh bake.</summary>
    internal void Fill(BakedStructure baked, RuptureMatter[] matter, string summary, string stamp)
    {
        read = null;
        Materials = System.Array.ConvertAll(baked.materials, m => m.look);
        Matter = matter;
        Summary = summary;
        Stamp = stamp;
        Data = StructureWriter.Write(baked);
        EmitChanged();
    }

    /// <inheritdoc />
    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        // (Megabytes: kept, not shown.)
        if (property["name"].AsStringName() == PropertyName.Data || property["name"].AsStringName() == PropertyName.Stamp) property["usage"] = (int)PropertyUsageFlags.Storage;
        if (property["name"].AsStringName() == PropertyName.Summary) property["usage"] = (int)(PropertyUsageFlags.Default | PropertyUsageFlags.ReadOnly);
    }
}
