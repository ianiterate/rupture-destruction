// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    // What strikers, blasts, blades, beams, heat and fields do to it.
    public partial class BakedBuilding : IRuptureBladeTarget, IRuptureActivatorTarget, IRuptureHeatTarget, IRuptureFieldTarget
    {
        /// <summary>
        /// A body is about to strike (called by <see cref="RuptureProjectile"/>):
        /// what it reaches comes loose in this call, takes most of its speed, and that momentum comes out of the striker.
        /// </summary>
        public bool StruckBy(Rigidbody striker, Vector3 point, Vector3 normal, float closingSpeed, float strikerRadius) => IsReady && strikes.Strike(striker, point, closingSpeed, strikerRadius);

        /// <summary>
        /// A blow at a point: every piece within its reach comes loose at once, in this call, and takes the
        /// velocity given (a striker passes its own). Returns the mass freed, kg, so the caller can take the
        /// momentum it gave out of the striker.
        /// </summary>
        /// <param name="point">Where it struck, world space.</param>
        /// <param name="radius">How far round the point it reaches, m.</param>
        /// <param name="velocity">The velocity the freed pieces take (a striker passes its own).</param>
        /// <param name="striker">The body that struck, if one did: what it frees does not collide with it for a moment, so it is not stopped twice (once by the momentum it hands over, once by the pieces in its way).</param>
        public float Break(Vector3 point, float radius, Vector3 velocity, Rigidbody striker = null) => IsReady ? strikes.BreakOut(point, radius, velocity, striker, 0f) : 0f;

        /// <summary>Take away every piece within a radius of a point (ground to dust, disintegrated). Returns the mass removed, kg.</summary>
        public float Remove(Vector3 point, float radius) => IsReady ? strikes.RemoveRound(point, radius) : 0f;

        /// <summary>
        /// Take away everything inside a box (a saw's kerf, a cutter bar's slot). Returns the mass removed, kg.
        /// </summary>
        public float RemoveBox(Vector3 centre, Quaternion rotation, Vector3 halfExtents) => IsReady ? strikes.SawBox(centre, rotation, halfExtents) : 0f;

        /// <summary>
        /// Cut with a beam (a laser, a wire, a very long blade): every piece the beam passes through on its way from one
        /// direction to another comes loose as rubble, through the whole depth of the building and of its falling parts.
        /// Call it each frame with the beam's last direction and its new one, so a fast sweep leaves nothing
        /// uncut in between; with the same direction twice it cuts along the still beam. What stood on the cut
        /// falls by physics.
        /// </summary>
        /// <param name="from">Where the beam starts, world space.</param>
        /// <param name="startDirection">Where it pointed (the last frame's direction).</param>
        /// <param name="endDirection">Where it points now, less than half a turn from the first.</param>
        /// <param name="reach">How far the beam goes, m.</param>
        /// <param name="width">How wide the cut is, m. Pieces are pre-cut, so at least one layer of them goes.</param>
        /// <returns>The mass cut loose, kg.</returns>
        public float Slice(Vector3 from, Vector3 startDirection, Vector3 endDirection, float reach, float width = 0.1f)
        {
            if (!IsReady || reach <= 0f || startDirection == Vector3.zero || endDirection == Vector3.zero) return 0f;
            return strikes.SliceAlong(new Fan(from, startDirection.normalized, endDirection.normalized, reach, Mathf.Max(0f, width) * 0.5f));
        }

        /// <summary>
        /// An explosion at a point: it frees what its energy (J) reaches and throws it outward. A rocket's
        /// warhead is a few megajoules. Returns the mass freed, kg.
        /// </summary>
        public float Blast(Vector3 point, float energy)
        {
            if (!IsReady) return 0f;
            float radius = RuptureBlast.RadiusFor(energy);
            float mass = strikes.BlastRound(point, energy, radius);
            if (mass > 0f) RuptureEvents.RaiseExploded(point, energy, radius);
            return mass;
        }

        /// <inheritdoc />
        public void Heated(Vector3 point, float radius, float temperature, float seconds)
        {
            if (IsReady && replay == null) heater.HeatUp(point, radius, temperature, seconds);
        }

        /// <inheritdoc />
        void IRuptureFieldTarget.InField(RuptureField field)
        {
            if (IsReady && replay == null) fields.Take(field);
        }

        /// <inheritdoc />
        float IRuptureBlastTarget.Blasted(Vector3 point, float energy, float radius, List<Rigidbody> thrown) => IsReady ? strikes.BlastRound(point, energy, radius) : 0f;

        /// <inheritdoc />
        bool IRuptureBladeTarget.CutBy(in BladeCut cut) =>
            cut.Blade.kerfWidth > 0f && RemoveBox(cut.Centre, cut.Rotation, cut.HalfExtents) > 0f;

        /// <inheritdoc />
        float IRuptureActivatorTarget.Reached(Vector3 point, float radius, Vector3 velocity, float energy) => Break(point, radius, velocity);
    }
}
