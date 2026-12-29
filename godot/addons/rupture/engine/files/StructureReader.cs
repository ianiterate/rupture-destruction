using System.IO;
using Rupture.Baked;
using UnityEngine;

namespace Rupture;

/// <summary>Reads what <see cref="StructureWriter"/> wrote: a baked building's pieces, their hulls and what holds what. Its materials are kept beside it.</summary>
class StructureReader : PartReader
{
    int version = 1;

    protected StructureReader(BinaryReader r) : base(r) { }

    /// <summary>The building that is packed in some bytes.</summary>
    internal static BakedStructure Read(byte[] packed)
    {
        using var r = Unpack(packed);
        int version = r.ReadInt32();
        if (version is < 1 or > StructureWriter.Version) throw new InvalidDataException($"this building was baked by a later version of Rupture ({version}, not {StructureWriter.Version}): bake it again");
        var structure = new BakedStructure();
        new StructureReader(r) { version = version }.ReadParts(structure);
        return structure;
    }

    protected void ReadParts(BakedStructure s)
    {
        s.shapes = Many(Shape);
        s.elements = Many(Element);
        s.sections = Many(Section);
        s.links = Many(Link);
        s.bounds = Box();
        s.totalMass = F();
        s.pieceCount = I();
        if (version >= 2) s.decorations = Many(Decoration);
        if (version >= 3) s.glassCarriesNothing = Yes();
    }

    BakedLink Link() => new() { a = I(), b = I(), area = F(), point = V(), normal = V(), strength = F() };

    BakedPiece Piece() => new() { subMeshSurface = I(), subMeshInside = I(), hull = (HullKind)I(), boxCentre = V(), boxSize = V(), hullStart = I(), hullCount = I(), centre = V(), volume = F(), bounds = Box() };

    BakedShape Shape()
    {
        var s = new BakedShape { whole = Mesh(), wholeMaterials = Many(I), pieceMesh = Mesh(), pieces = Many(Piece), links = Many(Link), hullPoints = Many(V), surface = I(), inside = I(), physical = I(), bounds = Box(), volume = F() };
        if (version < 5) return s;
        s.smaller = Many(Piece);
        if (s.smaller.Length > 0) { s.firstSmaller = Many(I); s.smallerMesh = Mesh(); }
        return s;
    }

    BakedElement Element()
    {
        var e = new BakedElement { name = Text(), shape = I() };
        // (Column after column.)
        e.toStructure = new Matrix4x4 { m00 = F(), m10 = F(), m20 = F(), m30 = F(), m01 = F(), m11 = F(), m21 = F(), m31 = F(), m02 = F(), m12 = F(), m22 = F(), m32 = F(), m03 = F(), m13 = F(), m23 = F(), m33 = F() };
        e.section = I(); e.firstPiece = I(); e.anchor = Yes(); e.mass = F(); e.bounds = Box(); e.tag = I();
        if (version >= 2) e.decoration = I();
        if (version >= 4) { e.storey = I(); e.room = I(); }
        return e;
    }

    BakedDecoration Decoration() => new() { mesh = Mesh(), materials = Many(I), partMaterials = Many(I), firstPart = Many(I) };

    BakedSection Section() => new() { name = Text(), elements = Many(I), mesh = Mesh(), meshMaterials = Many(I), bounds = Box() };
}
