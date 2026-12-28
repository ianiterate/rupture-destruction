using UnityEngine;

namespace Rupture.Editor;

// What a collapse costs in Godot, from its size: fitted by ../tools/godot-impact-fit.py to what tests/impact_runs.tscn measured, 15 buildings of
// 426 to 15,957 pieces, with one, three and eight falling at once and with nine more standing beside one that fell, five rounds, Apple M5 Pro.
public static partial class RuptureImpact
{
    const float Mega = 1024f * 1024f;
    const float DiskPerCorner = 10.1f;
    const float MemoryPerCorner = 66f;
    const float MemoryOfRupture = 32f;                                  // MB, once: buffers, shaders and the room for small debris
    const float MemoryPerCopy = 2f, MemoryPerElement = 0.0086f;         // MB
    const float MemoryPerFalling = 5f, MemoryPerFallingElement = 0.039f;
    const float MostMeasuredCorners = 5e6f;
    const int MostMeasuredFalling = 8;
    const float StandingPerCopy = 0.013f;

    // The average frame follows how much there is to draw, and a little how many parts there are; many at once share the limits on
    // loose bodies and rubble, so ten cost between three and four times one.
    static float Average(ImpactSize size, int falling) =>
        falling <= 0 ? 0f : 2.209e-4f * Mathf.Pow(falling, 0.545f) * Mathf.Pow(Mathf.Max(1, size.elements), 0.101f) * Mathf.Pow(Mathf.Max(1f, size.corners), 0.571f);

    // Slow frames are those in which much breaks: they follow how much geometry has to be placed.
    static float Slow(ImpactSize size, int falling) =>
        falling <= 0 ? 0f : Mathf.Max(Average(size, falling), 1.9e-4f * Mathf.Pow(falling, 0.568f) * Mathf.Pow(Mathf.Max(1f, size.corners), 0.721f));

    // The slowest one is that in which most parts give way.
    static float Worst(ImpactSize size, int falling) =>
        falling <= 0 ? 0f : Mathf.Max(Slow(size, falling), 0.2671f * Mathf.Pow(falling, 0.381f) * Mathf.Pow(Mathf.Max(1, size.elements), 0.239f) * Mathf.Pow(Mathf.Max(1f, size.corners), 0.197f));

    const float StepOfOne = 2.28e-4f, StepGrows = 1.41f;     // ms for one body, and the power it goes up by with their number
    const int Fifty = 50;

    // One physics step with so many bodies moving and no worker threads, the average while a limit of 75 to 1,200 was full: four Sample
    // Towers of twelve storeys, all falling (tests/ImpactRuns.Others.cs). With the threads of a desktop 1,200 take a third of it.
    static float OneThreadStep(int bodies) => bodies <= 0 ? 0f : StepOfOne * Mathf.Pow(bodies, StepGrows);

    // The most bodies a step of so long can hold, in fifties.
    static int BodiesIn(float ms) => Mathf.Max(Fifty, Mathf.FloorToInt(Mathf.Pow(Mathf.Max(0f, ms) / StepOfOne, 1f / StepGrows) / Fifty) * Fifty);

    static float Standing(int copies) => StandingPerCopy * copies;

    // The shapes once for each design, each copy its own bookkeeping and colliders, and what falls its loose bodies.
    static float Memory(ImpactSize size, int copies, int falling, int designs) =>
        MemoryOfRupture + (size.storedCorners * MemoryPerCorner * designs / Mega) + (copies * (MemoryPerCopy + (MemoryPerElement * size.elements)))
        + (falling * (MemoryPerFalling + (MemoryPerFallingElement * size.elements)));
}
