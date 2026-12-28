// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// What gets hot in a baked building loses its strength as its material says, and gives way when it cannot carry what
    /// stands on it any more, or by itself once nothing of its strength is left.
    /// </summary>
    sealed class BuildingHeat
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly PieceHeat heat;
        readonly PieceStrength strength;
        readonly PieceBreaker breaker;

        const float StillWarm = 0.05f;        // degrees over cold: less is forgotten (a step in a flame may give no more than a few tenths)
        /// <summary>The parts that are not cold, by their source.</summary>
        internal readonly List<int> warm = new();
        readonly HashSet<int> isWarm = new();
        int sinceWeakened;
        /// <summary>How hot the hottest of them is, degrees C.</summary>
        internal float hottest = HeatLimits.Cold;

        /// <summary>Initializes a new instance of the <see cref="BuildingHeat"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingHeat(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            heat = building.heat;
            strength = building.strength;
            breaker = building.breaker;
        }

        /// <summary>How hot the standing piece nearest to a point is, degrees C. (World space.)</summary>
        internal float HeatAt(Vector3 point)
        {
            if (heat.of == null) return HeatLimits.Cold;
            Vector3 at = transform.InverseTransformPoint(point);
            float nearest = float.MaxValue, found = HeatLimits.Cold;
            for (int g = 0; g < heat.of.Length; g++)
            {
                if (pieces.state[g] != Standing) continue;
                float far = (pieces.centre[g] - at).sqrMagnitude;
                if (far >= nearest) continue;
                nearest = far;
                found = heat.of[g];
            }
            return found;
        }

        /// <summary>Something hot is at a point for so long: what stands within its reach gets warmer.</summary>
        internal void HeatUp(Vector3 point, float radius, float temperature, float seconds)
        {
            Vector3 at = transform.InverseTransformPoint(point);
            float reach = radius / Mathf.Max(1e-4f, Mathf.Abs(transform.lossyScale.x));
            for (int m = 0; m < pieces.elementState.Length; m++)
            {
                var box = structure.elements[m].bounds;
                float far = box.SqrDistance(at);
                if (far >= reach * reach || (pieces.elementState[m] != ElementStanding && pieces.elementState[m] != ElementBroken)) continue;
                heat.Begin();
                if (BuildingPieces.LiesFlat(box)) WarmPieces(m, at, reach, temperature, seconds);
                else Warm(m, RuptureHeat.Share(temperature, Mathf.Sqrt(far), reach), seconds);
            }
        }

        /// <summary>It is so hot round a part for so long: an element as a whole, or a piece of a floor or a beam (by its source).</summary>
        internal void Warm(int part, float temperature, float seconds)
        {
            heat.Begin();
            int first = pieces.FirstOf(part), end = first + pieces.CountOf(part);
            float hot = heat.LimitsOf(pieces.ElementOf(part)).Warmed(heat.of[first], temperature, seconds);
            for (int g = first; g < end; g++) heat.of[g] = hot;
            if (isWarm.Add(part)) warm.Add(part);
        }

        // A floor or a roof gets hot piece by piece: it is too wide to be as hot all over.
        void WarmPieces(int m, Vector3 at, float reach, float temperature, float seconds)
        {
            var e = structure.elements[m];
            var baked = structure.shapes[e.shape].pieces;
            for (int k = 0; k < baked.Length; k++)
            {
                int g = e.firstPiece + k;
                float away = Geometry.Across(baked[k].bounds, e.toStructure).SqrDistance(at);
                if (pieces.state[g] != Standing || away >= reach * reach) continue;
                Warm(~g, RuptureHeat.Share(temperature, Mathf.Sqrt(away), reach), seconds);
            }
        }

        /// <summary>Once a step: it cools, and what is too hot to hold itself goes. Returns whether the loads are to be looked at again.</summary>
        internal bool Step()
        {
            if (warm.Count == 0) return false;
            float stays = Mathf.Exp(-Time.fixedDeltaTime / Mathf.Max(0.05f, building.coolTime));
            // (How strong it is, is looked at a few times a second: heat is slow, and the loads are followed anew each time.)
            bool look = ++sinceWeakened >= Wearing.LookAgain;
            if (look) sinceWeakened = 0;
            hottest = HeatLimits.Cold;
            bool changed = false;
            int gone = 0;
            for (int i = warm.Count - 1; i >= 0; i--)
            {
                int part = warm[i];
                var limits = heat.LimitsOf(pieces.ElementOf(part));
                bool fails = heat.of[pieces.FirstOf(part)] >= limits.fails && StandsWarm(part);
                changed |= Cool(part, limits, stays, look, out bool cold);
                if (cold) { warm.RemoveAt(i); isWarm.Remove(part); }
                if (fails && gone < Wearing.MostAtOnce && GiveIn(part)) gone++;
            }

            return changed;
        }

        /// <summary>Every part is at once as strong as its heat leaves it: for a preview, in which no time goes by.</summary>
        internal void Weaken()
        {
            foreach (int part in warm) Cool(part, heat.LimitsOf(pieces.ElementOf(part)), 1f, true, out _);
        }

        // A part cools for one step, and has back what that gives it of its strength. Returns whether its loads are to be looked at again.
        bool Cool(int part, HeatLimits limits, float stays, bool look, out bool cold)
        {
            int first = pieces.FirstOf(part), end = first + pieces.CountOf(part);
            float now = HeatLimits.Cold + (heat.of[first] - HeatLimits.Cold) * stays;
            cold = now < HeatLimits.Cold + StillWarm;
            if (cold) now = HeatLimits.Cold;
            hottest = Mathf.Max(hottest, now);
            float left = Mathf.Max(PieceHeat.LeastStrength, limits.StrengthAt(now));
            bool changed = look && Mathf.Abs(left - heat.strength[first]) > 0.004f;
            for (int g = first; g < end; g++)
            {
                heat.of[g] = now;
                if (look || cold) heat.strength[g] = left;
            }

            return changed;
        }

        // Whether any of it stands that heat can bring down.
        bool StandsWarm(int part)
        {
            int first = pieces.FirstOf(part), end = first + pieces.CountOf(part);
            for (int g = first; g < end; g++) if (pieces.state[g] == Standing && (!pieces.grounded[g] || strength.Softened(g))) return true;
            return false;
        }

        // Nothing of its strength is left. False if it had gone already.
        bool GiveIn(int part)
        {
            int before = pieces.StandingCount;
            breaker.Overcome(part);
            return pieces.StandingCount < before;
        }

        /// <summary>It is cold, and as strong as it was built.</summary>
        internal void Forget()
        {
            heat.of = heat.strength = null;
            warm.Clear(); isWarm.Clear();
            sinceWeakened = 0;
            hottest = HeatLimits.Cold;
        }
    }
}
