using System;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The five materials that come with Rupture.</summary>
    static class Matters
    {
        internal static readonly string[] Names = { "Concrete", "Brick", "Glass", "Timber", "Steel" };

        /// <summary>One of them.</summary>
        internal static RuptureMaterial Named(string name) => Stores.Get<RuptureMaterial>(name);

        /// <summary>What a material is called; one that is not set is concrete.</summary>
        internal static string NameOf(object one) => one is RuptureMaterial made && made ? Array.Find(Names, name => Named(name) == made) ?? "Own" : Names[0];

        /// <summary>One of a chapter's own, so that nothing else in the hall changes with it.</summary>
        /// <param name="like">The one it begins as.</param>
        /// <param name="name">What it is called.</param>
        internal static RuptureMaterial Own(string like, string name)
        {
            var made = UnityEngine.Object.Instantiate(Named(like));
            made.name = name;
            made.hideFlags = HideFlags.DontSave;
            return made;
        }
    }
}
