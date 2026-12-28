namespace Rupture;

/// <summary>Something a node can be made to do while the game runs, at a press in the editor's inspector.</summary>
/// <param name="Name">What the button says.</param>
/// <param name="Method">The method it calls, without arguments.</param>
/// <param name="Says">Its tooltip.</param>
readonly record struct PlayButton(string Name, string Method, string Says);
