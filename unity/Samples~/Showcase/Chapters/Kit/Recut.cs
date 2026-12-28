using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// Things that are cut as they come. When an option is changed that says how they are cut, new ones stand in their place a moment later,
    /// with all that was set.
    /// </summary>
    public sealed class Recut : MonoBehaviour
    {
        const float Pause = 0.35f;    // s after the last change: a slider is drawn, not set once

        // (What of an object is read as it is cut; the rest it follows as it stands or falls.)
        static readonly HashSet<string> headings = new() { OptionGroups.HowItBreaks, OptionGroups.Surface, OptionGroups.Parts, OptionGroups.Clusters };
        static readonly HashSet<string> names = new()
        {
            nameof(BreakableObject.material), nameof(BreakableObject.holdTogether), nameof(BreakableObject.skinnedCut), nameof(BreakableObject.followBones), nameof(BreakableObject.againPieces), nameof(BreakableObject.againMinSize), nameof(BreakableObject.breakAgain),
        };

        readonly List<(Subject subject, Func<BreakableObject, object> part)> parts = new();
        IReadOnlyList<Vector3> places;
        Func<int, BreakableObject> make;
        float due;

        /// <summary>Their options.</summary>
        internal Subject Subject { get; private set; }

        /// <summary>They, as they are now.</summary>
        internal IEnumerable<BreakableObject> All => Subject.All.Cast<BreakableObject>();

        /// <summary>Puts them there.</summary>
        /// <param name="title">What they are called in the panel.</param>
        /// <param name="at">Where they stand.</param>
        /// <param name="made">Makes one, by its place in that list.</param>
        /// <param name="first">The options that come first.</param>
        internal void Stand(string title, IReadOnlyList<Vector3> at, Func<int, BreakableObject> made, params string[] first)
        {
            (places, make) = (at, made);
            var all = Fresh();
            Subject = new Subject(title, all, first);
            Subject.Changed += one => { if (headings.Contains(one.Heading) || names.Contains(one.Name)) Again(); };
            Begin(all);
        }

        // New ones in their places, not yet switched on: they are cut as they are.
        BreakableObject[] Fresh()
        {
            var all = new BreakableObject[places.Count];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = make(i);
                all[i].transform.SetParent(transform, false);
                all[i].transform.localPosition = places[i];
            }

            return all;
        }

        static void Begin(BreakableObject[] all)
        {
            foreach (var one in all)
            {
                one.gameObject.SetActive(true);
                if (one.TryGetComponent<Rigidbody>(out var body)) body.mass = one.Mass;
            }
        }

        void Again() => due = Time.unscaledTime + Pause;

        /// <summary>The options of something that is part of them: their material, what decorates them, what holds them. They come again whenever one is changed.</summary>
        /// <param name="title">What it is called in the panel.</param>
        /// <param name="part">Finds it in one of them.</param>
        /// <param name="first">The options that come first.</param>
        internal Subject With(string title, Func<BreakableObject, object> part, params string[] first)
        {
            var made = new Subject(title, Parts(All, part), first);
            made.Changed += _ => Again();
            parts.Add((made, part));
            return made;
        }

        // (Not each of them needs to have it, and several may share one.)
        static object[] Parts(IEnumerable<BreakableObject> of, Func<BreakableObject, object> part) => of.Select(part).Where(one => one != null).Distinct().ToArray();

        void Update()
        {
            if (due == 0f || Time.unscaledTime < due) return;
            due = 0f;
            var old = All.ToArray();
            var fresh = Fresh();
            Subject.MadeAgain(fresh);
            foreach (var (subject, part) in parts) subject.MadeAgain(Parts(fresh, part));
            foreach (var one in old)
            {
                // (Its pieces go with it, so that none lies where the new one comes to stand.)
                one.Restore();
                one.gameObject.SetActive(false);
                Destroy(one.gameObject);
            }

            Begin(fresh);
        }
    }
}
