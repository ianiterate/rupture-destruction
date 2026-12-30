using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>The options under one heading, which opens and closes them; or without one, always open.</summary>
    public sealed class OptionGroup : VisualElement
    {
        readonly Glyph fold = new(true);
        readonly List<OptionRow> rows = new();

        /// <summary>Initializes a new instance of the <see cref="OptionGroup"/> class.</summary>
        /// <param name="name">The heading; empty for none.</param>
        /// <param name="key">What it is remembered by.</param>
        internal OptionGroup(string name, string key)
        {
            Key = key;
            this.Named("group");
            if (name.Length == 0) return;
            var head = this.Put(Lay.Press("", () => Folded?.Invoke(), "group__head"));
            head.Put(Lay.Say(name.ToUpperInvariant(), "heavy group__name"));
            head.Put(fold);
        }

        /// <summary>Its heading was pressed.</summary>
        internal event Action Folded;

        /// <summary>What it is remembered by.</summary>
        internal string Key { get; }

        /// <summary>Takes an option in.</summary>
        internal void Take(OptionRow row) => rows.Add(this.Put(row));

        /// <summary>Shows those that fit.</summary>
        /// <param name="fits">Which.</param>
        /// <param name="open">Whether it is open. A closed one shows its heading alone.</param>
        /// <returns>Whether any fits.</returns>
        internal bool Sift(Predicate<OptionRow> fits, bool open)
        {
            bool some = false;
            foreach (var row in rows)
            {
                bool fit = fits(row);
                some |= fit;
                row.Show(fit && open);
            }

            this.Show(some);
            fold.Open = open;
            return some;
        }
    }
}
