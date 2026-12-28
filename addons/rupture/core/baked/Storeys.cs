// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>Whether each storey of a baked building carries what is above it, and what happens where one does not.</summary>
    sealed class Storeys
    {
        const float Leans = 0.15f;      // m, off the middle of what holds it: from there on what comes down goes over to that side

        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly Dice cracks;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly BuildingLevels levels;
        readonly PieceStrength strength;
        readonly BuildingDebris debris;
        readonly Connectivity connectivity;
        readonly PieceBreaker breaker;
        readonly PartStrains strains;
        readonly BuildingPushes pushes;
        readonly Footing footing;
        readonly GivingWay givingWay;
        readonly Toppling toppling;

        // What a look at a level has found: how near it is to giving way, and how what stands above it goes.
        struct Verdict
        {
            public int level;      // -1: none gives way
            public float height;   // of its plane, m
            public Vector2 lean;   // from the middle of what still holds it towards the middle of its load
            public bool pushed;    // it would stand but for what pushes it over
            public float bears;    // the share of what its joints can take that they have to
            public float ratio;    // the same with what tips counted as too much: over 1 it gives way
        }

        /// <summary>The pieces of the storey that goes.</summary>
        readonly List<int> crushed = new();

        /// <summary>Initializes a new instance of the <see cref="Storeys"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal Storeys(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            cracks = building.cracks;
            pieces = building.pieces;
            links = building.links;
            levels = building.levels;
            strength = building.strength;
            debris = building.debris;
            connectivity = building.connectivity;
            breaker = building.breaker;
            strains = building.strains;
            pushes = building.pushes;
            footing = building.footing;
            givingWay = building.givingWay;
            toppling = building.toppling;
        }

        /// <summary>
        /// Level by level, from the top: does what still joins the building across this level carry what stands above it? If the
        /// weight above is more than the joints can take, they crush. If its centre of mass is no longer over them, it tips. Either
        /// way those joints give way. Returns whether any did. (One level a step, the worst: what it cuts off falls first.)
        /// </summary>
        internal bool Solve()
        {
            using var perf = RupturePerf.Measure("Baked.SolveLoads");
            if (givingWay.failing.Count > 0 && givingWay.StoreyGoing) return false;   // (CutLevel asks again)
            levels.Weigh();
            pushes.GatherLanded();
            connectivity.pendingArm = Vector3.zero;
            Verdict found = FindWeakest();
            if (found.level < 0) return false;
            if (found.pushed) toppling.TipOver(found.level, found.lean, found.height);
            else LetStoreyGo(found);
            return true;
        }

        // The storey that gives way.
        Verdict FindWeakest()
        {
            Verdict worst = new Verdict { level = -1, ratio = 1f };
            float above = 0f, most = 0f, weakest = 0f;
            Vector2 moment = Vector2.zero;
            int mostLevel = -1;
            for (int k = levels.across.Length - 1; k >= 1; k--)
            {
                above += levels.mass[k]; moment += levels.moment[k];
                foreach (var (level, weight, at) in pushes.landed) if (level == k) { above += weight; moment += at * weight; }
                if (above <= 0f || !TryJudge(k, above, moment, out Verdict found)) continue;
                if (found.ratio > most) { most = found.ratio; mostLevel = k; }
                if (building.strain && found.bears > weakest) { weakest = found.bears; LeanOver(found.lean, k); }
                if (GoesBefore(found, worst)) worst = found;
            }

            if (building.strain) return worst;
            strains.stress = most;
            strains.stressHeight = mostLevel < 0 ? 0f : levels.HeightInWorld(levels.foot + mostLevel * building.levelHeight);
            return worst;
        }

        // (Pushed over, all of it goes that can: at the lowest storey that tips.)
        static bool GoesBefore(Verdict one, Verdict other) => one.ratio > other.ratio || (one.pushed && other.pushed);

        // Whether a level can carry what stands above it, given its weight and moment. False when nothing joins across there: what is above is cut off already.
        bool TryJudge(int level, float above, Vector2 moment, out Verdict found)
        {
            found = new Verdict { level = level, height = levels.foot + level * building.levelHeight };
            float capacity = footing.FindSupports(level);
            if (footing.supports.Count == 0) return false;
            Vector2 centre = moment / above;
            if (pushes.felt.Count > 0) centre += pushes.TurnedOver(found.height) / above;
            // Crushing: it has lost more of its joints than its safety allows for the load it has left.
            float load = above / Mathf.Max(1f, levels.intactAbove[level]), left = capacity / Mathf.Max(1f, levels.intactCapacity[level]);
            found.bears = load / Mathf.Max(1e-4f, left * building.safety);
            // (With strain on, every part answers for its own load: what is left to ask of a storey is whether it tips.)
            found.ratio = building.strain ? 0f : found.bears;
            if (found.ratio <= 1f && !footing.Over(centre, building.tippingMargin))
            {
                found.pushed = pushes.felt.Count > 0 && footing.Over(moment / above, building.tippingMargin);
                found.ratio = 1.5f;
            }

            found.lean = centre - footing.Held();
            return true;
        }

        // A storey is crushed: what stood in it comes loose, so the part above really drops (left in place, it would only sit down on it).
        void LetStoreyGo(Verdict found)
        {
            BreakAcross(found.level);
            crushed.Clear();
            for (int g = 0; g < pieces.state.Length; g++)
                if (pieces.state[g] == Standing && levels.of[g] == found.level && (!pieces.grounded[g] || strength.Softened(g))) crushed.Add(g);
            Vector3 lean = found.lean.magnitude > Leans ? new Vector3(found.lean.x, 0f, found.lean.y) : Vector3.zero;
            if (building.giveWayTime > 0f)
            {
                FailStorey(found.level, lean, found.height);
                return;
            }

            if (crushed.Count > 0) breaker.Loosen(crushed, transform.TransformPoint(pieces.MiddleOf(crushed)), Loosening.Overloaded, Vector3.down, building.crunch);
            // The part above starts to turn over the side it has lost (see Connectivity): a tower falls towards its wound.
            if (lean == Vector3.zero) return;
            connectivity.pendingLean = LeanRate(lean);
            connectivity.pendingLeanHeight = levels.HeightInWorld(found.height);
        }

        // The seam a storey gives way along: its joints break (or go with the storey, see GiveWay), and it sheds small debris.
        void BreakAcross(int level)
        {
            int shed = 0;
            foreach (int i in levels.across[level])
            {
                if (!links.Joins(i)) continue;
                if (shed++ % 6 == 0 && shed < 120)
                    debris.Crunch(transform.TransformPoint(links.point[i]), Vector3.zero, pieces.elementOf[links.a[i]], 3, 0f);   // nothing came loose yet: a crack, not a break
                if (building.giveWayTime <= 0f) connectivity.CutJoint(i);
            }
        }

        // With strain on, its parts go one after another: what stands above has begun to turn over the side that went first
        // by the time the last of them lets go (see Connectivity).
        void LeanOver(Vector2 lean, int level)
        {
            connectivity.pendingLean = lean.magnitude > Leans ? LeanRate(new Vector3(lean.x, 0f, lean.y)) : Vector3.zero;
            connectivity.pendingLeanHeight = levels.HeightInWorld(levels.foot + level * building.levelHeight);
        }

        // How fast and which way what stands above a storey starts to turn, for how far its weight lies from what held it.
        Vector3 LeanRate(Vector3 lean) => lean == Vector3.zero ? lean : transform.TransformDirection(lean).normalized * Mathf.Clamp(lean.magnitude * 0.06f, 0.04f, 0.18f);

        // The storey goes from the side it was hurt on: the one what is above it leans to.
        void FailStorey(int level, Vector3 lean, float height)
        {
            Vector3 middle = crushed.Count > 0 ? pieces.MiddleOf(crushed) : structure.bounds.center;
            Vector3 hurt = lean != Vector3.zero ? -lean.normalized : Quaternion.AngleAxis(cracks.Next() * 360f, Vector3.up) * Vector3.right;
            givingWay.TearEdges(crushed, level, middle, hurt);
            GivingWay.Failing f = givingWay.GiveWay(crushed, middle, hurt, false, building.giveWayTime, Loosening.GivesWay);
            f.level = level;
            f.lean = LeanRate(lean);
            f.leanHeight = levels.HeightInWorld(height);
        }
    }
}
