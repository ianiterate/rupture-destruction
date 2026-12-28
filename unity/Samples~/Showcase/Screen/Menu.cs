using System;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>The menu: go on, the choices, all keys, and the way out.</summary>
    public sealed class Menu : Cover
    {
        static readonly (string key, string does)[] keys =
        {
            ("Left button", "Use the tool"), ("Right button", "Turn the view"), ("Wheel", "Nearer and farther"), ("W A S D", "Move the view, or drive"), ("1 to 0", "Take up a tool"),
            ("E", "Turn the saw, another shape to carve"), ("Q", "Slow motion"), ("Space", "Stop time"), ("T", "Rewind"), ("R", "Put everything back"),
            ("F", "The view as it was"), ("H", "Hide all of this, for a picture"), ("Page Up, Page Down", "Another chapter"), ("Esc", "This menu"),
        };

        readonly ChoicesPanel choices = new();
        readonly Button on, title;

        /// <summary>Initializes a new instance of the <see cref="Menu"/> class.</summary>
        internal Menu()
        {
            this.Named("menu");
            var pane = this.Put(Lay.Pane("pane menu__pane"));
            var left = pane.Put(Lay.Box("menu__left"));
            left.Put(new Wordmark(76f));
            left.Put(choices);
            var row = left.Put(Lay.Box("menu__buttons"));
            on = row.Put(Large("Go on", () => Closed?.Invoke(), true));
            title = row.Put(Large("To the title", () => Title?.Invoke()));
            row.Put(Large("Quit", () => Left?.Invoke()));
            var right = pane.Put(Lay.Box("menu__keys"));
            foreach (var (key, does) in keys)
            {
                var line = right.Put(Lay.Box("menu__line"));
                line.Put(Lay.Say(key, "heavy menu__key"));
                line.Put(Lay.Say(does, "menu__does"));
            }
        }

        /// <summary>It is closed.</summary>
        internal event Action Closed;

        /// <summary>Back to the title.</summary>
        internal event Action Title;

        /// <summary>That was all.</summary>
        internal event Action Left;

        /// <summary>Opens it.</summary>
        /// <param name="now">How the choices stand.</param>
        /// <param name="atTitle">Over the title, which there is no way back to then.</param>
        internal void Tell(Choices now, bool atTitle)
        {
            choices.Tell(now);
            title.Show(!atTitle);
            on.text = atTitle ? "Done" : "Go on";
            Open = true;
            schedule.Execute(on.Focus);
        }
    }
}
