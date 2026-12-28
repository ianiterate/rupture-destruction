using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>A number that can be typed. While nobody types it is written as people read it.</summary>
    public sealed class NumberField : TextField
    {
        readonly Func<double, string> says;
        double now;
        bool typing;

        /// <summary>Initializes a new instance of the <see cref="NumberField"/> class.</summary>
        /// <param name="says">How the number is written while nobody types.</param>
        internal NumberField(Func<double, string> says)
        {
            this.says = says;
            this.Named("field field--number");
            textSelection.selectAllOnFocus = textSelection.selectAllOnMouseUp = true;
            RegisterCallback<FocusInEvent>(_ => typing = true);
            RegisterCallback<FocusOutEvent>(_ => Take());
            RegisterCallback<KeyDownEvent>(Key, TrickleDown.TrickleDown);
        }

        /// <summary>A number was typed.</summary>
        internal event Action<double> Typed;

        /// <summary>Shows a number, unless one is being typed.</summary>
        internal void Tell(double number)
        {
            now = number;
            if (!typing) SetValueWithoutNotify(says(number));
        }

        void Key(KeyDownEvent down)
        {
            if (down.keyCode == KeyCode.Escape) SetValueWithoutNotify(says(now));
            if (down.keyCode is KeyCode.Escape or KeyCode.Return or KeyCode.KeypadEnter) Blur();
        }

        void Take()
        {
            typing = false;
            // (Left as it was shown, it is not rounded to what was shown.)
            if (value != says(now) && Numbers.Hear(value, out double typed)) Typed?.Invoke(typed);
            SetValueWithoutNotify(says(now));
        }
    }
}
