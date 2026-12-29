using System.IO;
using Rupture.Baked;

namespace Rupture;

/// <summary>Writes a baked building, but for its materials, in the order StructureReader reads it.</summary>
sealed class StructureWriter : PartWriter
{
    /// <summary>2: with decoration, and with the colours of a mesh's points. 3: with whether its glass carries anything. 4: with the storey and the room of each element. 5: with the smaller pieces that loose ones break into.</summary>
    internal const int Version = 5;

    StructureWriter(BinaryWriter w) : base(w) { }

    internal static byte[] Write(BakedStructure s) => Pack(w => new StructureWriter(w).All(s));

    void All(BakedStructure s)
    {
        W.Write(Version);
        Many(s.shapes, Shape); Many(s.elements, Element); Many(s.sections, Section); Many(s.links, Link);
        Box(s.bounds); W.Write(s.totalMass); W.Write(s.pieceCount);
        Many(s.decorations, Decoration);
        W.Write(s.glassCarriesNothing);
    }

    void Link(BakedLink l) { W.Write(l.a); W.Write(l.b); W.Write(l.area); V(l.point); V(l.normal); W.Write(l.strength); }

    void Piece(BakedPiece p)
    {
        W.Write(p.subMeshSurface); W.Write(p.subMeshInside); W.Write((int)p.hull); V(p.boxCentre); V(p.boxSize);
        W.Write(p.hullStart); W.Write(p.hullCount); V(p.centre); W.Write(p.volume); Box(p.bounds);
    }

    void Shape(BakedShape s)
    {
        Mesh(s.whole); Many(s.wholeMaterials, W.Write); Mesh(s.pieceMesh); Many(s.pieces, Piece); Many(s.links, Link); Many(s.hullPoints, V);
        W.Write(s.surface); W.Write(s.inside); W.Write(s.physical); Box(s.bounds); W.Write(s.volume);
        Many(s.smaller, Piece);
        if (s.smaller.Length > 0) { Many(s.firstSmaller, W.Write); Mesh(s.smallerMesh); }
    }

    void Element(BakedElement e)
    {
        W.Write(e.name); W.Write(e.shape);
        for (int i = 0; i < 16; i++) W.Write(e.toStructure[i]);
        W.Write(e.section); W.Write(e.firstPiece); W.Write(e.anchor); W.Write(e.mass); Box(e.bounds); W.Write(e.tag); W.Write(e.decoration); W.Write(e.storey); W.Write(e.room);
    }

    void Decoration(BakedDecoration d) { Mesh(d.mesh); Many(d.materials, W.Write); Many(d.partMaterials, W.Write); Many(d.firstPart, W.Write); }

    void Section(BakedSection s) { W.Write(s.name); Many(s.elements, W.Write); Mesh(s.mesh); Many(s.meshMaterials, W.Write); Box(s.bounds); }
}
