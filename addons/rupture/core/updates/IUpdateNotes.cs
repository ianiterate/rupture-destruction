// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Editor
{
    /// <summary>What the look for updates remembers on this computer, for all projects.</summary>
    interface IUpdateNotes
    {
        /// <summary>What was kept under this name, or an empty text.</summary>
        /// <param name="name">The name.</param>
        /// <returns>The text.</returns>
        string Read(string name);

        /// <summary>Keeps a text under a name.</summary>
        /// <param name="name">The name.</param>
        /// <param name="text">The text.</param>
        void Write(string name, string text);
    }
}
