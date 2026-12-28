using System;
using System.Collections.Generic;
using System.Linq;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What stands in one bay of the hall, and what is to be tried there. A chapter builds in its own space: -Z faces the aisle.</summary>
    public abstract class Chapter : MonoBehaviour
    {
        readonly List<Subject> subjects = new();
        readonly List<Deed> deeds = new();

        /// <summary>How the camera looks at it first.</summary>
        internal virtual View View => new(new Vector3(0f, 2f, 0f), -24f, 6f, 15f);

        /// <summary>The tools at hand, by name; the first is the one taken up.</summary>
        internal abstract IReadOnlyList<string> Tools { get; }

        /// <summary>The things whose options are in the panel.</summary>
        internal IReadOnlyList<Subject> Subjects => subjects;

        /// <summary>The buildings in it.</summary>
        internal IEnumerable<BakedBuilding> Buildings => GetComponentsInChildren<BakedBuilding>();

        /// <summary>What it does at the press of a button.</summary>
        internal IReadOnlyList<Deed> Deeds => deeds;

        /// <summary>A line on what is going on in it; empty for none.</summary>
        internal virtual string Status => "";

        /// <summary>What its colours mean; null when it has none.</summary>
        internal virtual Legend Legend => null;

        /// <summary>Whether the recording is at hand in it, as a line to draw along.</summary>
        internal virtual bool ShowsReplay => false;

        /// <summary>Whoever walks in it and sees it with their own eyes; null: the camera circles it.</summary>
        internal virtual Walker Walker => null;

        /// <summary>What the whole demo has: dust, rubble, marks, the recorder.</summary>
        internal Common Common { get; private set; }

        /// <summary>Puts everything there. The chapter is in the scene, in its bay.</summary>
        /// <param name="common">What it shares with the others.</param>
        internal void Stand(Common common)
        {
            Common = common;
            Build();
            foreach (var one in GetComponentsInChildren<DentableObject>(true)) one.Dented += (_, at) => Common.Sounds.Dent(at);
        }

        /// <summary>Puts everything there.</summary>
        private protected abstract void Build();

        /// <summary>Someone comes to it.</summary>
        internal virtual void Enter() { }

        /// <summary>Someone leaves it: what still runs stops.</summary>
        internal virtual void Leave() { }

        /// <summary>Everything as it was, options aside. What Rupture can restore itself is whole again already.</summary>
        internal virtual void Restore()
        {
            foreach (var one in GetComponentsInChildren<Loose>()) one.Home();
            foreach (var one in GetComponentsInChildren<Explosion>()) one.Clear();
        }

        /// <summary>Has a thing's options in the panel.</summary>
        /// <param name="title">What it is called there.</param>
        /// <param name="of">Its component.</param>
        /// <param name="first">The options the chapter is about.</param>
        private protected void Offer(string title, object of, params string[] first) => Offer(title, new[] { of }, first);

        /// <summary>The same for several alike, that are set as one.</summary>
        private protected void Offer(string title, IReadOnlyList<object> all, params string[] first) => subjects.Add(new Subject(title, all, first));

        /// <summary>The same for a part of things that break: what they are made of, what holds them.</summary>
        /// <param name="title">What it is called there.</param>
        /// <param name="of">The things.</param>
        /// <param name="part">Finds it in one of them.</param>
        /// <param name="first">The options the chapter is about.</param>
        private protected void Offer(string title, Recut of, Func<BreakableObject, object> part, params string[] first) => subjects.Add(of.With(title, part, first));

        /// <summary>Has a button.</summary>
        /// <param name="name">What it says.</param>
        /// <param name="what">What it does.</param>
        private protected void Does(string name, Action what) => deeds.Add(new Deed(name, () =>
        {
            Common.Stir();
            what();
        }));

        /// <summary>Changes options of a thing as the panel does, where they are then seen changed.</summary>
        /// <param name="of">Its component.</param>
        /// <param name="to">The options and what to.</param>
        private protected void Set(object of, params (string Name, object Value)[] to)
        {
            var subject = subjects.First(one => ReferenceEquals(one.Of, of));
            foreach (var (name, value) in to) subject.Named(name).Value = value;
        }

        /// <summary>Puts things there that break, and has their options in the panel, one for all of them.</summary>
        /// <param name="title">What they are called there.</param>
        /// <param name="made">Makes one, by its place in the list.</param>
        /// <param name="at">Where they stand.</param>
        /// <param name="first">The options the chapter is about.</param>
        private protected Recut Breaks(string title, Func<int, BreakableObject> made, IReadOnlyList<Vector3> at, params string[] first) => BreaksOn(transform, title, made, at, first);

        /// <summary>The same for a single thing.</summary>
        private protected Recut Breaks(string title, Func<BreakableObject> made, Vector3 at, params string[] first) => Breaks(title, _ => made(), new[] { at }, first);

        /// <summary>The same on something that is turned.</summary>
        /// <param name="on">That.</param>
        /// <param name="title">What they are called in the panel.</param>
        /// <param name="made">Makes one, by its place in the list.</param>
        /// <param name="at">Where they stand on it.</param>
        /// <param name="first">The options the chapter is about.</param>
        private protected Recut BreaksOn(Transform on, string title, Func<int, BreakableObject> made, IReadOnlyList<Vector3> at, params string[] first)
        {
            var all = Made.Of<Recut>(on, title);
            all.Stand(title, at, made, first);
            subjects.Add(all.Subject);
            return all;
        }

        /// <summary>Puts up one of the buildings that are baked for the showcase.</summary>
        /// <param name="name">Its name.</param>
        /// <param name="at">Where its foot goes.</param>
        private protected BakedBuilding Raise(string name, Vector3 at) => Frames.Raise(transform, name, at);

        /// <summary>Takes a box out of a building: what was in it is gone, and what it carried comes down.</summary>
        /// <param name="of">The building.</param>
        /// <param name="at">The middle of the box, in its space.</param>
        /// <param name="size">m.</param>
        private protected static void TakeOut(BakedBuilding of, Vector3 at, Vector3 size) => of.RemoveBox(of.transform.TransformPoint(at), of.transform.rotation, size / 2f);
    }
}
