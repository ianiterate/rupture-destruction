// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // What it does with loose things: it pushes them, holds them, and sets settled rubble moving.
    public partial class RuptureField
    {
        const float Grip = 0.6f;        // how hard rubble holds on to what it lies on, as a share of what presses it down

        readonly LooseBodies loose = new();
        readonly FieldHold holding = new();
        readonly FieldWake waking = new();

        bool Moves => outward != 0f || forward != 0f || spin != 0f || lift != 0f;

        bool MovesLoose => Moves || shake > 0f;

        // What it pushes something loose with at full strength, m/s2.
        Vector3 Push(in FieldPlace place) => place.outward * outward + place.along * forward + place.round * spin + Vector3.up * lift;

        bool IAirflow.Push(Vector3 at, Vector3 velocity, float time, out Vector3 push)
        {
            push = Vector3.zero;
            if (!movesDust || !Moves || time < began || time > ended || !zone.Find(at, out var place)) return false;
            float strength = Strength(at, place, time - began, Time.fixedDeltaTime);
            push = Push(place) * strength;
            return strength > 0f;
        }

        // How strongly it acts on a body in this step, 0 where it does not, and what that place is to it.
        float Reaches(Rigidbody body, out FieldPlace place)
        {
            Vector3 at = body.worldCenterOfMass;
            if (!zone.Find(at, out place)) return 0f;
            float strength = Strength(at, place, Age, Time.fixedDeltaTime);
            return strength > 0f && Touches(body.gameObject) && !Cover.Between(place.source, at, shieldedBy, null, body) ? strength : 0f;
        }

        /// <summary>Whether it acts on a body in this step.</summary>
        internal bool Reaches(Rigidbody body) => Reaches(body, out _) > 0f;

        // One step of it. Returns how many bodies it moved or held.
        int Move()
        {
            holding.Follow(this);
            if (!hold && !MovesLoose) return 0;
            var (centre, half, turn) = zone.Round();
            int count = 0;
            foreach (var body in loose.In(centre, half, turn, affects, heaviest))
            {
                float strength = Reaches(body, out var place);
                if (strength <= 0f) continue;
                if (hold) { holding.Take(body); continue; }
                Vector3 pushed = Pushed(place, strength);
                // (Shaken less than it holds on to what it lies on, what sleeps sleeps on.)
                if (!Moves && body.IsSleeping() && !Slides(pushed)) continue;
                body.AddForce(pushed, ForceMode.Acceleration);
                count++;
            }

            if (hold) return holding.Count;
            return wakesRubble ? count + Wake() : count;
        }

        // What it does to something loose, m/s2. (Shaken, the ground goes one way under it: seen from the ground, it goes the other.)
        Vector3 Pushed(in FieldPlace place, float strength)
        {
            Vector3 pushed = Push(place) * strength;
            return shake > 0f ? pushed - Shaking(place, strength, Age) : pushed;
        }

        // Settled rubble that it pushes harder than its weight holds it goes along. Returns how much of it does.
        int Wake()
        {
            foreach (var part in loose.settled)
            {
                float strength = Reaches(part.rb, out var place);
                if (strength <= 0f) continue;
                Vector3 pushed = Pushed(place, strength);
                if (Slides(pushed)) waking.Add(part, place.off, pushed * Time.fixedDeltaTime);
            }

            return waking.Step();
        }

        static bool Slides(Vector3 pushed)
        {
            float pressed = -Physics.gravity.y - pushed.y;
            return pressed <= 0f || new Vector2(pushed.x, pushed.z).magnitude > Grip * pressed;
        }

        void LetGo()
        {
            holding.LetGo();
            waking.Forget();
        }

        /// <summary>Whether a field may yet set rubble moving that lies somewhere: then it may not become part of the ground there.</summary>
        /// <param name="at">Where it lies, world space.</param>
        internal static bool MayWake(Vector3 at)
        {
            foreach (var field in turns.All)
                if (field.wakesRubble && field.MovesLoose && !field.hold && field.zone.Find(at, out _)) return true;
            return false;
        }
    }
}
