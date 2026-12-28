using System.IO;

namespace Rupture;

/// <summary>Writes the pieces an object was cut into, in the order <see cref="PiecesReader"/> reads them.</summary>
sealed class PiecesWriter : PartWriter
{
    internal const int Version = 1;

    PiecesWriter(BinaryWriter w) : base(w) { }

    internal static byte[] Write(BakedPieces pieces) => Pack(w => new PiecesWriter(w).All(pieces));

    void All(BakedPieces p)
    {
        W.Write(Version);
        W.Write(p.fingerprint);
        V(p.scale); W.Write(p.sourceVertices); Box(p.sourceBounds);
        Many(p.meshes, Mesh); Many(p.hulls, Mesh); Many(p.slots, W.Write); Many(p.volumes, W.Write);
        Many(p.neighbourStart, W.Write); Many(p.neighbours, W.Write);
        Many(p.layerStart, W.Write); Many(p.layers, W.Write); Many(p.ownVertices, W.Write);
    }
}
