using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// Cutting with a shape. Key 1 puts the <see cref="RuptureCutter"/> where the mouse points, facing into the
    /// surface, and calls <see cref="RuptureCutter.Cut()"/>: a hole the shape of its mesh is carved out of
    /// whatever it reaches. Key 2 changes the shape. What is left can be carved, sliced or broken again.
    /// </summary>
    public class CarveDemo : DemoStage
    {
        /// <summary>The cutter key 1 uses.</summary>
        [Header("Carve")]
        [Tooltip("The cutter key 1 uses.")]
        public RuptureCutter cutter;
        /// <summary>The shapes key 2 goes through: convex, readable meshes.</summary>
        [Tooltip("The shapes key 2 goes through: convex, readable meshes.")]
        public Mesh[] shapes = System.Array.Empty<Mesh>();

        int shape;

        /// <inheritdoc />
        protected override string Keys => "1  Carve a hole at the mouse\n2  Next shape\n3  Put everything back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status => cutter && cutter.Shape ? $"Shape: {cutter.Shape.name}. Cuts made: {cutter.Cuts}" : string.Empty;

        /// <summary>Carve the shape out of whatever is at a point, the shape's long axis going in against the surface's normal.</summary>
        /// <param name="point">Where, world space.</param>
        /// <param name="normal">The surface's normal there.</param>
        /// <returns>How many things were cut.</returns>
        public int CarveAt(Vector3 point, Vector3 normal)
        {
            cutter.transform.SetPositionAndRotation(point, Quaternion.FromToRotation(Vector3.up, -normal));
            return cutter.Cut();
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (!cutter) return;
            if (key == 1 && UnderMouse(out var hit)) CarveAt(hit.point, hit.normal);
            else if (key == 2 && shapes.Length > 0)
            {
                shape = (shape + 1) % shapes.Length;
                cutter.shape = shapes[shape];
            }
            else if (key == 3) RuptureManager.RestoreAll();
        }
    }
}
