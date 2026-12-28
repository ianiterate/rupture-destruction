using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>A few buttons in a row, of which one is chosen.</summary>
    public sealed class PickRow : VisualElement
    {
        readonly List<Button> buttons = new();

        /// <summary>Initializes a new instance of the <see cref="PickRow"/> class.</summary>
        /// <param name="names">What there is to choose from.</param>
        internal PickRow(params string[] names)
        {
            this.Named("picks");
            for (int i = 0; i < names.Length; i++)
            {
                int which = i;
                var made = Lay.Press(names[i], () => Pick(which), "press picks__one");
                made.focusable = true;
                buttons.Add(this.Put(made));
            }
        }

        /// <summary>Another was chosen.</summary>
        internal event Action<int> Picked;

        /// <summary>Shows which one it is.</summary>
        /// <param name="which">Its place.</param>
        internal void Mark(int which) { for (int i = 0; i < buttons.Count; i++) buttons[i].EnableInClassList("press--here", i == which); }

        void Pick(int which)
        {
            Mark(which);
            Picked?.Invoke(which);
        }
    }
}
