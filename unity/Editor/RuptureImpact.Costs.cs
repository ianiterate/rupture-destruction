using UnityEngine;

namespace Rupture.Editor
{
    // What a collapse costs, from its size. Fitted to 60 release-build runs of 15 buildings (3 to 24 storeys, 22 to 1,452
    // parts, 0.6 to 6 million corners, seven patterns, 1 to 10 falling at once, others standing by) on an Apple M5 Pro.
    // Four more buildings it was not made from, 1, 3 and 8 at once, came out a fifth to a quarter off on average and half
    // off at worst.
    public static partial class RuptureImpact
    {
        const float Mega = 1024f * 1024f;
        const float DiskPerCorner = 51.5f;
        const float MemoryPerCorner = 113f;
        const float MemoryPerPiece = 0.0022f, MemoryPerFalling = 5f;   // MB
        const float MostMeasuredCorners = 6.5e6f;
        const int MostMeasuredFalling = 10;
        const float StandingPerCopy = 0.03f;

        // The average frame follows how many parts there are and how much there is to draw; many at once share
        // the limits on loose bodies and rubble, so ten cost about four times one.
        static float Average(ImpactSize size, int falling) =>
            falling <= 0 ? 0f : 0.009f * Mathf.Pow(falling, 0.6f) * Mathf.Pow(Mathf.Max(1, size.elements), 0.291f) * Mathf.Pow(Mathf.Max(1f, size.corners), 0.237f);

        // Slow frames are those in which much breaks: they follow how much geometry has to be placed.
        static float Slow(ImpactSize size, int falling) =>
            falling <= 0 ? 0f : Mathf.Max(Average(size, falling), 4.886e-4f * Mathf.Pow(falling, 0.629f) * Mathf.Pow(Mathf.Max(1f, size.corners), 0.627f));

        static float Worst(ImpactSize size, int falling) =>
            falling <= 0 ? 0f : Mathf.Max(Slow(size, falling), 7.198e-3f * Mathf.Pow(falling, 0.498f) * Mathf.Pow(Mathf.Max(1f, size.corners), 0.479f));

        const float StepOfOne = 1.54e-3f, StepGrows = 1.07f;     // ms for one body, and the power it goes up by with their number
        const int Fifty = 50;

        // One physics step with so many bodies moving and no worker threads, the average while a limit of 75 to 1,200 was full:
        // four Sample Towers of twelve storeys, all falling. One step in twenty takes a third longer.
        static float OneThreadStep(int bodies) => bodies <= 0 ? 0f : StepOfOne * Mathf.Pow(bodies, StepGrows);

        // The most bodies a step of so long can hold, in fifties.
        static int BodiesIn(float ms) => Mathf.Max(Fifty, Mathf.FloorToInt(Mathf.Pow(Mathf.Max(0f, ms) / StepOfOne, 1f / StepGrows) / Fifty) * Fifty);

        static float Standing(int copies) => StandingPerCopy * copies;

        // The shapes once for each design, each copy its own bookkeeping and colliders, and what falls its loose bodies.
        static float Memory(ImpactSize size, int copies, int falling, int designs) =>
            size.storedCorners * MemoryPerCorner * designs / Mega + copies * MemoryPerPiece * size.pieces + falling * MemoryPerFalling;
    }
}
