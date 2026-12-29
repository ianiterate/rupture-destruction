// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    // The balls that strike the rubble of the benchmark's buildings: one after another for each, low and at a slant, at the same places in every run.
    sealed class BenchmarkBalls
    {
        /// <summary>How long after a building was brought down its rubble has settled, and is merged, s.</summary>
        internal const float Settled = 22f;

        const float Apart = 0.4f, Stays = 2.5f;                                     // s
        const float Mass = 2000f, Radius = 0.6f, Speed = 30f;                       // kg, m, m/s
        const float Away = 20f, High = 0.8f, Down = 20f, Spread = 1.2f;             // m, m, degrees, as a share of the building's width

        readonly System.Random dice = new(7);
        readonly List<BakedBuilding> at;
        readonly int count;
        readonly Queue<(GameObject ball, int until)> flying = new();
        int step, thrown;

        /// <summary>Initializes a new instance of the <see cref="BenchmarkBalls"/> class.</summary>
        /// <param name="at">The buildings whose rubble is struck.</param>
        /// <param name="count">How many balls strike each.</param>
        internal BenchmarkBalls(List<BakedBuilding> at, int count) => (this.at, this.count) = (at, count);

        /// <summary>Once each physics step.</summary>
        internal void Step()
        {
            while (flying.Count > 0 && flying.Peek().until <= step) Object.Destroy(flying.Dequeue().ball);
            if (thrown < count && step >= thrown * Steps(Apart))
            {
                thrown++;
                foreach (var building in at) Throw(building);
            }

            step++;
        }

        /// <summary>Those that still fly go.</summary>
        internal void Clear()
        {
            while (flying.Count > 0) Object.Destroy(flying.Dequeue().ball);
        }

        static int Steps(float seconds) => Mathf.RoundToInt(seconds / Time.fixedDeltaTime);

        void Throw(BakedBuilding building)
        {
            var box = building.structure.bounds;
            Vector3 to = new(box.center.x + Share(box.size.x), box.min.y + High, box.center.z + Share(box.size.z));
            var way = Quaternion.AngleAxis((float)dice.NextDouble() * 360f, Vector3.up) * Quaternion.AngleAxis(Down, Vector3.right) * Vector3.forward;
            var ball = new GameObject("Ball");
            RuptureWorld.Adopt(ball);
            ball.transform.position = building.transform.TransformPoint(to) - way * Away;
            ball.AddComponent<SphereCollider>().radius = Radius;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = Mass;
            ball.AddComponent<RuptureProjectile>();
            body.linearVelocity = way * Speed;
            flying.Enqueue((ball, step + Steps(Stays)));
        }

        float Share(float of) => (float)(dice.NextDouble() - 0.5) * of * Spread;
    }
}
