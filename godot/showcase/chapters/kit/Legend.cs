using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>What colours mean, from one end of a scale to the other.</summary>
/// <param name="Title">What they show.</param>
/// <param name="Least">What the first colour means.</param>
/// <param name="Most">What the last one means.</param>
/// <param name="Colours">They, evenly spread.</param>
sealed record Legend(string Title, string Least, string Most, IReadOnlyList<Color> Colours);
