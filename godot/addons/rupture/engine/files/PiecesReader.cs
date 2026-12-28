using System.IO;

namespace Rupture;

/// <summary>Reads what <see cref="PiecesWriter"/> wrote: the pieces an object was cut into, and which of them touch.</summary>
sealed class PiecesReader : PartReader
{
    PiecesReader(BinaryReader r) : base(r) { }

    /// <summary>The pieces that are packed in some bytes.</summary>
    internal static BakedPieces Read(byte[] packed)
    {
        using var r = Unpack(packed);
        return new PiecesReader(r).All();
    }

    BakedPieces All()
    {
        int version = I();
        if (version != PiecesWriter.Version) throw new InvalidDataException($"this cut was saved by a later version of Rupture ({version}, not {PiecesWriter.Version}): save it again");
        return new BakedPieces
        {
            fingerprint = Text(), scale = V(), sourceVertices = I(), sourceBounds = Box(), meshes = Many(Mesh), hulls = Many(Mesh), slots = Many(I), volumes = Many(F),
            neighbourStart = Many(I), neighbours = Many(I), layerStart = Many(I), layers = Many(I), ownVertices = Many(I),
        };
    }
}
