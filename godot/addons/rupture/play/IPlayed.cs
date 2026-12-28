using System.Collections.Generic;

namespace Rupture;

/// <summary>A node that the editor's inspector shows at work while the game runs.</summary>
interface IPlayed
{
    /// <summary>In a line: what it is doing now. Null: nothing to say.</summary>
    string Doing { get; }

    /// <summary>What it can be made to do at once.</summary>
    IReadOnlyList<PlayButton> Buttons { get; }
}
