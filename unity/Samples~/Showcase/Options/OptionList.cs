using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Reads what can be changed about a component from the component itself, so an option that is added to Rupture is in the panel by itself.</summary>
    static class OptionList
    {
        const BindingFlags Open = BindingFlags.Public | BindingFlags.Instance;

        // What is much of something that is usually nothing, or that says nothing of how much there can be.
        static readonly Dictionary<string, double> much = new()
        {
            ["seed"] = 100, ["crackWidth"] = 0.1, ["dropSmallerThan"] = 0.5, ["cellSize"] = 1, ["clusters"] = 20, ["snapAbove"] = 50, ["range"] = 10, ["heaviest"] = 5000, ["load"] = 5000, ["maxLoosePieces"] = 1000, ["rubbleMass"] = 1000,
        };

        static readonly Dictionary<Type, object> usuals = new();

        /// <summary>All options of a thing, in the order of the Inspector.</summary>
        /// <param name="on">What they are to belong to.</param>
        internal static List<Option> Of(Subject on)
        {
            var of = on.Of.GetType();
            var all = new List<(int place, Option option)>();
            string own = "";
            foreach (var field in Fields(of))
            {
                if (field.GetCustomAttribute<HeaderAttribute>() is { } header) own = header.header;
                var (heading, place) = OptionGroups.Of(of, field.Name, own);
                foreach (var one in Read(on, new[] { field }, Usual(of)))
                {
                    one.Heading = one.Name.Contains('.') && of != typeof(BreakableObject) ? Option.Read(field.Name) : heading;
                    all.Add((place, one));
                }
            }

            return all.OrderBy(one => one.place).Select(one => one.option).ToList();      // (which keeps the order of equals)
        }

        // (Those of what a class is made of come before its own, as in the Inspector.)
        static IEnumerable<FieldInfo> Fields(Type of) => of.GetFields(Open).Where(one => !one.IsInitOnly && !one.IsDefined(typeof(HideInInspector)) && !one.IsDefined(typeof(NonSerializedAttribute))).OrderBy(one => Depth(one.DeclaringType));

        static int Depth(Type of) => of == null ? 0 : 1 + Depth(of.BaseType);

        static IEnumerable<Option> Read(Subject on, FieldInfo[] path, object usual)
        {
            var field = path[^1];
            object normal = field.GetValue(usual);
            // (A class of settings within the component, such as the pattern: each of its own.)
            if (field.FieldType == typeof(FractureStyle) || field.FieldType == typeof(BlastOptions)) return Fields(field.FieldType).SelectMany(one => Read(on, path.Append(one).ToArray(), normal));
            if (KindOf(field.FieldType) is not { } kind || field.GetCustomAttribute<TooltipAttribute>() is not { } says) return Array.Empty<Option>();
            var made = new Option(on, path, normal) { Kind = kind, Says = says.tooltip };
            if (kind == OptionKind.Number) Measure(made, field);
            return new[] { made };
        }

        static void Measure(Option of, FieldInfo field)
        {
            of.Unit = OptionWords.UnitIn(of.Says);
            double usual = much.TryGetValue(field.Name, out double most) ? most / 4.0 : Math.Max(Number(of.Usual), Number(of.Start));
            bool whole = field.FieldType == typeof(int);
            if (field.GetCustomAttribute<RangeAttribute>() is { } range) of.Reach = new Reach(range.min, range.max, whole ? 1.0 : 0.01, true);
            else of.Reach = Reach.Open(field.GetCustomAttribute<MinAttribute>()?.min ?? 0.0, usual, of.Unit, whole);
        }

        static double Number(object of) => Math.Abs(Convert.ToDouble(of, CultureInfo.InvariantCulture));

        static OptionKind? KindOf(Type of)
        {
            if (of == typeof(bool)) return OptionKind.Switch;
            if (of == typeof(int) || of == typeof(float)) return OptionKind.Number;
            if (of.IsEnum) return OptionKind.Choice;
            if (of == typeof(Vector2) || of == typeof(Vector3) || of == typeof(Rect) || of == typeof(Bounds)) return OptionKind.Numbers;
            if (of == typeof(Color)) return OptionKind.Colour;
            if (of == typeof(string)) return OptionKind.Text;
            return of == typeof(RuptureMaterial) ? OptionKind.Matter : null;       // (meshes, layers and baked files are chosen in the editor)
        }

        // A new one, as it is when it is added in the editor.
        static object Usual(Type of)
        {
            if (usuals.TryGetValue(of, out object made) && !(made is UnityEngine.Object gone && !gone)) return made;
            if (typeof(ScriptableObject).IsAssignableFrom(of)) made = Hidden(ScriptableObject.CreateInstance(of));
            else if (typeof(Component).IsAssignableFrom(of))
            {
                // (It is never switched on, so it does nothing.)
                var place = Hidden(new GameObject("Usual"));
                place.SetActive(false);
                made = place.AddComponent(of);
            }
            else made = Activator.CreateInstance(of, true);
            return usuals[of] = made;
        }

        static T Hidden<T>(T one)
            where T : UnityEngine.Object
        {
            one.hideFlags = HideFlags.HideAndDontSave;
            return one;
        }

        /// <summary>Forgets what an earlier run made.</summary>
        internal static void Begin() => usuals.Clear();
    }
}
