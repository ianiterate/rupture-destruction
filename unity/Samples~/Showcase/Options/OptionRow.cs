using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>One option in the panel: its name, what changes it, and the way back once it was changed.</summary>
    public sealed class OptionRow : VisualElement
    {
        readonly VisualElement top;
        readonly Glyph back = new(false);
        readonly Action<object> show;

        /// <summary>Initializes a new instance of the <see cref="OptionRow"/> class.</summary>
        /// <param name="of">What it changes.</param>
        internal OptionRow(Option of)
        {
            Of = of;
            this.Named("option");
            top = this.Put(Lay.Box("option__top"));
            top.Put(Lay.Say(of.Title, "option__name"));
            top.Put(back);
            back.RegisterCallback<ClickEvent>(_ => of.Reset());
            show = of.Kind switch
            {
                OptionKind.Switch => Switch(),
                OptionKind.Number => Number(),
                OptionKind.Choice => Listed(),
                OptionKind.Matter => Matter(),
                OptionKind.Numbers => Several(),
                OptionKind.Colour => Colour(),
                _ => Word(),
            };
            RegisterCallback<PointerEnterEvent>(_ => Met?.Invoke(this, true));
            RegisterCallback<PointerLeaveEvent>(_ => Met?.Invoke(this, false));
            RegisterCallback<FocusInEvent>(_ => Met?.Invoke(this, true));
        }

        /// <summary>The mouse or the keyboard came to it, or left it.</summary>
        internal event Action<OptionRow, bool> Met;

        /// <summary>What it changes.</summary>
        internal Option Of { get; }

        /// <summary>Shows what the option is now.</summary>
        internal void Refresh()
        {
            show(Of.Value);
            back.Show(Of.IsMoved);
            EnableInClassList("option--moved", Of.IsMoved);
        }

        void Give(object value) => Of.Value = value;

        Action<object> Switch()
        {
            var flip = top.Put(new Flip());
            flip.Turned += on => Give(on);
            return v => flip.Stand((bool)v);
        }

        Action<object> Number()
        {
            var reach = Of.Reach;
            double start = Convert.ToDouble(Of.Start, CultureInfo.InvariantCulture);
            var field = top.Put(new NumberField(v => Of.Say(Of.Made(v))));
            var track = this.Put(new Track(reach.Least, Math.Max(reach.Most, start), reach.Step) { Mark = start });
            track.Moved += v => Give(Of.Made(v));
            field.Typed += v => Give(Of.Made(reach.Closed ? Math.Clamp(v, reach.Least, reach.Most) : Math.Max(v, reach.Least)));
            return v =>
            {
                double now = Convert.ToDouble(v, CultureInfo.InvariantCulture);
                // (Typed past its end, the slider grows with it.)
                if (now > track.Most) track.Most = now;
                if (!track.Held) track.Stand(now);
                field.Tell(now);
            };
        }

        Action<object> OneOf(string[] names, Func<object, int> find, Func<int, object> pick)
        {
            var list = top.Put(new DropdownField(names.ToList(), 0)).Named("list");
            list.RegisterValueChangedCallback(_ => Give(pick(list.index)));
            return v => list.SetValueWithoutNotify(names[Mathf.Max(0, find(v))]);
        }

        Action<object> Listed()
        {
            var all = Enum.GetValues(Of.Type).Cast<object>().Distinct().ToArray();
            return OneOf(all.Select(Of.Say).ToArray(), v => Array.IndexOf(all, v), i => all[i]);
        }

        // The five that come with Rupture, and the thing's own if it began with one.
        Action<object> Matter()
        {
            string began = Matters.NameOf(Of.Start);
            string[] names = Array.IndexOf(Matters.Names, began) < 0 ? Matters.Names.Append(began).ToArray() : Matters.Names;
            return OneOf(names, v => Array.IndexOf(names, Matters.NameOf(v)), i => i < Matters.Names.Length ? Matters.Named(names[i]) : Of.Start);
        }

        Action<object> Several()
        {
            int count = Numbers.Of(Of.Start).Length;
            var line = this.Put(Lay.Box("option__numbers"));
            var fields = new NumberField[count];
            for (int i = 0; i < count; i++)
            {
                int which = i;
                fields[i] = line.Put(new NumberField(Numbers.Read)).Named(count is 2 or 4 ? "field--half" : "field--third");
                fields[i].Typed += typed =>
                {
                    var all = Numbers.Of(Of.Value);
                    all[which] = (float)typed;
                    Give(Numbers.Join(all, Of.Start));
                };
            }

            return v =>
            {
                var all = Numbers.Of(v);
                for (int i = 0; i < count; i++) fields[i].Tell(all[i]);
            };
        }

        Action<object> Colour()
        {
            var field = top.Put(new ColourField(this));
            field.Mixed += colour => Give(colour);
            return v => field.Tell((Color)v);
        }

        Action<object> Word()
        {
            var field = top.Put(new TextField { isDelayed = true }).Named("field field--word");
            field.textEdition.placeholder = "none";
            field.RegisterValueChangedCallback(typed => Give(typed.newValue));
            return v => field.SetValueWithoutNotify((string)v ?? "");
        }
    }
}
