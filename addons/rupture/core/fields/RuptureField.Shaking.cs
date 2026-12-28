// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // Earthquakes: how the ground goes, for buildings, for what is loose, and for a game to ask.
    public partial class RuptureField
    {
        /// <summary>How the ground speeds up at a place in this physics step, m/s2, with all fields that <see cref="shake"/> there: for a game's own camera, lamps or sounds.</summary>
        /// <param name="at">The place, world space.</param>
        /// <returns>Level, and zero where nothing shakes.</returns>
        public static Vector3 ShakingAt(Vector3 at) => ShakingOf(null, at);

        /// <summary>The same for something that stands there: only the fields that are to touch it count.</summary>
        internal static Vector3 ShakingOf(Component what, Vector3 at)
        {
            Vector3 all = Vector3.zero;
            if (RuptureRecorder.AnyPlaying) return all;
            foreach (var field in turns.All)
            {
                if (field.shake <= 0f || !field.Acting) continue;
                if (!what || field.Touches((object)what)) all += field.GroundAt(at, field.Age);
            }

            return all;
        }

        /// <summary>How the ground goes at a place, m/s2, when the field acts for so long already.</summary>
        internal Vector3 GroundAt(Vector3 at, float age) =>
            shake > 0f && zone.Find(at, out var place) ? Shaking(place, Strength(at, place, age, Time.fixedDeltaTime), age) : Vector3.zero;

        // How the ground goes at a place of its zone. (It begins there when the wave comes by.)
        Vector3 Shaking(in FieldPlace place, float strength, float age)
        {
            if (strength <= 0f) return Vector3.zero;
            float since = waveSpeed > 0f ? age - place.way / waveSpeed : age;
            Vector3 along = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            along = along.sqrMagnitude > 1e-4f ? along.normalized : Vector3.forward;
            Vector2 goes = GroundShake.At(Mathf.Max(0f, since), shakeRate) * (shake * strength * Physics.gravity.magnitude);
            return along * goes.y + Vector3.Cross(Vector3.up, along) * goes.x;
        }
    }
}
