using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>
    /// Every option of what stands in the chapter, live: those the chapter is about on top, the rest under the headings of the Inspector.
    /// It can be searched, each option says what it does, and what was set can be copied as code.
    /// </summary>
    public sealed class OptionsPanel : VisualElement
    {
        const string Here = "In this chapter";
        const long Copied = 1400;       // ms

        readonly List<OptionRow> rows = new();
        readonly List<OptionGroup> groups = new();
        readonly HashSet<string> closed = new();
        readonly Label title, about, none;
        readonly TextField search;
        readonly VisualElement tabs;
        readonly ScrollView list;
        readonly Button copy, reset;
        readonly OptionCard card = new();
        Subject now;
        IReadOnlyList<Subject> all = Array.Empty<Subject>();

        /// <summary>Initializes a new instance of the <see cref="OptionsPanel"/> class.</summary>
        internal OptionsPanel()
        {
            this.Named("pane options");
            title = this.Put(Lay.Say("", "heavy options__title"));
            about = this.Put(Lay.Say("", "options__about"));
            tabs = this.Put(Lay.Box("options__tabs"));
            search = this.Put(new TextField()).Named("field field--search");
            search.textEdition.placeholder = "Search an option";
            search.RegisterValueChangedCallback(_ => Sift());
            search.RegisterCallback<KeyDownEvent>(down => { if (down.keyCode is KeyCode.Escape or KeyCode.Return) search.Blur(); }, TrickleDown.TrickleDown);
            none = this.Put(Lay.Say("No option of that name.", "options__none"));
            list = this.Put(new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 40f }).Named("options__list");
            var foot = this.Put(Lay.Box("options__foot"));
            copy = foot.Put(Lay.Press("Copy as code", Copy, "heavy press press--first options__copy"));
            reset = foot.Put(Lay.Press("Reset", Reset, "heavy press options__reset"));
            this.Put(card);
        }

        /// <summary>Whose options it shows now.</summary>
        internal Subject Now => now;

        /// <summary>Shows the options of a chapter's things, the first one first.</summary>
        /// <param name="subjects">Those things.</param>
        internal void Serve(IReadOnlyList<Subject> subjects)
        {
            all = subjects;
            tabs.Clear();
            tabs.Show(subjects.Count > 1);
            foreach (var one in subjects) tabs.Put(Lay.Press(one.Title, () => Turn(one), "press options__tab"));
            search.SetValueWithoutNotify("");
            Turn(subjects.Count > 0 ? subjects[0] : null);
        }

        void Turn(Subject to)
        {
            if (now != null) now.Changed -= Follow;
            now = to;
            this.Show(to != null);
            card.Leave();
            list.Clear();
            rows.Clear();
            groups.Clear();
            if (to == null) return;
            to.Changed += Follow;
            title.text = to.Title.ToUpperInvariant();
            for (int i = 0; i < all.Count && i < tabs.childCount; i++) tabs[i].EnableInClassList("press--here", all[i] == to);
            var first = to.First.Select(to.Named).Where(one => one != null).ToList();
            if (first.Count > 0) Group(Here, first);
            foreach (var group in to.Options.Except(first).GroupBy(one => one.Heading)) Group(group.Key, group);
            list.scrollOffset = Vector2.zero;
            Refresh();
        }

        void Group(string name, IEnumerable<Option> options)
        {
            string key = $"{now.Title}/{name}";
            // (Next to what the chapter is about, the rest waits closed.)
            if (name != Here && now.First.Count > 0) closed.Add(key);
            var made = new OptionGroup(name, key);
            made.Folded += () =>
            {
                if (!closed.Remove(key)) closed.Add(key);
                Sift();
            };
            list.Add(made);
            foreach (var one in options)
            {
                var row = new OptionRow(one);
                row.Met += Meet;
                made.Take(row);
                rows.Add(row);
            }

            groups.Add(made);
        }

        void Meet(OptionRow row, bool came)
        {
            if (came) card.Tell(row);
            else card.Leave();
        }

        void Follow(Option changed) => Refresh();

        /// <summary>Shows everything as it is now.</summary>
        internal void Refresh()
        {
            foreach (var row in rows) row.Refresh();
            int moved = now.Moved;
            about.text = moved == 0 ? $"{now.Options.Count} options, live" : $"{now.Options.Count} options, {moved} changed";
            reset.SetEnabled(moved > 0);
            Sift();
        }

        // Which rows are shown: those that do something now, under an open heading or with what is searched in their name or words.
        void Sift()
        {
            string sought = search.value.Trim();
            bool any = false;
            foreach (var group in groups) any |= group.Sift(row => row.Of.Does && (sought.Length == 0 || Has(row.Of, sought)), sought.Length > 0 || !closed.Contains(group.Key));
            none.Show(!any);
        }

        static bool Has(Option one, string sought) => one.Title.Contains(sought, StringComparison.OrdinalIgnoreCase) || one.Name.Contains(sought, StringComparison.OrdinalIgnoreCase)
            || (sought.Length > 3 && one.Says.Contains(sought, StringComparison.OrdinalIgnoreCase));

        void Copy()
        {
            GUIUtility.systemCopyBuffer = string.Join("\n", all.Select(OptionCode.Of));
            copy.text = "Copied";
            copy.schedule.Execute(() => copy.text = "Copy as code").StartingIn(Copied);
        }

        void Reset()
        {
            now.Reset();
            Refresh();
        }

        /// <summary>Turns to another of the chapter's things, for a film.</summary>
        /// <param name="which">Its place, from 0.</param>
        internal void Turn(int which) => Turn(all[which]);

        /// <summary>Types a word in the search, for a film.</summary>
        internal void Search(string word) => search.value = word;

        /// <summary>Points at an option, for a film.</summary>
        internal void Point(string name) { if (rows.Find(row => row.Of.Name == name) is { } row) card.Tell(row); }
    }
}
