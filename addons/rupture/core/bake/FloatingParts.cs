// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Text;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>What of a baked building nothing joins to the ground: it falls at the first blow anywhere.</summary>
    static class FloatingParts
    {
        const int MostNamed = 20;

        /// <summary>An element of which some or all pieces float.</summary>
        public struct Part
        {
            /// <summary>Its index, how many of its pieces float, and of how many.</summary>
            public int element, pieces, of;
            /// <summary>What those pieces weigh, kg.</summary>
            public float mass;
        }

        /// <summary>Everything with no chain of joints to a foundation or the ground.</summary>
        /// <param name="baked">The building as baked.</param>
        /// <returns>The floating parts, in the order of the elements.</returns>
        public static List<Part> Find(BakedStructure baked)
        {
            int ground = baked.pieceCount;   // (one number more than the pieces have)
            var joined = JoinedPieces(baked, ground);
            var found = new List<Part>();
            for (int m = 0; m < baked.elements.Length; m++)
            {
                var e = baked.elements[m];
                var shape = baked.shapes[e.shape];
                var part = new Part { element = m, of = shape.pieces.Length };
                for (int k = 0; k < shape.pieces.Length; k++)
                {
                    if (joined.GroupOf(e.firstPiece + k) == joined.GroupOf(ground)) continue;
                    part.pieces++;
                    part.mass += e.mass * shape.pieces[k].volume / Mathf.Max(1e-9f, shape.volume);
                }
                if (part.pieces > 0) found.Add(part);
            }
            return found;
        }

        // What hangs together, the ground included.
        static Joined JoinedPieces(BakedStructure baked, int ground)
        {
            var joined = new Joined(baked.pieceCount + 1);
            foreach (var e in baked.elements)
            {
                var shape = baked.shapes[e.shape];
                foreach (var l in shape.links) joined.Join(e.firstPiece + l.a, e.firstPiece + l.b);
                if (e.anchor) for (int k = 0; k < shape.pieces.Length; k++) joined.Join(e.firstPiece + k, ground);
            }
            foreach (var l in baked.links) joined.Join(l.a, l.b < 0 ? ground : l.b);
            return joined;
        }

        /// <summary>One line that names them, the heaviest first, with what each weighs and what to do about it.</summary>
        /// <param name="baked">The building as baked.</param>
        /// <param name="parts">What <see cref="Find"/> returned.</param>
        /// <returns>The line, without the building's name.</returns>
        public static string Describe(BakedStructure baked, List<Part> parts)
        {
            float all = 0f;
            foreach (var p in parts) all += p.mass;
            var order = new List<Part>(parts);
            order.Sort((x, y) =>
            {
                int byMass = y.mass.CompareTo(x.mass);
                return byMass != 0 ? byMass : x.element.CompareTo(y.element);
            });
            var text = new StringBuilder($"nothing joins these to the ground ({Weight(all)} in all), so they fall at the first blow: ");
            for (int i = 0; i < order.Count && i < MostNamed; i++)
            {
                var p = order[i];
                string name = baked.elements[p.element].name;
                if (i > 0) text.Append(", ");
                text.Append(p.pieces == p.of ? name : $"{p.pieces} of the {p.of} pieces of {name}").Append(" (").Append(Weight(p.mass)).Append(')');
            }
            if (order.Count > MostNamed) text.Append($" and {order.Count - MostNamed} more");
            return text.Append(". Move them against what should hold them, or raise Contact Gap, and bake again; what only hangs there for show is better a Breakable Decoration.").ToString();
        }

        static string Weight(float kg) => kg >= 1000f ? $"{kg / 1000f:0.#} t" : kg >= 10f ? $"{kg:0} kg" : $"{kg:0.##} kg";
    }
}
