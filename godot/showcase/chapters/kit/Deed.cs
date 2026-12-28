using System;

namespace Rupture.Showcase;

/// <summary>Something a chapter does at the press of a button.</summary>
/// <param name="Name">What the button says.</param>
/// <param name="Do">What happens.</param>
readonly record struct Deed(string Name, Action Do);
