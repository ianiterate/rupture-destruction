// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Marks meshes of a <see cref="BreakableBuilding"/>, or below a <see cref="BreakableObject"/>, as decoration: roof
    /// tiles, icing, a gutter, a sign. They are drawn and nothing else: no weight, no joints, no collider, so what they
    /// sit on stands and falls as it would without them. They are given to the pieces they sit on, and each piece takes
    /// its own share with it when it breaks off. Put it on the mesh, or on a parent to mark every mesh below it.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Rupture/Breakable Decoration")]
    [HelpURL(Manual.Components + "BreakableDecoration.md")]
    public class BreakableDecoration : RuptureComponent
    {
        /// <inheritdoc />
        public override string Hint => "Decoration goes with the piece it is a child of, else with the nearest one. It weighs and holds nothing. In a building, bake again after changing it.";

        /// <summary>A part no longer than this (m) goes whole with the piece nearest to it: a tile, a sweet. A longer one (a gutter, a line of icing) is divided where the pieces are.</summary>
        [Tooltip("A part no longer than this (m) goes whole with the piece nearest to it: a tile, a sweet. A longer one (a gutter, a line of icing) is divided where the pieces are.")]
        [Min(0f)] public float wholeBelow = 0.5f;
    }
}
