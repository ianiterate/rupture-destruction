using System;
using System.Collections.Generic;
using System.Linq;

namespace Rupture.Showcase
{
    /// <summary>One thing of a chapter whose options can be changed: a component of Rupture, by the name the chapter gives it; or several alike, that are changed together.</summary>
    sealed class Subject
    {
        const int MostMain = 4;

        readonly List<Option> options;
        IReadOnlyList<object> all;

        /// <summary>Initializes a new instance of the <see cref="Subject"/> class.</summary>
        /// <param name="title">What it is called on screen.</param>
        /// <param name="all">The component, or all of them.</param>
        /// <param name="first">The options the chapter is about, in the order they come first.</param>
        internal Subject(string title, IReadOnlyList<object> all, params string[] first)
        {
            (Title, this.all, First) = (title, all, first);
            options = OptionList.Of(this);
            Main = (First.Count > 0 ? First.Select(Named).Where(one => one != null) : options).Take(MostMain).ToList();
            Look();
        }

        /// <summary>An option was changed, by whoever plays or by a reset.</summary>
        internal event Action<Option> Changed;

        /// <summary>What it is called on screen.</summary>
        internal string Title { get; }

        /// <summary>The names of the options the chapter is about, those that change the most first.</summary>
        internal IReadOnlyList<string> First { get; }

        /// <summary>The few options that are seen at once: the first of those the chapter is about. Where it names none, the first there are.</summary>
        internal IReadOnlyList<Option> Main { get; }

        /// <summary>Everything about it that can be changed.</summary>
        internal IReadOnlyList<Option> Options => options;

        /// <summary>The component; the first where there are more.</summary>
        internal object Of => all[0];

        /// <summary>All of them.</summary>
        internal IReadOnlyList<object> All => all;

        /// <summary>The chapter makes them again: the new ones are given what was set on the old.</summary>
        /// <param name="now">They.</param>
        internal void MadeAgain(IReadOnlyList<object> now)
        {
            var set = options.Where(one => one.IsMoved).Select(one => (one, one.Each())).ToList();
            all = now;
            foreach (var (one, was) in set) one.Give(was);
            Look();
        }

        /// <summary>How many options are not as the chapter began.</summary>
        internal int Moved => options.Count(one => one.IsMoved);

        /// <summary>One of its options.</summary>
        /// <param name="name">Its name, as code has it.</param>
        internal Option Named(string name) => options.Find(one => one.Name == name);

        /// <summary>Sets something else as it is now.</summary>
        /// <param name="to">That, of the same kind, and new.</param>
        internal void CopyTo(object to) { foreach (var one in options.Where(one => one.IsOwn)) one.CopyTo(to); }

        /// <summary>Puts all of them back to how the chapter began.</summary>
        internal void Reset() { foreach (var one in options.Where(one => one.IsMoved).ToList()) one.Reset(); }

        /// <summary>An option was given another value.</summary>
        internal void Tell(Option one)
        {
            Look();
            Changed?.Invoke(one);
        }

        // Which options do something now: another setting can switch one on.
        void Look() { foreach (var one in options) one.Does = OptionRules.Does(Of, one.Name); }
    }
}
