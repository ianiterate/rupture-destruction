// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>One meltable object in the heat before the game plays, melted by the very code that does it in play. The object itself stays as it is.</summary>
    sealed class HeatTrial : System.IDisposable
    {
        const float Step = 0.02f;             // s
        const double DrawnFrom = 0.7;         // of its time for work: only the last step is seen, and it may be the next

        readonly MeltableObject one;
        int steps;

        HeatTrial(MeltableObject one, HotMesh hot)
        {
            this.one = one;
            Hot = hot;
        }

        /// <summary>What it has become.</summary>
        internal HotMesh Hot { get; }

        /// <summary>Begins with an object as it is now, cold.</summary>
        /// <param name="one">The object, with its settings.</param>
        /// <param name="trial">What came of it.</param>
        /// <returns>False: its mesh cannot be melted.</returns>
        internal static bool TryBegin(MeltableObject one, out HeatTrial trial)
        {
            trial = null;
            if (!HotMesh.TryMake(one, out var hot)) return false;
            trial = new HeatTrial(one, hot);
            hot.Mesh.hideFlags = HideFlags.HideAndDontSave;
            Physics.SyncTransforms();
            one.Hold(hot.Lattice, one.gameObject.scene.GetPhysicsScene());
            return true;
        }

        /// <summary>Whether it is already further than a moment.</summary>
        /// <param name="seconds">The moment, seconds of heat.</param>
        internal bool IsPast(float seconds) => steps * Step > seconds + Step;

        /// <summary>Goes on to a moment, for so many seconds of work.</summary>
        /// <param name="heaters">What heats it.</param>
        /// <param name="seconds">The moment, seconds of heat.</param>
        /// <param name="budget">Seconds of work.</param>
        /// <returns>True while it has not come there.</returns>
        internal bool Run(List<RuptureHeater> heaters, float seconds, double budget)
        {
            var physics = one.gameObject.scene.GetPhysicsScene();
            var frame = Matrix4x4.TRS(one.transform.position, one.transform.rotation, Vector3.one);
            var back = frame.inverse;
            var limits = one.Matter.Heat;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int wanted = Mathf.RoundToInt(seconds / Step);
            while (steps < wanted && clock.Elapsed.TotalSeconds < budget)
            {
                foreach (var h in heaters) if (h.FindPoint(out var at)) Hot.Warm(back.MultiplyPoint3x4(at), h.radius, h.temperature, Step * h.speed, limits);
                Hot.Step(one, physics, frame, one.load, Step, steps == wanted - 1 || clock.Elapsed.TotalSeconds > budget * DrawnFrom);
                Hot.Take();
                steps++;
            }

            Hot.Follow();
            return steps < wanted;
        }

        /// <inheritdoc />
        public void Dispose() => Hot.Dispose();
    }
}
