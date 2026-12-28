using System;

namespace Rupture.Showcase
{
    /// <summary>Something a chapter does at the press of a button.</summary>
    readonly struct Deed
    {
        /// <summary>Initializes a new instance of the <see cref="Deed"/> struct.</summary>
        /// <param name="name">What the button says.</param>
        /// <param name="what">What happens.</param>
        internal Deed(string name, Action what) => (Name, Do) = (name, what);

        /// <summary>What the button says.</summary>
        internal string Name { get; }

        /// <summary>What happens.</summary>
        internal Action Do { get; }
    }
}
