// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// How a baked building answers an earthquake (see <see cref="RuptureField.shake"/>). It swings at a rate of its own, a tall one
    /// slower than a low one, and most when the ground shakes at that rate. As it swings, every storey pulls sideways at what
    /// carries it: by its weight, and the more the higher it is. Nothing of that is seen: what counts is what gives way.
    /// </summary>
    sealed class BuildingSway
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BuildingPieces pieces;
        readonly BuildingLevels levels;
        readonly PartStrains strains;

        const float Softness = 0.05f;           // s, that a swing of a building of 1 m takes; to the power below: 0.3 s for 10 m, 0.8 s for 40 m
        const float Taller = 0.75f;
        const float Damping = 0.1f;             // of what would keep it from swinging at all: it cracks and rubs as it goes
        const float Slight = 0.01f;             // of its weight: pulled less than this it stands still
        const float More = 1.05f;               // than it has withstood: then it is looked at again
        const float Turn = 40f;                 // about (2 pi) squared: from how long a swing takes to how fast it goes
        const int Ways = 8;

        Vector2 pull, change;                   // how hard it is pulled as it swings, m/s2, and how fast that changes (its own space)
        Vector2 felt;                           // the same at the end of its last swing: that is what its parts have to stand
        bool grows, looked;
        readonly float[] withstood = new float[Ways];   // the hardest it was pulled so far each way
        int stood;                              // pieces, when that was
        float swing;                            // how long one swing to and fro takes, s

        /// <summary>Initializes a new instance of the <see cref="BuildingSway"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingSway(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            pieces = building.pieces;
            levels = building.levels;
            strains = building.strains;
        }

        /// <summary>Whether it stands still.</summary>
        internal bool IsStill { get; private set; } = true;

        /// <summary>Once a step. Returns whether the building is to be looked at again: it was pulled harder than it has withstood, or it stands still again.</summary>
        internal bool Step()
        {
            Vector3 ground = RuptureField.ShakingOf(building, Foot);
            if (IsStill && ground == Vector3.zero) return false;
            if (IsStill) Measure();
            IsStill = false;
            Vector2 before = pull;
            Swing(ground, Time.fixedDeltaTime);
            bool grew = grows;
            grows = pull.sqrMagnitude > before.sqrMagnitude;
            if (ground == Vector3.zero && Rests()) return ComesToRest();
            return grew && !grows && Withstands(before);
        }

        /// <summary>Without playing: it is pulled as hard as some fields will have pulled it by some time after they began.</summary>
        internal void Foresee(IReadOnlyList<RuptureField> by, float seconds)
        {
            Forget();
            Measure();
            Vector3 foot = Foot;
            float step = Time.fixedDeltaTime;
            Vector2 hardest = Vector2.zero;
            for (int i = 0; i * step < seconds; i++)
            {
                Vector3 ground = Vector3.zero;
                foreach (var field in by) ground += field.GroundAt(foot, i * step);
                Swing(ground, step);
                if (pull.sqrMagnitude > hardest.sqrMagnitude) hardest = pull;
            }

            felt = hardest.magnitude > Slight * BakedBuilding.Pull ? hardest : Vector2.zero;
        }

        // Where it stands on the ground, in the world.
        Vector3 Foot
        {
            get
            {
                Vector3 middle = building.structure.bounds.center;
                return transform.TransformPoint(new Vector3(middle.x, levels.foot, middle.z));
            }
        }

        // A weight on a spring that is pushed evenly for a step, worked out exactly: whatever the step, it does not run away.
        void Swing(Vector3 shaking, float time)
        {
            Vector3 local = transform.InverseTransformDirection(shaking);
            Vector2 ground = new(local.x, local.z);
            float rate = 2f * Mathf.PI / swing, slows = Damping * rate, turns = rate * Mathf.Sqrt(1f - Damping * Damping);
            float left = Mathf.Exp(-slows * time), sin = Mathf.Sin(turns * time), cos = Mathf.Cos(turns * time);
            // (Shaken one way, it is pulled the other.)
            Vector2 off = pull + ground, was = change;
            pull = (off * cos + (was + off * slows) * (sin / turns)) * left - ground;
            change = (was * cos - (off * (rate * rate) + was * slows) * (sin / turns)) * left;
        }

        // The end of a swing: what stands now has to stand that. Returns whether that is news.
        bool Withstands(Vector2 most)
        {
            if (stood != pieces.StandingCount) Measure();
            float hard = most.magnitude;
            felt = hard > Slight * BakedBuilding.Pull ? most : Vector2.zero;
            if (felt == Vector2.zero) return false;
            int way = Mathf.FloorToInt((Mathf.Atan2(most.y, most.x) / (2f * Mathf.PI) + 1f) * Ways) % Ways;
            if (strains.overloaded.Count == 0 && hard <= withstood[way] * More) return false;
            withstood[way] = Mathf.Max(withstood[way], hard);
            return looked = true;
        }

        bool Rests() => (pull.sqrMagnitude + change.sqrMagnitude * (swing * swing / Turn)) < Slight * Slight * BakedBuilding.Pull * BakedBuilding.Pull;

        bool ComesToRest()
        {
            bool last = looked;
            Forget();
            return last;
        }

        // How tall it stands says how slowly it swings. What it withstood it withstood with parts that may be gone.
        void Measure()
        {
            levels.Weigh();
            int top = levels.mass.Length - 1;
            while (top > 0 && levels.mass[top] <= 0f) top--;
            float tall = Mathf.Min((top + 1) * building.levelHeight, building.structure.bounds.size.y);
            swing = Softness * Mathf.Pow(Mathf.Max(1f, tall), Taller);
            stood = pieces.StandingCount;
            System.Array.Clear(withstood, 0, Ways);
        }

        /// <summary>Adds what every storey pushes with to all that pushes the building.</summary>
        /// <param name="to">Per push: at what height, how hard it turns the building over and how hard its columns feel it, kg.</param>
        internal void PushWith(List<(float height, Vector2 push, Vector2 hit)> to)
        {
            if (felt == Vector2.zero) return;
            // (Over again so soon, it does not get far in turning the building over: like a blow, it counts by the momentum it gives.)
            float turns = Mathf.Min(1f, swing / (Mathf.PI * building.BlowTime));
            for (int k = 0; k < levels.mass.Length; k++)
            {
                if (levels.mass[k] <= 0f) continue;
                Vector2 pushes = felt * (Share(k) / BakedBuilding.Pull);
                to.Add((MiddleOf(k), pushes * turns, pushes));
            }
        }

        /// <summary>How hard all that stands above a height pushes sideways at what carries it there, kg.</summary>
        internal float PushAbove(float height)
        {
            if (felt == Vector2.zero) return 0f;
            float all = 0f;
            for (int k = 0; k < levels.mass.Length; k++) if (MiddleOf(k) > height) all += Share(k);
            return all * felt.magnitude / BakedBuilding.Pull;
        }

        float MiddleOf(int level) => levels.foot + (level + 0.5f) * building.levelHeight;

        // The share of a storey in all that the building weighs, kg: by its weight times how high it is.
        float Share(int level)
        {
            float all = 0f, arm = 0f;
            for (int k = 0; k < levels.mass.Length; k++) { all += levels.mass[k]; arm += levels.mass[k] * (k + 0.5f); }
            return arm > 0f ? all * levels.mass[level] * (level + 0.5f) / arm : 0f;
        }

        /// <summary>Nothing has shaken it.</summary>
        internal void Forget()
        {
            pull = change = felt = Vector2.zero;
            grows = looked = false;
            IsStill = true;
        }
    }
}
