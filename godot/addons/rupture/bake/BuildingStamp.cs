using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Godot;

namespace Rupture.Bake;

/// <summary>
/// What a building would be baked from, as a short text: another once a part, its place, its looks, what it is made of or a setting of the bake is
/// another, and the same from one session to the next. By it a bake that is out of date is known.
/// </summary>
sealed class BuildingStamp
{
    readonly StringBuilder text = new();
    readonly Dictionary<Resource, string> known = new();

    /// <summary>That of a building as it is now.</summary>
    internal static string Of(RuptureBuilding building)
    {
        var stamp = new BuildingStamp();
        stamp.Say(building.PieceMass, building.MaxPieces, building.SectionHeight, building.ContactGap, building.GroundHeight);
        // (Not said when it is 0: what was baked before there was such a setting is still up to date.)
        if (building.GlassPieces > 0) stamp.Say(building.GlassPieces);
        if (BuildingBake.RubbleBreaks(building)) stamp.text.Append("rubble breaks");
        stamp.text.Append(stamp.Named(building.Matter)).Append(stamp.Named(building.Inside));
        stamp.Below(building);
        foreach (var (box, place) in RuptureFoundationBox.Round(building))
        {
            stamp.Place(place);
            stamp.Say(box.Extent.X, box.Extent.Y, box.Extent.Z);
        }

        return UnityEngine.Hash128.Compute(stamp.text.ToString());
    }

    void Below(Node under)
    {
        foreach (var child in under.GetChildren())
        {
            if (child is RuptureBuilding || child is Node3D { Visible: false } || BuildingParts.MarkOf(child) is { Ignore: true }) continue;
            text.Append('(');
            if (child is Node3D placed) Place(placed.Transform);
            if (child is MeshInstance3D { Mesh: not null } part) Part(part);
            if (child is RuptureElement mark) { text.Append(Named(mark.Matter)).Append(Named(mark.Inside)); Say(mark.Foundation ? 1f : 0f, (float)mark.Cut, mark.Pieces); }
            if (child is RuptureDecoration worn) Say(worn.WholeBelow);
            Below(child);
            text.Append(')');
        }
    }

    void Part(MeshInstance3D part)
    {
        text.Append(Named(part.Mesh));
        for (int i = 0; i < part.Mesh.GetSurfaceCount(); i++) text.Append(Named(part.GetActiveMaterial(i)));
    }

    // (To a tenth of a millimetre: what an undo puts back is not the very same number.)
    void Place(Transform3D at)
    {
        foreach (var v in new[] { at.Basis.X, at.Basis.Y, at.Basis.Z, at.Origin }) Say(v.X, v.Y, v.Z);
    }

    void Say(params float[] numbers)
    {
        foreach (float n in numbers) text.Append((System.MathF.Round(n * 1e4f) + 0f).ToString("0", CultureInfo.InvariantCulture)).Append(' ');
    }

    // A file by its name, a mesh made in the scene by its own settings or its size. (Numbers of this session tell nothing in the next.)
    string Named(Resource one)
    {
        if (one == null) return "-;";
        if (known.TryGetValue(one, out string name)) return name;
        if (one is RuptureMatter matter) name = Settings(matter);
        else if (one.ResourcePath.Length > 0 && !one.ResourcePath.Contains("::", System.StringComparison.Ordinal)) name = one.ResourcePath;
        else if (one is PrimitiveMesh) name = Settings(one);
        else if (one is Mesh mesh) name = Shape(mesh);
        else name = one.ResourceName;
        return known[one] = name + ";";
    }

    static string Settings(Resource one)
    {
        var all = new StringBuilder(one.GetClass());
        foreach (var setting in one.GetPropertyList())
        {
            string name = setting["name"].AsString();
            if (!((PropertyUsageFlags)setting["usage"].AsInt32()).HasFlag(PropertyUsageFlags.Storage) || name.StartsWith("resource_", System.StringComparison.Ordinal)) continue;
            var value = one.Get(name);
            if (value.VariantType != Variant.Type.Object) all.Append(',').Append(name).Append('=').Append(GD.VarToStr(value));
        }

        return all.ToString();
    }

    static string Shape(Mesh mesh)
    {
        var all = new StringBuilder(mesh.GetAabb().ToString());
        if (mesh is ArrayMesh made) for (int i = 0; i < made.GetSurfaceCount(); i++) all.Append(',').Append(made.SurfaceGetArrayLen(i)).Append('/').Append(made.SurfaceGetArrayIndexLen(i));
        return all.ToString();
    }
}
