using System;

namespace Rupture.Showcase;

/// <summary>What an option of the showcase's own tools does, for the panel, which also shows it in a build.</summary>
/// <param name="text">A sentence or two.</param>
[AttributeUsage(AttributeTargets.Property)]
sealed class SaysAttribute(string text) : Attribute
{
    /// <summary>It.</summary>
    internal string Text { get; } = text;
}
