using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>The left side: the name of it all, the chapters, and what the one that is played shows.</summary>
    public sealed class ChapterList : VisualElement
    {
        readonly List<Button> rows = new();
        readonly Label says, status;
        readonly LegendBar scale = new();

        /// <summary>Initializes a new instance of the <see cref="ChapterList"/> class.</summary>
        internal ChapterList()
        {
            pickingMode = PickingMode.Ignore;
            this.Named("chapters");
            style.backgroundImage = Shades.Dark((0f, 0.9f), (0.3f, 0.8f), (0.6f, 0.45f), (1f, 0f));
            var top = this.Put(Lay.Box("chapters__top"));
            top.Put(new Wordmark(60f));
            top.Put(Lay.Press("Menu  Esc", () => Menu?.Invoke(), "press press--small chapters__menu"));
            for (int i = 0; i < Chapters.All.Count; i++) rows.Add(this.Put(Row(i)));
            says = this.Put(Lay.Say("", "chapters__says"));
            status = this.Put(Lay.Say("", "heavy chapters__status"));
            this.Put(scale);
        }

        /// <summary>The menu is asked for.</summary>
        internal event Action Menu;

        /// <summary>One was chosen.</summary>
        internal event Action<int> Chosen;

        Button Row(int which)
        {
            var row = Lay.Press("", () => Chosen?.Invoke(which), "chapter");
            row.Put(Lay.Say($"{which + 1:00}", "heavy chapter__number"));
            row.Put(Lay.Say(Chapters.All[which].Name, "chapter__name"));
            return row;
        }

        /// <summary>A chapter is played.</summary>
        /// <param name="which">Which.</param>
        /// <param name="legend">What the colours in it mean; null for none.</param>
        internal void Tell(int which, Legend legend)
        {
            for (int i = 0; i < rows.Count; i++) rows[i].EnableInClassList("chapter--here", i == which);
            (says.text, status.text) = (Chapters.All[which].Says, "");
            scale.Tell(legend);
        }

        /// <summary>What is going on in it.</summary>
        /// <param name="line">In a line.</param>
        internal void Tell(string line) => status.text = line;
    }
}
