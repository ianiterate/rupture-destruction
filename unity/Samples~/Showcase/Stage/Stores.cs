using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What the showcase finds by its name: materials, sounds, baked buildings, fonts. The scene holds this list, so a build has all of it.</summary>
    public sealed class Stores : ScriptableObject
    {
        static Stores open;

        [Tooltip("Everything the showcase asks for by its name.")]
        [SerializeField] UnityEngine.Object[] all = Array.Empty<UnityEngine.Object>();

        readonly Dictionary<(Type kind, string name), UnityEngine.Object> found = new();

        /// <summary>Everything in it.</summary>
        internal IReadOnlyList<UnityEngine.Object> All => all;

        /// <summary>From now on names are looked for in this one.</summary>
        internal void Open()
        {
            open = this;
            found.Clear();
            foreach (var one in all) if (one != null) found[(one.GetType(), one.name)] = one;
        }

        /// <summary>The thing of that name.</summary>
        /// <typeparam name="T">What it is.</typeparam>
        /// <param name="name">Its name, as its file is called.</param>
        internal static T Get<T>(string name)
            where T : UnityEngine.Object
            => open.found.TryGetValue((typeof(T), name), out var one) ? (T)one : throw new KeyNotFoundException($"The showcase has no {typeof(T).Name} called \"{name}\"");

        /// <summary>A material.</summary>
        /// <param name="name">Its name.</param>
        internal static Material Look(string name) => Get<Material>(name);

        /// <summary>Is there nothing of that name?</summary>
        /// <typeparam name="T">What it would be.</typeparam>
        /// <param name="name">Its name.</param>
        internal static bool Lacks<T>(string name)
            where T : UnityEngine.Object
            => !open.found.ContainsKey((typeof(T), name));
    }
}
