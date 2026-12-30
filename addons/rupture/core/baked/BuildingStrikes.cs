// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>What weapons and bodies do to a baked building: strike it, blow pieces out, or saw and cut through it.</summary>
    sealed class BuildingStrikes
    {
        const float Touch = 0.05f;      // m, round the point of a blow
        const float Block = 0.5f;       // of its box: what fills at least this much of it is a block, no shard
        const float IntoSteel = 0.05f;  // of a blast: what bends the steel round it

        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly PieceBreaker breaker;
        readonly PieceReach reached;
        readonly RubbleMemory memory;
        readonly PieceCracks cracked;
        readonly PieceBends bends;

        /// <summary>Initializes a new instance of the <see cref="BuildingStrikes"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingStrikes(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            pieces = building.pieces;
            bodies = building.bodies;
            breaker = building.breaker;
            reached = building.reached;
            memory = building.memory;
            cracked = building.cracked;
            bends = building.bends;
        }

        /// <summary>A body strikes: what it reaches comes loose, and it pays for that. False: it breaks nothing.</summary>
        internal bool Strike(Rigidbody striker, Vector3 point, float closingSpeed, float strikerRadius)
        {
            if (!striker) return false;
            if (closingSpeed < (strikerRadius > building.bluntAbove ? building.bluntMinSpeed : building.minStrikeSpeed))
            {
                Knock(point, 0.5f * striker.mass * closingSpeed * closingSpeed);
                bends.Struck(point, striker.linearVelocity, 0.5f * striker.mass * closingSpeed * closingSpeed, Mathf.Min(strikerRadius, building.maxStrikeReach));
                return false;
            }

            Vector3 v = striker.linearVelocity;
            float energy = 0.5f * striker.mass * closingSpeed * closingSpeed;
            if (strikerRadius <= BulletFlight.Widest) return Shoot(striker, point, energy, strikerRadius);
            // A blow opens what its energy can break, and at least the striker's own width, but never more than
            // maxStrikeReach: a striker's "radius" can be a whole vehicle's, and a hull nosing into a wall breaks
            // the wall where it touches it, not the building.
            // A blunt striker (a vehicle's hull, wider than bluntAbove) does not punch through like a ball: it
            // bears on a broad face, breaks only where it touches and pays several times over for it.
            bool blunt = strikerRadius > building.bluntAbove;
            float radius = blunt ? building.bluntReach : Opens(energy, strikerRadius);
            // (It reaches in as far as it goes in this step, but never past what it struck.)
            float freed = BreakOut(point + Vector3.ClampMagnitude(v * Time.fixedDeltaTime, radius), radius, v * building.strikeCarry + Vector3.up * building.strikeLift, striker, building.strikeSpread, energy);
            bends.Struck(point, v, energy, radius);
            if (freed <= 0f) return false;
            // The striker pays for what it broke: the momentum it handed to the pieces, and the energy it took to
            // break them out (their volume times what their material takes to shatter). So a ball goes on through,
            // a little slower, and a vehicle that rams a wall is slowed by every bite until it is only pushing.
            float keep = Mathf.Max(0.5f, 1f - building.strikeCarry * building.strikeCarryCost * freed / (striker.mass + freed));
            if (building.strikeEnergyCost > 0f && reached.all.Count > 0)
            {
                float spent = reached.PriceOfAll(freed) * (blunt ? building.bluntEnergyCost : 1f);
                float speed2 = v.sqrMagnitude;
                float left2 = Mathf.Max(0f, speed2 - 2f * spent / Mathf.Max(1f, striker.mass));
                keep = Mathf.Min(keep, Mathf.Sqrt(left2 / Mathf.Max(1e-4f, speed2)));
            }
            striker.linearVelocity = v * Mathf.Max(0.2f, keep);
            return true;
        }

        // How far round it a blow opens what it strikes, m.
        float Opens(float energy, float strikerRadius) => Mathf.Min(building.maxStrikeReach, Mathf.Max(strikerRadius * 1.1f, 0.35f * Mathf.Pow(energy / 1e5f, 1f / 3f)));

        // One as small as a bullet breaks the part it hits, not what is beside it, and of that only what its energy pays for: a window
        // goes and the wall round it stays, and a spent round that drops against a wall breaks nothing. What it does break goes to
        // fragments. (What it does not break it marks, and the mark cracks that.)
        bool Shoot(Rigidbody striker, Vector3 point, float energy, float strikerRadius)
        {
            Vector3 v = striker.linearVelocity;
            float radius = Opens(energy, strikerRadius);
            bends.Struck(point, v, energy, radius);
            memory.Wake(point, Touch, energy);
            int hit = reached.At(point, Touch);
            if (hit < 0) return false;
            reached.OfOneElement(hit, point, radius);
            reached.KeepAffordable(point, energy, 1f, hit);
            if (reached.all.Count == 0) return false;
            float mass = 0f;
            foreach (int g in reached.all) mass += pieces.mass[g];
            // It pays for the fragments and for its own way through, and flies on with what is left of its energy.
            float spent = reached.PriceOfAll(mass) + (building.strikeEnergyCost * reached.ToBore(hit, strikerRadius));
            striker.linearVelocity = v * Mathf.Sqrt(Mathf.Clamp01(1f - (spent / energy)));
            // (It hands over no more momentum than it had.)
            Vector3 thrown = v * Mathf.Min(building.strikeCarry, striker.mass / (striker.mass + mass));
            var how = Loosening.Struck(thrown);
            (how.allDebris, how.fastest, how.spread) = (true, v.magnitude, building.strikeSpread);
            breaker.Loosen(reached.all, point, how, thrown, building.crunch);
            return true;
        }

        // A blow too slow to break anything out: it cracks what it lands on.
        void Knock(Vector3 point, float energy)
        {
            if (!building.showCracks) return;
            reached.Round(point, Touch);
            int nearest = -1;
            float best = float.PositiveInfinity;
            Vector3 at = transform.InverseTransformPoint(point);
            foreach (int g in reached.all)
            {
                float far = (pieces.centre[g] - at).sqrMagnitude;
                if (pieces.state[g] != Standing || far >= best) continue;
                best = far;
                nearest = g;
            }

            if (nearest >= 0) cracked.Knocked(nearest, energy, at);
        }

        /// <summary>
        /// Every piece within reach of a point comes loose with a velocity, each up to so many degrees off it. A loose piece breaks again only as
        /// far as the energy, J, pays for that. Returns their mass, kg.
        /// </summary>
        internal float BreakOut(Vector3 point, float radius, Vector3 velocity, Rigidbody striker, float spread, float energy = float.PositiveInfinity)
        {
            memory.Wake(point, radius);
            reached.Round(point, radius);
            // (A striker touches many things in one step. What the first touch broke loose is not broken again, and paid for again, by the next.)
            if (striker) reached.DropLoose(energy);
            if (reached.all.Count == 0) return 0f;
            breaker.WholeElements(reached.all);
            // (Never less than the pieces with a body of their own are given.)
            var how = Loosening.Struck(velocity);
            how.striker = striker;
            how.fastest = striker ? Mathf.Max(striker.linearVelocity.magnitude, velocity.magnitude) : 0f;
            how.spread = spread;
            return breaker.Loosen(reached.all, point, how, velocity, building.crunch);
        }

        /// <summary>Takes away every piece within a radius of a point. Returns their mass, kg.</summary>
        internal float RemoveRound(Vector3 point, float radius)
        {
            memory.Wake(point, radius);
            reached.Round(point, radius);
            float mass = breaker.Free(reached.all, point, new Loosening { remove = true });
            if (reached.all.Count > 0) building.TellBroke(reached.all.Count, point);
            return mass;
        }

        /// <summary>Frees what the blast reaches and throws it outward itself (it does not report the explosion).</summary>
        internal float BlastRound(Vector3 point, float energy, float radius)
        {
            memory.Wake(point, radius);
            reached.Round(point, radius);
            if (reached.all.Count == 0) return 0f;
            float mass = 0f;
            foreach (int g in reached.all) mass += pieces.mass[g];
            float speed = RuptureBlast.ThrowSpeed(energy, mass);
            Vector3 middle = transform.TransformPoint(pieces.centre[reached.all[0]]);
            breaker.Loosen(reached.all, point, new Loosening { outward = speed }, Vector3.up * (speed * 0.3f), building.crunch + 10);
            bends.Struck(point, middle - point, energy * IntoSteel, radius * 0.7f);
            return mass;
        }

        /// <summary>Saws everything inside a box to rubble. Returns its mass, kg.</summary>
        /// <param name="centre">The middle of the box, in the world.</param>
        /// <param name="rotation">How it is turned.</param>
        /// <param name="halfExtents">Half its size, m.</param>
        internal float SawBox(Vector3 centre, Quaternion rotation, Vector3 halfExtents)
        {
            Reach(centre, rotation, halfExtents, false);
            return TakeOut(centre);
        }

        /// <summary>A blade goes through it: it leaves a slot in what it can saw, or takes out whole what it touches. Returns the mass that goes, kg.</summary>
        internal float SawnBy(in BladeCut cut)
        {
            Reach(cut.Centre, cut.Rotation, cut.HalfExtents, true);
            float sawn = cut.Blade.wholePieces ? 0f : building.saw.Cut(reached.all, cut);
            return sawn + TakeOut(cut.Centre);
        }

        // Finds the pieces a box passes through.
        void Reach(Vector3 centre, Quaternion rotation, Vector3 halfExtents, bool blade)
        {
            float radius = halfExtents.magnitude;
            memory.Wake(centre, radius);
            reached.Round(centre, radius);
            Quaternion inverse = Quaternion.Inverse(rotation);
            // Of what the box's sphere reaches, the pieces the box passes through: a piece is cut when the box
            // comes within about half the piece's own size of its middle. (Taking only pieces whose middle lay
            // inside a thin slot, a blade cut next to nothing and the vehicle stood against the wall.)
            reached.all.RemoveAll(g =>
            {
                Transform on = pieces.state[g] >= 0 ? bodies.all[pieces.state[g]].transform : transform;
                Vector3 at = on.TransformPoint(pieces.centre[g]);
                if (blade && Through(g, on, centre, inverse, halfExtents)) return false;
                Vector3 local = inverse * (at - centre);
                float half = 0.45f * Mathf.Pow(pieces.mass[g] / Mathf.Max(1f, pieces.MatterOf(pieces.elementOf[g]).density), 1f / 3f);
                return Mathf.Abs(local.x) > halfExtents.x + half || Mathf.Abs(local.y) > halfExtents.y + half || Mathf.Abs(local.z) > halfExtents.z + half;
            });
        }

        float TakeOut(Vector3 centre)
        {
            if (reached.all.Count == 0) return 0f;
            // What a blade cuts does not vanish and does not become blocks in the vehicle's way: it falls as rubble.
            float mass = breaker.Free(reached.all, centre, Loosening.Sawn);
            building.TellBroke(reached.all.Count, centre);
            return mass;
        }

        // Whether a box goes through a piece that is a block, wherever that is. (A shard fills little of its own box: that says nothing of it.)
        bool Through(int g, Transform on, Vector3 centre, Quaternion inverse, Vector3 halfExtents)
        {
            var box = pieces.BoundsOf(g);
            Matrix4x4 place = building.structure.elements[pieces.elementOf[g]].toStructure;
            Vector3 size = box.size;
            float full = size.x * size.y * size.z * Mathf.Abs(place.determinant) * pieces.MatterOf(pieces.elementOf[g]).density;
            if (pieces.mass[g] < Block * full) return false;
            Vector3 off = inverse * (on.TransformPoint(place.MultiplyPoint3x4(box.center)) - centre), reach = halfExtents;
            for (int i = 0; i < 3; i++)
            {
                Vector3 edge = Vector3.zero;
                edge[i] = box.extents[i] * 0.95f;
                reach += Geometry.Abs(inverse * on.TransformVector(place.MultiplyVector(edge)));
            }

            return Mathf.Abs(off.x) <= reach.x && Mathf.Abs(off.y) <= reach.y && Mathf.Abs(off.z) <= reach.z;
        }

        /// <summary>Cuts everything a beam sweeps through to rubble. Returns its mass, kg.</summary>
        internal float SliceAlong(in Fan fan)
        {
            using var perf = RupturePerf.Measure("Baked.Slice");
            memory.Wake(fan);
            reached.Along(fan);
            if (reached.all.Count == 0) return 0f;
            Vector3 middle = Vector3.zero;
            foreach (int g in reached.all) middle += (pieces.state[g] >= 0 ? bodies.all[pieces.state[g]].transform : transform).TransformPoint(pieces.centre[g]);
            middle /= reached.all.Count;
            // As with a saw's kerf: it drops as rubble, it is not thrown and does not vanish.
            float mass = breaker.Free(reached.all, middle, Loosening.Sawn);
            building.TellBroke(reached.all.Count, middle);
            return mass;
        }
    }
}
