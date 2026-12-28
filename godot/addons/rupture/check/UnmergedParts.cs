using System.Collections.Generic;
using Godot;
using Rupture.Baked;

namespace Rupture;

/// <summary>
/// What of a baked building is drawn piece by piece although Merge Draws is on, how much of it, and why. Counted as it is
/// drawn: its parts while they are whole, and their pieces once they broke.
/// </summary>
sealed class UnmergedParts
{
    // What a material asks for that cannot be merged. (In the order that is said first where a piece has several.)
    enum Fault { None, OwnShader, SeeThrough }

    readonly BakedStructure structure;
    readonly (int parts, int pieces)[] why = new (int, int)[3];
    int parts, pieces;

    UnmergedParts(BakedStructure structure) => this.structure = structure;

    /// <summary>Looks through a building.</summary>
    /// <param name="structure">Its bake.</param>
    /// <returns>What of it cannot be merged.</returns>
    internal static UnmergedParts Of(BakedStructure structure)
    {
        var found = new UnmergedParts(structure);
        foreach (var element in structure.elements)
        {
            var shape = structure.shapes[element.shape];
            var worn = element.decoration > 0 ? structure.decorations[element.decoration - 1] : null;
            found.why[(int)found.First(shape.wholeMaterials, worn?.materials)].parts++;
            found.parts++;
            for (int k = 0; k < shape.pieces.Length; k++)
            {
                var piece = shape.pieces[k];
                var own = new[] { piece.subMeshSurface >= 0 ? shape.surface : -1, piece.subMeshInside >= 0 ? shape.inside : -1 };
                found.why[(int)found.First(own, worn?.partMaterials[worn.firstPart[k]..worn.firstPart[k + 1]])].pieces++;
                found.pieces++;
            }
        }

        return found;
    }

    /// <summary>What is to be mended, in one line, or null: nothing. (What is see-through is not: that is as it should be.)</summary>
    internal string ToMend => Has(Fault.OwnShader) ? $"{HowMany(Fault.OwnShader)} drawn one by one although Merge Draws is on: {Reason(Fault.OwnShader)}" : null;

    /// <summary>How much of it is merged, how much is not and why, in a few lines.</summary>
    /// <returns>The lines.</returns>
    internal string Describe()
    {
        var lines = new List<string>();
        foreach (var fault in new[] { Fault.OwnShader, Fault.SeeThrough }) if (Has(fault)) lines.Add($"{HowMany(fault)} drawn one by one: {Reason(fault)}");
        return lines.Count == 0 ? $"All {pieces} pieces and {parts} parts can be merged." : string.Join("\n", lines);
    }

    static string Reason(Fault fault) => fault == Fault.OwnShader
        ? "their material is a shader of your own, and only standard materials are merged."
        : "their material is see-through, and what is see-through is sorted by how far away it is. This is as it should be.";

    bool Has(Fault fault) => why[(int)fault] != (0, 0);

    string HowMany(Fault fault)
    {
        var (whole, broken) = why[(int)fault];
        string some = $"{broken} of its {pieces} pieces", all = $"{whole} of its {parts} parts";
        return whole == 0 ? $"{some} are" : broken == 0 ? $"{all} are, while whole," : $"{some} and, while whole, {all} are";
    }

    // The first thing that is wrong with any of these materials.
    Fault First(int[] one, int[] other)
    {
        var worst = Fault.None;
        foreach (int[] some in new[] { one, other })
            foreach (int m in some ?? [])
            {
                var fault = m < 0 ? Fault.None : Of(structure.materials[m]);
                if (worst == Fault.None || fault == Fault.OwnShader) worst = fault;
            }

        return worst;
    }

    static Fault Of(UnityEngine.Material material)
        => material == null || BuildingDraw.CanMerge(material) ? Fault.None : material.look is BaseMaterial3D ? Fault.SeeThrough : Fault.OwnShader;
}
