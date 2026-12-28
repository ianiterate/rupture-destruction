using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rupture.Showcase
{
    /// <summary>The keyboard and the mouse. A film can hold keys down as well.</summary>
    static class Keys
    {
        static readonly HashSet<Key> held = new();

        /// <summary>Whether keys are for the scene: not while someone types in a field.</summary>
        internal static bool Free { get; set; } = true;

        /// <summary>1 while a key is down, else 0.</summary>
        /// <param name="key">Which.</param>
        internal static float Held(Key key) => Free && (held.Contains(key) || (Keyboard.current?[key].isPressed ?? false)) ? 1f : 0f;

        /// <summary>1 while the second of two keys is down, -1 while the first is.</summary>
        /// <param name="back">The first.</param>
        /// <param name="ahead">The second.</param>
        internal static float Along(Key back, Key ahead) => Held(ahead) - Held(back);

        /// <summary>The way W, A, S and D ask for: x to the right, z ahead.</summary>
        internal static UnityEngine.Vector3 Way => new(Along(Key.A, Key.D), 0f, Along(Key.S, Key.W));

        /// <summary>Whether a key went down in this frame.</summary>
        internal static bool Down(Key key) => Keyboard.current?[key].wasPressedThisFrame ?? false;

        /// <summary>Holds a key down, or lets it go, for a film.</summary>
        internal static void Hold(Key key, bool down)
        {
            if (down) held.Add(key);
            else held.Remove(key);
        }

        /// <summary>Forgets what an earlier run held.</summary>
        internal static void Begin()
        {
            held.Clear();
            Free = true;
        }

        /// <summary>Where the mouse is, in points of the screen from the lower left.</summary>
        internal static Vector2 Mouse => UnityEngine.InputSystem.Mouse.current?.position.ReadValue() ?? Vector2.zero;
    }
}
