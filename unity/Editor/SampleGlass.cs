using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// A standing pane of glass, 2 m by 2.5 m and 12 mm thick, with a <see cref="BreakableObject"/> of the
    /// Glass preset: to try how glass breaks. It breaks in a spider's web round the point struck, small
    /// pieces there and long shards towards the edges; press Play and throw something at it.
    /// </summary>
    public static class SampleGlass
    {
        /// <summary>Makes the sample pane at a point of the open scene and returns its Breakable Object.</summary>
        /// <param name="position">Where the middle of its foot stands, world space.</param>
        /// <returns>The pane's Breakable Object.</returns>
        public static BreakableObject Create(Vector3 position)
        {
            var size = new Vector3(2f, 2.5f, 0.012f);
            var go = new GameObject("Sample Glass");
            go.transform.position = position + Vector3.up * (size.y * 0.5f);
            var mesh = SampleParts.BoxMesh("Sample Glass", size);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = SampleParts.Sample("Sample Glass");
            go.AddComponent<BoxCollider>().size = size;
            // (Switched off while it is set up, as the sample column is.)
            go.SetActive(false);
            var breakable = go.AddComponent<BreakableObject>();
            breakable.material = BreakableBuildingBaker.Preset("Glass");
            breakable.inside = null;
            // Its own Radial pattern, so the web's rings and rays can be set on the pane itself.
            breakable.ownStyle = true;
            breakable.style = new FractureStyle { pattern = FracturePattern.Radial, axisMode = AxisMode.Thinnest, rings = 7, rays = 18 };
            go.SetActive(true);
            return breakable;
        }

        [MenuItem("GameObject/Rupture/Sample Glass", false, 12)]
        static void Menu(MenuCommand command) => RuptureCreateMenu.Place(Create(Vector3.zero).gameObject, command);
    }
}
