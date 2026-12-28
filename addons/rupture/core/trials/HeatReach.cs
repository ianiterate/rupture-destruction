// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>What a heater does to what it reaches, worked out before the game plays: how soon each kind of part softens and gives way.</summary>
    static class HeatReach
    {
        /// <summary>The parts of one thing that are of one material.</summary>
        internal sealed class Reached
        {
            public Object what;
            public string material;
            public bool melts;                    // it sags and runs, and does not break by itself
            public int parts;
            public float hottest, softens = float.PositiveInfinity, fails = float.PositiveInfinity;   // degrees C it comes to, and seconds
        }

        /// <summary>Everything a heater of the open scenes reaches where it stands now.</summary>
        internal static List<Reached> Of(RuptureHeater heater) => Of(
            heater,
            Object.FindObjectsByType<BakedBuilding>(FindObjectsInactive.Exclude),
            Object.FindObjectsByType<MeltableObject>(FindObjectsInactive.Exclude),
            Object.FindObjectsByType<BreakableObject>(FindObjectsInactive.Exclude));

        /// <summary>What a heater reaches of these, where it stands now.</summary>
        /// <param name="heater">The heater.</param>
        /// <param name="buildings">Baked buildings.</param>
        /// <param name="meltables">What melts.</param>
        /// <param name="breakables">What breaks. One that also melts is only counted as that.</param>
        /// <returns>For each, and each material of a building, what comes of it.</returns>
        internal static List<Reached> Of(RuptureHeater heater, IEnumerable<BakedBuilding> buildings, IEnumerable<MeltableObject> meltables, IEnumerable<BreakableObject> breakables)
        {
            var found = new List<Reached>();
            if (!heater.FindPoint(out var at)) return found;
            foreach (var building in buildings) if (building.structure) Building(building, heater, at, found);
            foreach (var one in meltables)
                if (one.TryGetComponent<Renderer>(out var shown)) Single(one, shown.bounds, one.Matter, heater, at, found);
            foreach (var one in breakables)
                if (!one.TryGetComponent<MeltableObject>(out _) && one.TryGetComponent<Renderer>(out var shown)) Single(one, shown.bounds, one.Material, heater, at, found);
            return found;
        }

        static void Single(Component what, Bounds bounds, RuptureMaterial of, RuptureHeater heater, Vector3 at, List<Reached> found)
        {
            float far = Mathf.Sqrt(bounds.SqrDistance(at));
            if (far >= heater.radius || !of) return;
            var melting = what as MeltableObject;
            var one = new Reached { what = what, material = of.name, melts = melting };
            // (What does not melt is as hot all over, so it takes the longer the less of it is in the heat.)
            float speed = melting ? heater.speed : heater.speed * ObjectHeat.Covered(bounds, heater.radius);
            Count(one, of.Heat, RuptureHeat.Share(heater.temperature, far, heater.radius), speed, melting ? melting.coolTime : ObjectHeat.CoolsIn);
            found.Add(one);
        }

        static void Building(BakedBuilding building, RuptureHeater heater, Vector3 at, List<Reached> found)
        {
            var by = new Dictionary<RuptureMaterial, Reached>();
            foreach (var (m, heat) in Elements(building, heater, at))
            {
                var of = building.structure.physical[building.structure.shapes[building.structure.elements[m].shape].physical];
                if (!of) continue;
                if (!by.TryGetValue(of, out var one)) { by[of] = one = new Reached { what = building, material = of.name }; found.Add(one); }
                Count(one, of.Heat, heat, heater.speed, building.coolTime);
            }
        }

        // For a heater that heats so many times as fast.
        static HeatLimits Sped(HeatLimits limits, float speed)
        {
            limits.seconds /= Mathf.Max(1e-4f, speed);
            return limits;
        }

        static void Count(Reached one, HeatLimits limits, float heat, float speed, float coolTime)
        {
            limits = Sped(limits, speed);
            one.parts++;
            one.hottest = Mathf.Max(one.hottest, limits.After(heat, float.PositiveInfinity, coolTime));
            one.softens = Mathf.Min(one.softens, limits.TimeTo(limits.softens, heat, coolTime));
            one.fails = Mathf.Min(one.fails, limits.TimeTo(one.melts ? limits.melts : limits.fails, heat, coolTime));
        }

        /// <summary>The elements of a building that are in a heat, and how hot it is where they are.</summary>
        internal static IEnumerable<(int element, float heat)> Elements(BakedBuilding building, RuptureHeater heater, Vector3 at)
        {
            Vector3 local = building.transform.InverseTransformPoint(at);
            float reach = heater.radius / Mathf.Max(1e-4f, Mathf.Abs(building.transform.lossyScale.x));
            for (int m = 0; m < building.structure.elements.Length; m++)
            {
                float far = Mathf.Sqrt(building.structure.elements[m].bounds.SqrDistance(local));
                if (far < reach) yield return (m, RuptureHeat.Share(heater.temperature, far, reach));
            }
        }

        /// <summary>What is left of the parts of a building that are in the heat of some heaters.</summary>
        /// <param name="building">The building.</param>
        /// <param name="heaters">The heaters.</param>
        /// <param name="seconds">After how many seconds of it.</param>
        /// <returns>For each element that is in it, the share of its strength it has left.</returns>
        internal static Dictionary<int, float> StrengthLeft(BakedBuilding building, List<RuptureHeater> heaters, float seconds)
        {
            var left = new Dictionary<int, float>();
            foreach (var heater in heaters)
            {
                if (!heater.FindPoint(out var at)) continue;
                foreach (var (m, heat) in Elements(building, heater, at))
                {
                    var of = building.structure.physical[building.structure.shapes[building.structure.elements[m].shape].physical];
                    if (!of) continue;
                    var limits = Sped(of.Heat, heater.speed);
                    float strength = limits.StrengthAt(limits.After(heat, seconds, building.coolTime));
                    left[m] = left.TryGetValue(m, out float other) ? Mathf.Min(other, strength) : strength;
                }
            }

            return left;
        }

        /// <summary>That in a sentence.</summary>
        internal static string Describe(Reached one)
        {
            string parts = one.parts == 1 ? "" : $"{one.parts} parts of ";
            if (float.IsPositiveInfinity(one.softens)) return $"{one.what.name}, {parts}{one.material}: gets to {one.hottest:0} degrees and keeps its strength.";
            string end = one.melts ? "melts" : "nothing is left of its strength";
            string then = float.IsPositiveInfinity(one.fails) ? $"it gets no hotter than {one.hottest:0} degrees" : $"after {one.fails:0.0} s {end}";
            return $"{one.what.name}, {parts}{one.material}: softens after {one.softens:0.0} s, {then}.";
        }
    }
}
