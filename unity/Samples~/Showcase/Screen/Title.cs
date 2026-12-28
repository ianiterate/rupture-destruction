using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>The title, over the hall that is being furnished.</summary>
    public sealed class Title : Cover
    {
        readonly Button enter;
        readonly VisualElement line, filled;
        readonly Label doing;
        float share, shown, there = 1f;

        /// <summary>Initializes a new instance of the <see cref="Title"/> class.</summary>
        internal Title()
        {
            var shade = this.Put(Lay.Box("title__shade"));
            shade.style.backgroundImage = Shades.Dark((0f, 0.94f), (0.45f, 0.72f), (1f, 0f));
            var lines = this.Put(Lay.Box("title__lines"));
            lines.Put(new Wordmark(236f));
            lines.Put(Lay.Say("Destruction for Unity", "heavy title__what"));
            lines.Put(Lay.Say("Thirteen bays and a shooting range. Break everything in them,\nand change every option while it falls.", "title__says"));
            var row = lines.Put(Lay.Box("title__buttons"));
            enter = row.Put(Large("Opening the hall", () => Entered?.Invoke(), true));
            row.Put(Large("Settings", () => Menu?.Invoke()));
            if (!Choices.Browser) row.Put(Large("Quit", () => Left?.Invoke()));
            line = lines.Put(Lay.Box("title__line"));
            filled = line.Put(Lay.Box("title__filled"));
            doing = lines.Put(Lay.Say("", "title__doing"));
            enter.SetEnabled(false);
        }

        /// <summary>The hall is to be entered.</summary>
        internal event Action Entered;

        /// <summary>The menu is to be opened.</summary>
        internal event Action Menu;

        /// <summary>That was all.</summary>
        internal event Action Left;

        /// <summary>Whether the hall can be entered.</summary>
        internal bool IsReady => share >= 1f;

        /// <summary>Shows how far the hall is furnished.</summary>
        /// <param name="how">0 to 1.</param>
        /// <param name="what">What is being done.</param>
        internal void Tell(float how, string what)
        {
            if (IsReady) return;
            (share, doing.text) = (how, what);
            if (!IsReady) return;
            enter.text = "Open the hall";
            enter.SetEnabled(true);
            if (Open) enter.Focus();
        }

        /// <summary>It is gone back to.</summary>
        internal void Again()
        {
            Open = true;
            if (IsReady) schedule.Execute(enter.Focus);
        }

        /// <inheritdoc />
        internal override void Tick(float time)
        {
            base.Tick(time);
            shown = Mathf.MoveTowards(shown, share, time * 1.4f);
            filled.style.width = Length.Percent(shown * 100f);
            // (Once it is full it has nothing more to say.)
            there = Mathf.MoveTowards(there, shown >= 1f ? 0f : 1f, time * 1.5f);
            line.style.opacity = doing.style.opacity = there;
        }
    }
}
