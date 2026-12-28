// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // What the Editor asks a field that is not playing: what it would have done by some time after it began.
    public partial class RuptureField
    {
        /// <summary>Whether every effect it has is off.</summary>
        internal bool DoesNothing => !Moves && !hold && !HurtsParts && load <= 0f && shake <= 0f;

        /// <summary>Whether it does something to buildings that only counts when their loads are followed part by part (see <see cref="Baked.BakedBuilding.strain"/>).</summary>
        internal bool AsksForLoads => load > 0f || shake > 0f;

        /// <summary>How long its wave takes to pass a place, s. Without end: it stays, or it is no wave.</summary>
        internal float Passes => waveSpeed > 0f && waveLength > 0f ? waveLength / waveSpeed : float.PositiveInfinity;

        /// <summary>Whether it is an earthquake that has passed before the ground went to and fro once.</summary>
        internal bool ShakesTooBriefly => shake > 0f && shakeRate > 0f && Passes * shakeRate < 1f;

        /// <summary>When it has done all it does, s after it began. Without end: until it is stopped.</summary>
        internal float Ends
        {
            get
            {
                zone.Take(this);
                return Timing.Ends(zone.Length);
            }
        }

        /// <summary>Until <see cref="EndForeseeing"/> it is as if all this time, from its beginning, were one step of it.</summary>
        /// <param name="seconds">How long.</param>
        internal void Foresee(float seconds)
        {
            zone.Take(this);
            fired = true;
            waits = steps = 0;
            covers = Mathf.Max(1e-3f, seconds);
        }

        /// <summary>The points of its path, world space.</summary>
        internal IReadOnlyList<Vector3> PathPoints
        {
            get
            {
                zone.Take(this);
                return zone.Path.Points;
            }
        }

        /// <summary>Where its wave is on its path when it has gone so far, m.</summary>
        internal bool TryAlongPath(float way, out Vector3 at)
        {
            zone.Take(this);
            at = default;
            var points = zone.Path.Points;
            for (int i = 1; i < points.Count; i++)
            {
                float far = Vector3.Distance(points[i - 1], points[i]);
                if (way >= 0f && way <= far)
                {
                    at = Vector3.Lerp(points[i - 1], points[i], way / Mathf.Max(1e-4f, far));
                    return true;
                }

                way -= far;
            }

            return false;
        }

        /// <summary>Whether a building comes into its zone at all, however long it acts.</summary>
        /// <param name="bounds">The building, in its own space.</param>
        /// <param name="of">Where it stands.</param>
        internal bool ReachesEver(Bounds bounds, Transform of)
        {
            zone.Take(this);
            return zone.Nears(of.TransformPoint(bounds.center), bounds.extents.magnitude * Mathf.Abs(of.lossyScale.x), out _);
        }

        /// <summary>It waits again.</summary>
        internal void EndForeseeing() => fired = false;
    }
}
