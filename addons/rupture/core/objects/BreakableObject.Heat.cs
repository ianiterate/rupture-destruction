// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // Heat: a hot object breaks more easily, and one that cannot bend gives way by itself once none of its strength is left.
    // With a Meltable Object beside it, it is that which gets hot and bends, and this breaks in the shape it was bent to.
    public partial class BreakableObject : IRuptureHeatTarget
    {
        /// <summary>How hot it is, degrees C: with a <see cref="MeltableObject"/> beside it, at its hottest point.</summary>
        public float Temperature => meltable ? meltable.Hottest : Heat.Now;

        /// <summary>The share of its strength that heat has left it: 1 cold, 0 once it gives way.</summary>
        public float StrengthLeft => meltable ? meltable.Strength : Heat.Strength;

        /// <inheritdoc />
        Bounds IRuptureHeatTarget.WorldBounds => Sources.ShownBounds();

        /// <inheritdoc />
        float IRuptureHeatTarget.TemperatureAt(Vector3 point) => meltable ? meltable.TemperatureAt(point) : Temperature;

        /// <inheritdoc />
        void IRuptureHeatTarget.Heated(Vector3 point, float radius, float temperature, float seconds)
        {
            if (IsBroken || meltable) return;
            var bounds = Sources.ShownBounds();
            if (Heat.Warm(bounds, point, radius, temperature, seconds)) Waiting.BreakSoon(bounds.ClosestPoint(point), Vector3.zero, BreakEnergy);
        }

        // Its mesh has begun to bend: the pieces it was cut into ahead are not its shape any more.
        internal void Reshaped()
        {
            if (IsBroken) return;
            Dents.Settle();
            Cutting.Drop();
            Solid.presetVolume = Volume;   // (it weighs what it weighed)
        }

        // It has come to rest in another shape: it is cut in that, in the background.
        internal void CutAgain()
        {
            if (IsBroken || HasBrokenVersion) return;
            Cutting.Drop();
            if (cutAhead) Cutting.Start(focus, focusStrength);
        }

        // Its old shape again.
        internal void Straightened(Mesh mesh)
        {
            if (IsBroken || HasBrokenVersion) return;
            Cutting.Drop();
            Solid.filter.sharedMesh = mesh;
            Cutting.Prepare();
        }
    }
}
