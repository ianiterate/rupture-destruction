using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Carves a shape out of what the mouse points at. The shape is shown there first.</summary>
    public sealed class CarveTool : HandTool
    {
        const float Deep = 1.6f;    // m

        RuptureCutter cutter;
        MeshRenderer shown;
        MeshFilter shape;
        Mesh[] shapes;
        int which;

        /// <inheritdoc />
        internal override string Title => "Carve";

        /// <inheritdoc />
        internal override string Hint => "Click: cut its shape out. E: another shape";

        /// <inheritdoc />
        private protected override object Works => cutter;

        /// <inheritdoc />
        private protected override string[] First => new[] { "mode", "offTheFrame", "cutBuildings" };

        void Awake()
        {
            // Round, with six and with four sides, and a slot; each goes in along Y.
            var ghost = Stores.Look("Ghost");
            shapes = new[] { Sided(32, 0.34f), Sided(6, 0.42f), Sided(4, 0.45f), new Shape().Box(ghost, Vector3.zero, new Vector3(1.3f, Deep, 0.16f)).Make("Slot") };
            var place = Made.Place(transform, "Cutter").gameObject;
            place.SetActive(false);
            (shape, shown) = (place.AddComponent<MeshFilter>(), place.AddComponent<MeshRenderer>());
            (shape.sharedMesh, shown.sharedMaterial, shown.shadowCastingMode, shown.enabled) = (shapes[0], ghost, UnityEngine.Rendering.ShadowCastingMode.Off, false);
            cutter = place.AddComponent<RuptureCutter>();
            cutter.hideInPlay = false;
            place.SetActive(true);
        }

        static Mesh Sided(int sides, float wide) => new Shape().Turn(Stores.Look("Ghost"), new Vector3[] { new(-Deep / 2f, 0f), new(-Deep / 2f, wide), new(Deep / 2f, wide), new(Deep / 2f, 0f) }, sides).Make($"{sides} sides");

        /// <inheritdoc />
        internal override void Point(in Aim aim)
        {
            shown.enabled = aim.Met;
            if (aim.Met) cutter.transform.SetPositionAndRotation(aim.Point, aim.Upright);
        }

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            Point(aim);
            if (aim.Met) cutter.Cut();
        }

        /// <inheritdoc />
        internal override void Turn()
        {
            which = (which + 1) % shapes.Length;
            shape.sharedMesh = shapes[which];
        }

        /// <inheritdoc />
        internal override void Away() => shown.enabled = false;
    }
}
