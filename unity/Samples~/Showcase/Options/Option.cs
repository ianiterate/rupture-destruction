using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>One option of a thing: its name, what it does, what it may be, and what it is now.</summary>
    sealed class Option
    {
        readonly FieldInfo[] path;

        /// <summary>Initializes a new instance of the <see cref="Option"/> class.</summary>
        /// <param name="on">What it belongs to.</param>
        /// <param name="path">The field that holds it, and before that those it lies in.</param>
        /// <param name="usual">What Rupture sets it to by itself.</param>
        internal Option(Subject on, FieldInfo[] path, object usual)
        {
            (On, this.path, Usual) = (on, path, usual);
            Name = string.Join(".", path.Select(one => one.Name));
            Starts = on.All.Select(Get).ToArray();
        }

        /// <summary>What it belongs to.</summary>
        internal Subject On { get; }

        /// <summary>Its name, as code has it.</summary>
        internal string Name { get; }

        /// <summary>What kind of value it has.</summary>
        internal Type Type => path[^1].FieldType;

        /// <summary>The heading it stands under.</summary>
        internal string Heading { get; set; }

        /// <summary>How it is changed.</summary>
        internal OptionKind Kind { get; set; }

        /// <summary>What it does, in a sentence or two.</summary>
        internal string Says { get; set; }

        /// <summary>What Rupture sets it to by itself.</summary>
        internal object Usual { get; }

        /// <summary>What the chapter began with, for each thing it is changed on.</summary>
        internal object[] Starts { get; }

        /// <summary>The same for the first of them.</summary>
        internal object Start => Starts[0];

        /// <summary>For a number: from where to where its slider goes, and in what steps.</summary>
        internal Reach Reach { get; set; }

        /// <summary>For a number: what it is counted in, such as s or kg; empty for none.</summary>
        internal string Unit { get; set; } = "";

        /// <summary>Whether it does something as the other options are now.</summary>
        internal bool Does { get; set; }

        /// <summary>Its name, as people read it.</summary>
        internal string Title => Read(path[^1].Name);

        /// <summary>What it is now.</summary>
        internal object Value
        {
            get => Get(On.Of);
            set => Change(value);
        }

        object Get(object of)
        {
            foreach (var one in path) of = one.GetValue(of);
            return of;
        }

        void Set(object of, object value)
        {
            for (int i = 0; i + 1 < path.Length; i++) of = path[i].GetValue(of);
            path[^1].SetValue(of, value);
        }

        void Change(object value)
        {
            if (On.All.All(one => Same(value, Get(one)))) return;
            Give(value);
            On.Tell(this);
        }

        /// <summary>Whether it is not as the chapter began.</summary>
        internal bool IsMoved
        {
            get
            {
                for (int i = 0; i < Starts.Length && i < On.All.Count; i++) if (!Same(Get(On.All[i]), Starts[i])) return true;
                return false;
            }
        }

        /// <summary>Whether it is not what Rupture sets it to by itself.</summary>
        internal bool IsOwn => !Same(Value, Usual);

        /// <summary>What it is now on each of the things.</summary>
        internal object[] Each() => On.All.Select(Get).ToArray();

        /// <summary>Sets it, and says so to nobody.</summary>
        /// <param name="value">What to.</param>
        internal void Give(object value) { foreach (var one in On.All) Set(one, value); }

        /// <summary>The same with a value for each thing.</summary>
        internal void Give(object[] values) { for (int i = 0; i < values.Length && i < On.All.Count; i++) Set(On.All[i], values[i]); }

        /// <summary>Sets it on something else to what it is now.</summary>
        /// <param name="to">That, of the same kind.</param>
        internal void CopyTo(object to) => Set(to, Value);

        /// <summary>Puts it back to what the chapter began with.</summary>
        internal void Reset()
        {
            Give(Starts);
            On.Tell(this);
        }

        static bool Same(object a, object b)
        {
            if (a is float x && b is float y) return Math.Abs(x - y) <= 1e-6f * Math.Max(1f, Math.Abs(x));
            return a is UnityEngine.Object || b is UnityEngine.Object ? (a as UnityEngine.Object) == (b as UnityEngine.Object) : Equals(a, b);
        }

        /// <summary>A number of it as the field holds it.</summary>
        internal object Made(double v) => Type == typeof(int) ? (int)Math.Round(v) : (object)(float)v;

        /// <summary>A value of it, as people read it.</summary>
        /// <param name="value">The value.</param>
        internal string Say(object value) => Kind switch
        {
            OptionKind.Switch => (bool)value ? "on" : "off",
            OptionKind.Number => Numbers.Read(Convert.ToDouble(value, CultureInfo.InvariantCulture), Unit),
            OptionKind.Choice => Read(value.ToString()),
            OptionKind.Matter => Matters.NameOf(value),
            OptionKind.Numbers => string.Join(", ", Array.ConvertAll(Numbers.Of(value), v => Numbers.Read(v))),
            OptionKind.Colour => "#" + ColorUtility.ToHtmlStringRGB((Color)value),
            _ => value is string { Length: > 0 } text ? text : "none",
        };

        /// <summary>A name as people read it: "ringFocus" is "Ring focus".</summary>
        internal static string Read(string name)
        {
            var words = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                bool begins = i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]);
                if (begins) words.Append(' ');
                words.Append(i == 0 ? char.ToUpperInvariant(name[i]) : char.ToLowerInvariant(name[i]));
            }

            return words.ToString();
        }
    }
}
