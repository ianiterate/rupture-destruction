using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>Below: the tools of the chapter, and over them how the one in hand is used and what the chapter can do by itself.</summary>
    public sealed class ToolBar : VisualElement
    {
        readonly VisualElement deeds, bar;
        readonly Label hint;
        readonly List<Button> buttons = new();

        /// <summary>Initializes a new instance of the <see cref="ToolBar"/> class.</summary>
        internal ToolBar()
        {
            pickingMode = PickingMode.Ignore;
            this.Named("tools");
            deeds = this.Put(Lay.Box("tools__deeds"));
            hint = this.Put(Lay.Say("", "tools__hint"));
            bar = this.Put(Lay.Pane("pane tools__bar"));
        }

        /// <summary>A tool was chosen.</summary>
        internal event Action<int> Chosen;

        /// <summary>Shows a chapter's tools and deeds.</summary>
        /// <param name="box">The tools.</param>
        /// <param name="chapter">The chapter.</param>
        internal void Serve(Toolbox box, Chapter chapter)
        {
            bar.Clear();
            deeds.Clear();
            buttons.Clear();
            for (int i = 0; i < box.Hand.Count; i++) buttons.Add(bar.Put(Tool(i, box.Hand[i].Title)));
            foreach (var deed in chapter.Deeds) deeds.Put(Lay.Press(deed.Name, deed.Do, "press press--over"));
            deeds.Show(chapter.Deeds.Count > 0);
            bar.Show(box.Hand.Count > 0);
            Mark(box);
        }

        Button Tool(int which, string title)
        {
            var made = Lay.Press("", () => Chosen?.Invoke(which), "tool");
            made.Put(Lay.Say($"{(which + 1) % 10}", "heavy tool__key"));
            made.Put(Lay.Say(title, "heavy tool__name"));
            return made;
        }

        /// <summary>Shows which one is in hand.</summary>
        /// <param name="box">The tools.</param>
        internal void Mark(Toolbox box)
        {
            for (int i = 0; i < buttons.Count; i++) buttons[i].EnableInClassList("tool--here", box.Hand[i] == box.Now);
        }

        /// <summary>Says how the one in hand is used.</summary>
        internal void Tell(string how) => hint.text = how;
    }
}
