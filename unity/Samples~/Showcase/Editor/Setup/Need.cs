using System;

namespace Rupture.Showcase.Setup
{
    /// <summary>Something the testing hall needs of the project it is in.</summary>
    sealed class Need
    {
        /// <summary>Initializes a new instance of the <see cref="Need"/> class.</summary>
        /// <param name="what">What it is, in a few words.</param>
        /// <param name="why">What for.</param>
        /// <param name="isMet">Whether the project has it.</param>
        /// <param name="meet">Gives it to the project; null for a package, which is installed with the others, and for what cannot be given.</param>
        /// <param name="package">The package, if it is one.</param>
        internal Need(string what, string why, Func<bool> isMet, Action meet, string package = null) => (What, Why, IsMet, Meet, Package) = (what, why, isMet, meet, package);

        /// <summary>What it is, in a few words.</summary>
        internal string What { get; }

        /// <summary>What for.</summary>
        internal string Why { get; }

        /// <summary>Whether the project has it.</summary>
        internal Func<bool> IsMet { get; }

        /// <summary>Gives it to the project; null for a package, and for what cannot be given.</summary>
        internal Action Meet { get; }

        /// <summary>The package, if it is one.</summary>
        internal string Package { get; }
    }
}
