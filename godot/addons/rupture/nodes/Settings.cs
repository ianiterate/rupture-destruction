using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Shows the settings of one of Rupture's classes in Godot's inspector, under their own headings, with their own defaults and
/// ranges. They are read from the class, so a setting added there is here by itself.
/// </summary>
sealed class Settings
{
    static readonly Dictionary<Type, Settings> all = new();
    readonly List<Setting> shown = new();
    readonly Dictionary<string, Setting> named = new();
    readonly object usual;

    Settings(object usual, string[] without)
    {
        this.usual = usual;
        Take(usual.GetType(), null, "", without);
        foreach (var one in shown) named[one.Name] = one;
    }

    // One setting: a field of the class, or of a class of its own that it holds (within).
    readonly record struct Setting(string Name, string Heading, FieldInfo Field, FieldInfo Within)
    {
        object Holder(object of) => Within == null ? of : Within.GetValue(of);
        internal object From(object of) => Field.GetValue(Holder(of));
        internal void To(object of, object value) => Field.SetValue(Holder(of), value);
    }

    void Take(Type of, FieldInfo within, string heading, string[] without)
    {
        var fields = new List<FieldInfo>(of.GetFields(BindingFlags.Instance | BindingFlags.Public));
        // (The parts of a class are compiled in no order of their own: the headings keep theirs, by where they were written.)
        fields.Sort((a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
        var holding = new List<FieldInfo>();
        foreach (var f in fields)
        {
            if (f.GetCustomAttribute<HeaderAttribute>() is { } h) heading = h.header;
            if (f.GetCustomAttribute<HideInInspector>() != null || Array.IndexOf(without, f.Name) >= 0) continue;
            if (Shows(f.FieldType)) shown.Add(new Setting(NameOf(f.Name), heading, f, within));
            else if (within == null && f.FieldType.IsClass && f.FieldType.IsDefined(typeof(SerializableAttribute), false) && !f.FieldType.IsArray && f.FieldType != typeof(string)) holding.Add(f);
        }
        foreach (var f in holding) Take(f.FieldType, f, f.Name.Capitalize(), without);
    }

    /// <summary>What a setting is called in Godot: the field largeToSmall is large_to_small.</summary>
    /// <param name="field">The name of the field in the class.</param>
    internal static string NameOf(string field) => field.ToSnakeCase();

    static bool Shows(Type t) => t == typeof(float) || t == typeof(int) || t == typeof(bool) || t == typeof(UnityEngine.Vector3) || t == typeof(UnityEngine.Color) || t == typeof(Bounds) || t == typeof(UnityEngine.Rect) || t == typeof(LayerMask) || t == typeof(string) || t.IsEnum;

    internal static Settings Of(Type of, params string[] without)
    {
        if (!all.TryGetValue(of, out var settings)) all[of] = settings = new Settings(Activator.CreateInstance(of), without);
        return settings;
    }

    /// <summary>The same for a class whose defaults are not those here.</summary>
    /// <param name="usual">One of it with the defaults on it.</param>
    /// <param name="without">Names of settings that are not shown.</param>
    internal static Settings Like(object usual, params string[] without) => new(usual, without);

    /// <summary>Puts them under headings of our own, in that order; what is named nowhere comes last, under More.</summary>
    internal Settings Under((string heading, string[] names)[] headings)
    {
        var left = new List<Setting>(shown);
        shown.Clear();
        foreach (var (heading, names) in headings)
            foreach (string name in names)
            {
                int i = left.FindIndex(one => one.Field.Name == name);
                if (i < 0) continue;
                shown.Add(left[i] with { Heading = heading });
                left.RemoveAt(i);
            }
        foreach (var one in left) shown.Add(one with { Heading = "More" });
        return this;
    }

    /// <summary>All of them, as Godot asks for them. A scene keeps only those that were changed: the others follow Rupture's defaults.</summary>
    /// <param name="into">What they are added to.</param>
    /// <param name="from">What they are read from.</param>
    /// <param name="applies">Whether a setting does something now: its name in the class, and whether that is a class within. Those that do nothing are not shown.</param>
    internal void List(Godot.Collections.Array<Godot.Collections.Dictionary> into, object from, Func<string, bool, bool> applies)
    {
        string under = "";
        foreach (var setting in shown)
        {
            if (setting.Heading != under)
            {
                under = setting.Heading;
                into.Add(new() { ["name"] = under, ["type"] = (int)Variant.Type.Nil, ["usage"] = (int)PropertyUsageFlags.Group });
            }

            var kept = Equals(setting.From(from), setting.From(usual)) ? PropertyUsageFlags.None : PropertyUsageFlags.Storage;
            var seen = applies(setting.Field.Name, setting.Within != null) ? PropertyUsageFlags.Editor : PropertyUsageFlags.None;
            var (hint, says) = HintOf(setting.Field);
            into.Add(new()
            {
                ["name"] = setting.Name,
                ["type"] = (int)TypeOf(setting.Field.FieldType),
                ["usage"] = (int)(PropertyUsageFlags.ScriptVariable | seen | kept),
                ["hint"] = (int)hint,
                ["hint_string"] = says,
            });
        }
    }

    /// <summary>A number that is another once other settings do something than before.</summary>
    /// <param name="applies">As for <see cref="List"/>.</param>
    internal int Seen(Func<string, bool, bool> applies)
    {
        var sum = default(HashCode);
        foreach (var setting in shown) sum.Add(applies(setting.Field.Name, setting.Within != null));
        return sum.ToHashCode();
    }

    static Variant.Type TypeOf(Type t)
    {
        if (t == typeof(float)) return Variant.Type.Float;
        if (t == typeof(bool)) return Variant.Type.Bool;
        if (t == typeof(UnityEngine.Vector3)) return Variant.Type.Vector3;
        if (t == typeof(Bounds)) return Variant.Type.Aabb;
        if (t == typeof(UnityEngine.Rect)) return Variant.Type.Rect2;
        if (t == typeof(string)) return Variant.Type.String;
        return t == typeof(UnityEngine.Color) ? Variant.Type.Color : Variant.Type.Int;
    }

    // How the inspector lets it be set: a list of names, or a slider.
    static (PropertyHint hint, string says) HintOf(FieldInfo field)
    {
        if (field.FieldType.IsEnum)
        {
            var names = new List<string>();
            foreach (var v in Enum.GetValues(field.FieldType)) names.Add($"{v.ToString().Capitalize()}:{NumberOf(v)}");
            return (PropertyHint.Enum, string.Join(",", names));
        }

        if (field.FieldType == typeof(LayerMask)) return (PropertyHint.Layers3DPhysics, "");
        if (field.GetCustomAttribute<RangeAttribute>() is { } range) return (PropertyHint.Range, string.Create(CultureInfo.InvariantCulture, $"{range.min},{range.max},0.01"));
        if (field.GetCustomAttribute<MinAttribute>() is { } least) return (PropertyHint.Range, string.Create(CultureInfo.InvariantCulture, $"{least.min},1000,0.01,or_greater"));
        return (PropertyHint.None, "");
    }

    static int NumberOf(object choice) => Convert.ToInt32(choice, CultureInfo.InvariantCulture);

    /// <summary>What a setting does, in a sentence or two; null if there is none of that name.</summary>
    internal string Describe(string name) => named.TryGetValue(name, out var one) ? GodotWords.Of(one.Field.GetCustomAttribute<TooltipAttribute>()?.tooltip) : null;

    internal bool TryGet(object from, string name, out Variant value)
    {
        value = default;
        if (!named.TryGetValue(name, out var one)) return false;
        value = AsVariant(one.From(from));
        return true;
    }

    internal bool TryUsual(string name, out Variant value) => TryGet(usual, name, out value);

    internal bool TrySet(object to, string name, Variant value)
    {
        if (!named.TryGetValue(name, out var one)) return false;
        one.To(to, AsField(one.Field.FieldType, value));
        return true;
    }

    static object AsField(Type t, Variant value)
    {
        if (t == typeof(float)) return value.AsSingle();
        if (t == typeof(bool)) return value.AsBool();
        if (t == typeof(UnityEngine.Vector3)) return UnityEngine.Vector3.From(value.AsVector3());
        if (t == typeof(UnityEngine.Color)) { var c = value.AsColor(); return new UnityEngine.Color(c.R, c.G, c.B, c.A); }
        if (t == typeof(Bounds)) { var box = value.AsAabb(); return new Bounds(UnityEngine.Vector3.From(box.GetCenter()), UnityEngine.Vector3.From(box.Size)); }
        if (t == typeof(UnityEngine.Rect)) { var part = value.AsRect2(); return new UnityEngine.Rect(part.Position.X, part.Position.Y, part.Size.X, part.Size.Y); }
        if (t == typeof(LayerMask)) return (LayerMask)(int)value.AsUInt32();
        if (t == typeof(string)) return value.AsString();
        return t.IsEnum ? Enum.ToObject(t, value.AsInt32()) : value.AsInt32();
    }

    internal void Copy(object from, object to) { foreach (var one in shown) one.To(to, one.From(from)); }

    static Variant AsVariant(object v) => v switch
    {
        float x => x,
        bool b => b,
        int i => i,
        UnityEngine.Vector3 p => p.G,
        Bounds box => new Aabb(box.min.G, box.size.G),
        UnityEngine.Rect part => new Rect2(part.xMin, part.yMin, part.width, part.height),
        LayerMask layers => (uint)layers.value,
        string text => text,
        UnityEngine.Color c => new Godot.Color(c.r, c.g, c.b, c.a),
        _ => NumberOf(v),
    };
}
