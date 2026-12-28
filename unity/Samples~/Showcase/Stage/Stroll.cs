using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The camera of the title: long slow drives through the hall, one after the other, with a blink between them.</summary>
    sealed class Stroll
    {
        const float Long = 13f, Blink = 0.7f;      // s

        static readonly (int bay, Vector3 from, Vector3 to, Vector3 at, Vector3 atLast)[] drives =
        {
            (6, new(13f, 2.2f, -21f), new(9f, 3.4f, -22.5f), new(-8f, 4.8f, 0f), new(-7f, 4.6f, 0f)),
            (0, new(9.5f, 1.9f, -10f), new(4.5f, 2.3f, -11.5f), new(-5f, 2.2f, 0f), new(-6f, 2.2f, 0f)),
            (10, new(-12f, 2.4f, -21f), new(-15f, 5f, -24f), new(-7f, 7f, 0f), new(-7f, 6.4f, 0f)),
            (2, new(-8f, 2.2f, -10.5f), new(-4f, 2.6f, -11.5f), new(-1.5f, 2.6f, 0f), new(0f, 2.6f, 0f)),
            (12, new(-13f, 1.7f, -18f), new(-10f, 2.6f, -21f), new(-5f, 5.4f, 0f), new(-5f, 5.6f, 0f)),
        };

        float clock;
        int now;

        /// <summary>The bay it drives through.</summary>
        internal int Bay => drives[now].bay;

        /// <summary>How much of the picture is seen: it is dark between two drives.</summary>
        internal float Seen => Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, Mathf.Min(clock, Long - clock) / Blink));

        /// <summary>Goes on.</summary>
        /// <param name="time">So long, s.</param>
        /// <returns>Whether another drive begins.</returns>
        internal bool Go(float time)
        {
            clock += time;
            if (clock < Long) return false;
            clock = 0f;
            now = (now + 1) % drives.Length;
            return true;
        }

        /// <summary>Where the camera is.</summary>
        internal Pose Eye
        {
            get
            {
                var (bay, from, to, at, atLast) = drives[now];
                float share = clock / Long;
                var place = Hall.Of(bay);
                Vector3 here = place.At(Vector3.Lerp(from, to, share)), there = place.At(Vector3.Lerp(at, atLast, share));
                return new Pose(here, Quaternion.LookRotation(there - here));
            }
        }
    }
}
