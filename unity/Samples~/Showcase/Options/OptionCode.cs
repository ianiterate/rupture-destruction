using System;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What was set in the panel, as lines to paste into a game.</summary>
    static class OptionCode
    {
        /// <summary>A line for each option that is not Rupture's own default.</summary>
        /// <param name="of">What they belong to.</param>
        internal static string Of(Subject of)
        {
            var own = of.Options.Where(one => one.IsOwn && one.Does).ToList();
            if (own.Count == 0) return $"// {of.Title}: everything as Rupture sets it by itself.\n";
            string name = new(of.Title.Where(char.IsLetterOrDigit).ToArray());
            name = char.ToLowerInvariant(name[0]) + name.Substring(1);
            var code = new StringBuilder($"// {of.Title} ({of.Of.GetType().Name}): what is not Rupture's default.\n");
            foreach (var one in own) code.Append(name).Append('.').Append(one.Name).Append(" = ").Append(Written(one)).Append(";\n");
            return code.ToString();
        }

        static string Written(Option one)
        {
            object v = one.Value;
            switch (one.Kind)
            {
                case OptionKind.Switch: return (bool)v ? "true" : "false";
                case OptionKind.Number: return v is int whole ? whole.ToString(CultureInfo.InvariantCulture) : Real((float)v);
                case OptionKind.Choice: return $"{v.GetType().Name}.{v}";
                case OptionKind.Matter: return Matters.NameOf(v) is var name && name == "Own" ? "ownMaterial" : $"{char.ToLowerInvariant(name[0])}{name.Substring(1)}";
                case OptionKind.Numbers: return Joined(v);
                case OptionKind.Colour: var c = (Color)v; return $"new Color({Real(c.r)}, {Real(c.g)}, {Real(c.b)}, {Real(c.a)})";
                default: return $"\"{((string)v).Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";
            }
        }

        static string Joined(object v)
        {
            var n = Array.ConvertAll(Numbers.Of(v), Real);
            return v is Bounds ? $"new Bounds(new Vector3({n[0]}, {n[1]}, {n[2]}), new Vector3({n[3]}, {n[4]}, {n[5]}))" : $"new {v.GetType().Name}({string.Join(", ", n)})";
        }

        static string Real(float v) => v.ToString("0.######", CultureInfo.InvariantCulture) + "f";
    }
}
