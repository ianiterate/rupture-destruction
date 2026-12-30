using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rupture.Showcase
{
    /// <summary>
    /// The light: three large lamps on the bay that is played in, which go out there and on again at the next, and small ones on the names along
    /// the walls. All of it is worked out as it plays, so what breaks changes the light.
    /// </summary>
    public sealed class Rig : MonoBehaviour
    {
        const float Sunny = 2.8f, Near = 50f;       // how bright the sun is; m from the gate

        static readonly int lamps = Shader.PropertyToID("_ShowcaseLamps");
        static readonly Color warm = Style.Hex("fff0da"), cool = Style.Hex("dfeaff"), sky = Style.Hex("c4d8ff");

        // The three on a bay, and those on the range, which is wider and is seen from its middle: where they hang, what they shine on, half their angle.
        static readonly (Vector3 At, Vector3 To, float Angle, Color Colour, float Strength)[] bay =
        {
            (new(-22f, 21f, -24f), new(0f, 4.5f, 0f), 30f, warm, 2900f), (new(20f, 20f, -22f), new(1f, 4.5f, 0f), 30f, cool, 700f), (new(-2f, 21f, 17f), new(0f, 6f, -1f), 36f, warm, 1150f),
        };

        static readonly (Vector3 At, Vector3 To, float Angle, Color Colour, float Strength)[] range =
        {
            (new(-9f, 22f, -21f), new(-0.5f, 1f, -5f), 47f, warm, 1550f), (new(15f, 21f, -20f), new(2f, 1f, -6f), 47f, cool, 450f), (new(-7f, 22f, -6f), new(0f, 2.5f, 11f), 40f, warm, 1150f),
        };

        // The bay under the open roof has the sun. The lamps only fill in what it leaves dark, as the sky does.
        static readonly (Vector3 At, Vector3 To, float Angle, Color Colour, float Strength)[] day =
        {
            (new(-22f, 21f, -24f), new(0f, 4.5f, 0f), 32f, sky, 900f), (new(20f, 20f, -22f), new(1f, 4.5f, 0f), 32f, sky, 0f), (new(-2f, 21f, 17f), new(0f, 6f, -1f), 38f, sky, 800f),
        };

        readonly List<Light> big = new();
        Light sun;
        ReflectionProbe mirror;
        Pose next = Pose.identity;
        float share, high = 1f;
        bool here = true, seen, few;

        /// <summary>The large lamps.</summary>
        internal IEnumerable<Light> Lamps => big;

        (Vector3 At, Vector3 To, float Angle, Color Colour, float Strength)[] Now => next.position.x > Hall.East ? range : next == Hall.Bay(Gate.Bay) ? day : bay;

        /// <summary>Hangs the lamps.</summary>
        internal void Build()
        {
            foreach (var (at, to, angle, colour, _) in bay) big.Add(Spot(at, to, angle, colour, 80f, true));
            for (int i = 0; i < Chapters.All.Count; i++)
            {
                var place = Hall.Of(i);
                // (The name of the buildings is up on the beam of the gate.)
                bool gate = i == Gate.Bay;
                Spot(place.At(new Vector3(gate ? -2f : 0f, gate ? 15f : 21f, 6f)), place.At(new Vector3(gate ? -2f : -1f, gate ? Gate.High + 2.9f : 9.5f, 18.6f)), gate ? 45f : 32f, warm, 40f, false).intensity = gate ? 330f : 230f;
                Spot(place.At(new Vector3(0f, 21.4f, -3f)), place.At(Vector3.zero), 30f, warm, 32f, false).intensity = 160f;
            }

            Shine();
            Hang();
            Shader.SetGlobalVector(lamps, warm * 0.8f);
        }

        // The sun, and the sky behind all that is outside.
        void Shine()
        {
            sun = Made.Of<Light>(transform, "Sun");
            (sun.type, sun.color, sun.intensity, sun.shadows) = (LightType.Directional, Style.Hex("fff1d8"), Sunny, LightShadows.Soft);
            (sun.shadowBias, sun.shadowNormalBias) = (0.02f, 0.4f);
            sun.transform.rotation = Quaternion.LookRotation(-Gate.Sun);
            sun.GetUniversalAdditionalLightData().softShadowQuality = SoftShadowQuality.High;
            (RenderSettings.sun, RenderSettings.skybox) = (sun, Stores.Look("Sky"));
        }

        Light Spot(Vector3 at, Vector3 to, float angle, Color colour, float reach, bool shadow)
        {
            var one = new GameObject("Lamp");
            one.transform.SetParent(transform, false);
            Turn(one.transform, at, to);
            var lamp = one.AddComponent<Light>();
            (lamp.type, lamp.color, lamp.range, lamp.spotAngle, lamp.innerSpotAngle) = (LightType.Spot, colour, reach, 2f * angle, angle * 1.1f);
            (lamp.shadows, lamp.shadowBias, lamp.shadowNormalBias, lamp.shadowNearPlane) = (shadow ? LightShadows.Soft : LightShadows.None, 0.02f, 0.4f, 4f);
            var more = lamp.GetUniversalAdditionalLightData();
            (more.additionalLightsShadowResolutionTier, more.softShadowQuality) = (UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh, SoftShadowQuality.High);
            return lamp;
        }

        static void Turn(Transform lamp, Vector3 at, Vector3 to)
        {
            var way = to - at;
            lamp.SetPositionAndRotation(at, Quaternion.LookRotation(way, Mathf.Abs(way.normalized.y) < 0.99f ? Vector3.up : Vector3.right));
        }

        // What metal and glass and the polished floor mirror: the hall, as it is lit now.
        void Hang()
        {
            var one = new GameObject("Mirror");
            one.transform.SetParent(transform, false);
            mirror = one.AddComponent<ReflectionProbe>();
            (mirror.mode, mirror.refreshMode, mirror.timeSlicingMode) = (ReflectionProbeMode.Realtime, ReflectionProbeRefreshMode.ViaScripting, ReflectionProbeTimeSlicingMode.IndividualFaces);
            (mirror.resolution, mirror.hdr, mirror.boxProjection, mirror.farClipPlane) = (256, true, true, 200f);
            (mirror.clearFlags, mirror.backgroundColor, mirror.shadowDistance, mirror.cullingMask) = (ReflectionProbeClearFlags.Skybox, Color.black, 0f, 1 << HallMesh.Mirrored);
        }

        // (Only once the lamps are on: until then it shows the bay before.)
        void Look()
        {
            if (!mirror.isActiveAndEnabled) return;
            mirror.transform.position = next.At(new Vector3(0f, 6f, -6f));
            var (west, east) = Hall.Room(next.position.x);
            mirror.size = new Vector3(east - west, Hall.High, Hall.Deep);
            mirror.center = new Vector3((east + west) / 2f, Hall.High / 2f, 0f) - mirror.transform.position;
            mirror.RenderProbe();
        }

        /// <summary>Whether polished things mirror the hall.</summary>
        /// <param name="on">Whether they do.</param>
        internal void Mirror(bool on) => mirror.enabled = on;

        /// <summary>How many of the lamps cast shadows. What moves is drawn once more for each that does.</summary>
        /// <param name="one">Only the brightest.</param>
        internal void Cast(bool one)
        {
            few = one;
            Shade();
        }

        // (By day they stand for the sky, which casts none, and hundreds of falling parts are not drawn for them too.)
        void Shade()
        {
            for (int i = 0; i < big.Count; i++) big[i].shadows = Now == day || (few && i > 0) ? LightShadows.None : LightShadows.Soft;
        }

        /// <summary>Lights a bay, and puts out the one before.</summary>
        /// <param name="place">Where it is.</param>
        /// <param name="atOnce">Not one after the other, but now.</param>
        internal void Light(Pose place, bool atOnce)
        {
            next = place;
            here = seen = false;
            if (atOnce) share = 0f;
        }

        void Update()
        {
            float time = Clock.Real;
            share = Mathf.MoveTowards(share, here ? 1f : 0f, time * (here ? 1.1f : 2.2f));
            if (!here && share <= 0f) Settle();
            // (It costs a shadow map in each picture, so it goes down where one is too far from the gate to see what it shines on.)
            high = Mathf.MoveTowards(high, next.position.x < Hall.East && next.position.x > Hall.Bay(Gate.Bay).position.x - Near ? 1f : 0f, time * 0.8f);
            for (int i = 0; i < big.Count; i++)
            {
                big[i].intensity = Now[i].Strength * share * share * (3f - 2f * share) * Nearer(big[i], Now[i].At);
                big[i].enabled = share > 0f && Now[i].Strength > 0f;
            }

            (sun.intensity, sun.enabled) = (Sunny * high, high > 0f);

            if (seen || share < 1f || !here) return;
            seen = true;
            Look();
        }

        // (One that hangs nearer than it should shines less.)
        float Nearer(Light lamp, Vector3 at)
        {
            float off = Flat(next.In(lamp.transform.position)), usual = Flat(at);
            return Mathf.Clamp(off * off / (usual * usual), 0.3f, 1f);
        }

        static float Flat(Vector3 way) => new Vector2(way.x, way.z).magnitude;

        // (At the ends of the hall a lamp would hang outside it.)
        void Settle()
        {
            here = true;
            var (west, east) = Hall.Room(next.position.x);
            for (int i = 0; i < big.Count; i++)
            {
                var (at, to, angle, colour, _) = Now[i];
                var from = next.At(at);
                from.x = Mathf.Clamp(from.x, west + 2f, east - 2f);
                Turn(big[i].transform, from, next.At(to));
                (big[i].color, big[i].spotAngle, big[i].innerSpotAngle) = (colour, 2f * angle, angle * 1.1f);
            }

            Shade();
        }
    }
}
