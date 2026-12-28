// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Something that fields break part by part, each when its turn comes.</summary>
    interface IBreaksInTurn
    {
        /// <summary>Its place among its like, for two parts that are as far off.</summary>
        int Place { get; }

        /// <summary>How many parts come loose when one of its own breaks. 0: it is gone already, or will not break any more.</summary>
        /// <param name="part">Its own number for it.</param>
        int LoosenedBy(int part);

        /// <summary>The turn of some of its parts has come.</summary>
        /// <param name="parts">Its own numbers for them.</param>
        void Break(List<int> parts);
    }

    /// <summary>
    /// What fields have damaged enough to break, over the whole scene: it goes the nearest to the field's middle first, and no
    /// more in one physics step than <see cref="FieldShare"/> allows. So a large field reads as a wave and costs no frame.
    /// </summary>
    static class FieldBreaks
    {
        readonly struct Waiting
        {
            internal readonly IBreaksInTurn of;
            internal readonly int part;
            readonly float way;
            readonly long came;

            internal Waiting(IBreaksInTurn of, int part, float way, long came) => (this.of, this.part, this.way, this.came) = (of, part, way, came);

            internal bool GoesBefore(in Waiting other)
            {
                int byWay = way.CompareTo(other.way);
                if (byWay != 0) return byWay < 0;
                if (of.Place != other.of.Place) return of.Place < other.of.Place;
                return came < other.came;
            }
        }

        // The next to go is the first, and each goes before the two at twice its place.
        static readonly List<Waiting> waiting = new();
        static readonly List<(IBreaksInTurn of, List<int> parts)> going = new();
        static long all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            waiting.Clear();
            going.Clear();
            all = 0;
        }

        /// <summary>How many wait (for the tests).</summary>
        internal static int Count => waiting.Count;

        /// <summary>A part is to break when its turn comes.</summary>
        /// <param name="of">What it is of.</param>
        /// <param name="part">Its number there.</param>
        /// <param name="way">How far from the field's middle it is, m.</param>
        internal static void Add(IBreaksInTurn of, int part, float way)
        {
            waiting.Add(new Waiting(of, part, way, all++));
            for (int i = waiting.Count - 1; i > 0 && waiting[i].GoesBefore(waiting[(i - 1) / 2]); i = (i - 1) / 2) Swap(i, (i - 1) / 2);
        }

        /// <summary>None of its parts are to break any more.</summary>
        /// <param name="of">What they are of.</param>
        internal static void Drop(IBreaksInTurn of)
        {
            if (waiting.RemoveAll(w => w.of == of) > 0) waiting.Sort((a, b) => a.GoesBefore(b) ? -1 : b.GoesBefore(a) ? 1 : 0);
        }

        /// <summary>One physics step: breaks those whose turn it is.</summary>
        internal static void Step()
        {
            if (waiting.Count == 0 || RuptureRecorder.AnyPlaying) return;
            using var perf = RupturePerf.Measure("Field.Break");
            while (waiting.Count > 0)
            {
                var next = waiting[0];
                int parts = next.of.LoosenedBy(next.part);
                if (parts > 0 && !FieldShare.Take(parts)) break;
                TakeFirst();
                if (parts > 0) PutWithItsOwn(next);
            }

            foreach (var (of, parts) in going) of.Break(parts);
            going.Clear();
        }

        static void PutWithItsOwn(in Waiting next)
        {
            foreach (var (of, parts) in going)
                if (of == next.of) { parts.Add(next.part); return; }
            going.Add((next.of, new List<int> { next.part }));
        }

        static void TakeFirst()
        {
            int last = waiting.Count - 1;
            waiting[0] = waiting[last];
            waiting.RemoveAt(last);
            for (int i = 0; ;)
            {
                int first = i;
                for (int below = i * 2 + 1; below <= i * 2 + 2 && below < last; below++) if (waiting[below].GoesBefore(waiting[first])) first = below;
                if (first == i) return;
                Swap(i, first);
                i = first;
            }
        }

        static void Swap(int a, int b) => (waiting[a], waiting[b]) = (waiting[b], waiting[a]);
    }
}
