using System.Collections;
using UnityEngine;

namespace Rupture
{
    // The benchmark of rubble: the buildings are brought down and left until they lie, and the frames are measured while balls strike what is left.
    public partial class RuptureBenchmark
    {
        const float LiesFor = 2f;       // s, measured before the first ball

        IEnumerator StrikeRubble(RuptureBenchmarkResult result)
        {
            for (int i = 0; i < result.objects; i++) buildings[i].Collapse(1f, CollapseSeconds);
            yield return Sample(BenchmarkBalls.Settled, 0, 0.0);
            yield return Sample(LiesFor, 0, 0.0);
            result.standingMs = sampler.Mean;
            var balls = new BenchmarkBalls(buildings.GetRange(0, result.objects), strikes);
            yield return Sample(seconds, 0, 0.0, balls.Step);
            balls.Clear();
        }
    }
}
