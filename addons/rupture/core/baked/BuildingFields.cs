// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// What a field does to a baked building, part by part: it damages, weakens, heats and loads what it reaches. A column or a wall
    /// is as hot and as weak all over as where the field is strongest in it, a floor or a beam piece by piece. A field that is
    /// smaller than a piece reaches it wherever it touches it (see <see cref="FieldReach"/>).
    /// </summary>
    sealed class BuildingFields
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly PieceStrength strength;
        readonly BuildingBodies bodies;
        readonly PieceDamage damage;
        readonly FieldLoads loads;
        readonly FieldReach reach;
        readonly FieldDrive drive;
        readonly BuildingHeat heater;

        bool changed;                           // what it can carry, or has to, since the loads were last looked at
        int sinceLooked = Wearing.LookAgain;

        /// <summary>Initializes a new instance of the <see cref="BuildingFields"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingFields(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            strength = building.strength;
            bodies = building.bodies;
            damage = building.damage;
            loads = building.fieldLoads;
            reach = building.fieldReach;
            drive = building.fieldDrive;
            heater = building.heater;
        }

        /// <summary>Whether any field has done anything to it.</summary>
        internal bool HasBegun => !loads.IsNone || !strength.byFields.IsNone || !damage.IsNone;

        /// <summary>A field acts on it until its next look.</summary>
        internal void Take(RuptureField field)
        {
            using var perf = RupturePerf.Measure("Baked.Field");
            if (field.load > 0f && pieces.StandingCount > 0) changed |= loads.Take(field);
            if (!field.HurtsParts) return;
            float[] weakened = field.weaken > 0f ? strength.byFields.By(field) : null;
            float size = Mathf.Abs(transform.lossyScale.x);
            for (int m = 0; m < pieces.elementState.Length; m++)
            {
                if (pieces.elementState[m] != ElementStanding && pieces.elementState[m] != ElementBroken) continue;
                var box = structure.elements[m].bounds;
                Vector3 middle = transform.TransformPoint(box.center);
                if (!field.Nears(middle, box.extents.magnitude * size)) continue;
                bool inside = reach.IsInside(field, m);
                if (building.isPreview || !field.IsCovered(inside ? reach.NearestOf(field, m) : middle, transform)) TakeElement(field, m, inside, weakened);
            }

            if (weakened != null) WeakenLoose(field, weakened);
        }

        void TakeElement(RuptureField field, int m, bool inside, float[] weakened)
        {
            var (first, end) = structure.PiecesOf(m);
            float weaken = 0f, temperature = HeatLimits.Cold, seconds = 0f;
            Vector3 swept = Vector3.zero;
            for (int g = first; g < end; g++)
            {
                if (pieces.state[g] != Standing || !field.TryDose(reach.PlaceOf(field, g, inside), out var dose)) continue;
                if (weakened != null && pieces.flat[m]) changed |= strength.byFields.Take(weakened, g, dose.weaken);
                if (dose.temperature > HeatLimits.Cold && pieces.flat[m]) heater.Warm(~g, dose.temperature, dose.seconds);
                weaken = Mathf.Max(weaken, dose.weaken);
                temperature = Mathf.Max(temperature, dose.temperature);
                seconds = Mathf.Max(seconds, dose.seconds);
                Vector3 push = field.CanMove(pieces.mass[g]) ? drive.On(m, dose.push) : Vector3.zero;
                if (dose.passes && push.sqrMagnitude > swept.sqrMagnitude) swept = push;
                if (dose.damage > 0f) damage.Take(g, dose, push);
            }

            if (swept != Vector3.zero) drive.Sweep(m, swept);

            if (pieces.flat[m]) return;
            if (weaken > 0f) for (int g = first; g < end; g++) changed |= strength.byFields.Take(weakened, g, weaken);
            if (temperature > HeatLimits.Cold) heater.Warm(m, temperature, seconds);
        }

        // What is loose already is weaker all over, by what the field does at its middle: it breaks more easily where it lands.
        void WeakenLoose(RuptureField field, float[] weakened)
        {
            foreach (var body in bodies.all)
            {
                if (!body.active || !field.TryDose(body.rb.worldCenterOfMass, out var dose)) continue;
                foreach (int m in body.elements)
                {
                    var (first, end) = structure.PiecesOf(m);
                    for (int g = first; g < end; g++) strength.byFields.Take(weakened, g, dose.weaken);
                }

                foreach (int g in body.pieces) strength.byFields.Take(weakened, pieces.WholeOf(g), dose.weaken);
            }
        }

        /// <summary>Once a step. Returns whether the loads are to be looked at again: at once for the first change, and a few times a second for all that follow.</summary>
        internal bool Step()
        {
            changed |= loads.Step();
            if (++sinceLooked < Wearing.LookAgain || !changed) return false;
            changed = false;
            sinceLooked = 0;
            return true;
        }

        /// <summary>No field has done anything to it.</summary>
        internal void Forget()
        {
            loads.Forget();
            strength.byFields.Forget();
            damage.Forget();
            drive.Forget();
            changed = false;
            sinceLooked = Wearing.LookAgain;
        }
    }
}
