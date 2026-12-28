using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Paint of any colour, on steel and on anything smooth.</summary>
    static class Paints
    {
        static readonly Dictionary<(string, Color, float, float), Material> all = new();

        /// <summary>Forgets what an earlier run made.</summary>
        internal static void Begin() => all.Clear();

        /// <summary>Painted steel, with its little bumps.</summary>
        /// <param name="paint">Its colour.</param>
        /// <param name="rough">0 a mirror, 1 dull.</param>
        internal static Material Steel(Color paint, float rough) => Of("Painted", paint, rough, 0.05f);

        /// <summary>The dark steel of a gun.</summary>
        internal static Material Gun => Of("Iron", Style.Hex("2a2c30"), 0.5f, 0.45f);

        /// <summary>What a gun is held by.</summary>
        internal static Material Rubber => Of("Plain", Style.Hex("141518"), 0.72f, 0f);

        /// <summary>A colour and nothing else.</summary>
        /// <param name="colour">It.</param>
        /// <param name="rough">0 a mirror, 1 dull.</param>
        internal static Material Plain(Color colour, float rough) => Of("Plain", colour, rough, 0f);

        /// <summary>Glass of a colour.</summary>
        /// <param name="colour">It, with how much of what is behind it it hides.</param>
        internal static Material Glass(Color colour) => Of("Glass", colour, 0.06f, 0.1f);

        /// <summary>Something that shines in the dark, however it is lit.</summary>
        /// <param name="colour">Its light.</param>
        /// <param name="strength">How bright.</param>
        internal static Material Light(Color colour, float strength)
        {
            if (all.TryGetValue(("Glow", colour, strength, 0f), out var made)) return made;
            made = New("Glow");
            made.SetColor("_EmissionColor", colour.linear * strength);
            return all[("Glow", colour, strength, 0f)] = made;
        }

        static Material Of(string like, Color colour, float rough, float metal)
        {
            if (all.TryGetValue((like, colour, rough, metal), out var made)) return made;
            made = New(like);
            made.color = colour;
            made.SetFloat("_Smoothness", 1f - rough);
            made.SetFloat("_Metallic", metal);
            return all[(like, colour, rough, metal)] = made;
        }

        static Material New(string like) => new(Stores.Look(like)) { name = like, hideFlags = HideFlags.DontSave };
    }
}
