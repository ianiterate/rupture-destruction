using Godot;

namespace Rupture;

/// <summary>The pieces of a RuptureObject, cut beforehand: Save Cut makes it, and the object then has nothing to cut when its scene starts. Objects with the same mesh, size and settings can share one.</summary>
[Tool]
[GlobalClass]
public partial class RuptureCut : Resource
{
    BakedPieces read;

    /// <summary>Initializes a new instance of the <see cref="RuptureCut"/> class.</summary>
    public RuptureCut() => Kept.Add(this);

    /// <summary>In a line: how many pieces.</summary>
    [Export] public string Summary { get; set; } = "";

    /// <summary>The pieces, their hulls and which of them touch, packed.</summary>
    [Export] public byte[] Data { get; set; } = System.Array.Empty<byte>();

    /// <summary>The pieces, unpacked the first time they are asked for.</summary>
    /// <returns>They, or null if there are none.</returns>
    public BakedPieces Read()
    {
        if (read || Data.Length == 0) return read;
        read = PiecesReader.Read(Data);
        read.name = ResourcePath.GetFile().GetBaseName();
        return read;
    }

    /// <summary>Takes in a fresh cut.</summary>
    internal void Fill(BakedPieces pieces)
    {
        read = null;
        Data = PiecesWriter.Write(pieces);
        Summary = $"{pieces.Count} pieces";
        EmitChanged();
    }

    /// <inheritdoc />
    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        if (property["name"].AsStringName() == PropertyName.Data) property["usage"] = (int)PropertyUsageFlags.Storage;
        if (property["name"].AsStringName() == PropertyName.Summary) property["usage"] = (int)(PropertyUsageFlags.Default | PropertyUsageFlags.ReadOnly);
    }
}
