using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Rupture.Baked;
using G = Godot;

namespace Rupture.Demo;

/// <summary>A building that was baked in Unity and brought over to be measured (docs/measurements.md): its materials are in the file, their pictures beside it, and its settings at the end.</summary>
sealed class UnityTower : StructureReader
{
    readonly string folder;
    readonly Dictionary<string, float> settings;

    UnityTower(BinaryReader r, string folder) : base(r)
    {
        this.folder = folder;
        Structure.materials = Many(Look);
        Structure.physical = Many(Matter);
        ReadParts(Structure);
        settings = Fields();
    }

    /// <summary>What was baked.</summary>
    internal BakedStructure Structure { get; } = new();

    internal static UnityTower Open(string file)
    {
        using var r = new BinaryReader(File.OpenRead(file));
        return new UnityTower(r, Path.GetDirectoryName(file));
    }

    /// <summary>Gives a building the settings it had in Unity.</summary>
    internal void Set(BakedBuilding building) => Give(building, settings);

    static void Give(object to, Dictionary<string, float> values)
    {
        foreach (var (name, v) in values)
        {
            var f = to.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public);
            if (f == null) continue;
            object value = (int)v;
            if (f.FieldType == typeof(float)) value = v;
            else if (f.FieldType == typeof(bool)) value = (int)v != 0;
            else if (f.FieldType.IsEnum) value = Enum.ToObject(f.FieldType, (int)v);
            f.SetValue(to, value);
        }
    }

    Dictionary<string, float> Fields()
    {
        var all = new Dictionary<string, float>();
        for (int n = I(); n > 0; n--)
        {
            string name = Text();
            all[name] = F();
        }

        return all;
    }

    RuptureMaterial Matter()
    {
        var made = UnityEngine.ScriptableObject.CreateInstance<RuptureMaterial>();
        made.name = Text();
        Give(made, Fields());
        return made;
    }

    UnityEngine.Material Look()
    {
        string name = Text();
        var colour = new G.Color(F(), F(), F(), F());
        float smooth = F();
        int queue = I();
        var tiles = new G.Vector3(F(), F(), 1f);
        string map = Text(), bumps = Text();
        // (The colour was written as it is typed in, and Godot reads it the same way.)
        var look = new G.StandardMaterial3D { AlbedoColor = colour, Roughness = 1f - smooth, Uv1Scale = tiles };
        if (queue > 2500) { look.Transparency = G.BaseMaterial3D.TransparencyEnum.Alpha; look.Roughness = 0.05f; look.Metallic = 0.3f; }
        if (Picture(map) is { } colours) look.AlbedoTexture = colours;
        if (Picture(bumps) is { } normals) { look.NormalEnabled = true; look.NormalTexture = normals; }
        return new UnityEngine.Material(name, look);
    }

    G.ImageTexture Picture(string file)
    {
        if (file.Length == 0) return null;
        var image = G.Image.LoadFromFile(Path.Combine(folder, file));
        if (image is null) return null;
        image.GenerateMipmaps();
        return G.ImageTexture.CreateFromImage(image);
    }
}
