// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Jobs;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// Every column, wall and floor of a baked building carries its own load. What is taken away leaves its load to the parts
    /// round it; one that carries more than it can wears down, cracks and gives way, and so on.
    /// </summary>
    sealed class BuildingStrain : System.IDisposable
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLevels levels;
        readonly PieceStrength strength;
        readonly BuildingDebris debris;
        readonly PieceCracks cracked;
        readonly PieceBends bends;
        readonly PieceBreaker breaker;
        readonly PartStrains strains;
        readonly BuildingPushes pushes;
        readonly Toppling toppling;
        readonly StrainParts strainParts;
        readonly BendSpans spans;
        readonly StrainJoints joints;
        readonly WholeLoads wholeLoads;
        readonly StrainLoads loads;
        readonly SpanSnapping snapping;

        float[] elementWear, pieceWear;
        /// <summary>Whether to ask again, and whether something heavy lies on what stands.</summary>
        internal bool dirty, lying;
        int sinceAsked;
        StrainSolver solver;
        double[] pieceSag;

        /// <summary>Initializes a new instance of the <see cref="BuildingStrain"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingStrain(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            levels = building.levels;
            strength = building.strength;
            debris = building.debris;
            cracked = building.cracked;
            bends = building.bends;
            breaker = building.breaker;
            strains = building.strains;
            pushes = building.pushes;
            toppling = building.toppling;
            strainParts = building.strainParts;
            spans = building.spans;
            joints = building.joints;
            wholeLoads = building.wholeLoads;
            loads = building.loads;
            snapping = building.snapping;
        }

        /// <summary>What the standing part nearest to a point carries, as a share of the most it can. (World space.)</summary>
        internal float Near(Vector3 point)
        {
            if (!building.strain || !strains.IsReady) return 0f;
            FollowUneven();
            Vector3 at = transform.InverseTransformPoint(point);
            float nearest = float.MaxValue, found = 0f;
            for (int m = 0; m < pieces.elementState.Length; m++)
            {
                var e = structure.elements[m];
                float far = e.bounds.SqrDistance(at);
                if (far >= nearest || !TryStrainOf(m, out float carries)) continue;
                nearest = far;
                found = carries;
            }
            return found;
        }

        /// <summary>What an element carries, as a share of the most it can: of a broken one the worst of its pieces. False if none of it stands.</summary>
        internal bool TryStrainOf(int m, out float carries)
        {
            carries = 0f;
            if (!building.strain || !strains.IsReady) return false;
            FollowUneven();
            if (pieces.elementState[m] == ElementStanding && !pieces.flat[m]) { carries = strains.elementStrain[m]; return true; }
            if (pieces.elementState[m] != ElementBroken && pieces.elementState[m] != ElementStanding) return false;
            bool any = false;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++)
                if (pieces.state[g] == Standing) { any = true; carries = Mathf.Max(carries, strains.pieceStrain[g]); }
            if (any && building.bending && spans.elementBendWhole != null) carries = Mathf.Max(carries, spans.elementBend[m]);
            return any;
        }

        // Uneven was changed: a whole building has its new shares at once, any other when it is next worked out.
        void FollowUneven()
        {
            if (Mathf.Approximately(building.uneven, strains.unevenOfWhole)) return;
            wholeLoads.Weigh();
            if (pieces.StandingCount == structure.pieceCount && !lying) wholeLoads.Take();
            else dirty = true;
        }

        /// <summary>Once a step: what was worked out since the last one is read, and what carries too much wears.</summary>
        internal void Step()
        {
            if (!strainParts.HasBegun) wholeLoads.Begin();
            if (!strains.IsReady)
            {
                // Nothing hurts it yet: take the loads of the whole building when they are there. A blow waits for them.
                if (!dirty && !wholeLoads.IsThere) return;
                wholeLoads.Finish();
            }
            FollowUneven();
            elementWear ??= new float[structure.elements.Length];
            pieceWear ??= new float[structure.pieceCount];
            ReadIfAsked();
            if (strains.overloaded.Count > 0) Wear();
            if (spans.overbent.Count > 0) snapping.Wear();
        }

        /// <summary>Asked at the end of a step and read at the start of the next, always: the same blows bring it down the same way.</summary>
        internal void Follow()
        {
            // (What only lies there is looked at again a few times a second, for it slides and splits.)
            if (lying && ++sinceAsked >= Wearing.LookAgain) dirty = true;
            if (!dirty || pieces.StandingCount == 0) return;
            // (A blow in the first moments of a level waits for the loads of the whole building in this very step. Taken in the
            // next, whether it counts now or one step later would hang on how fast the computer is.)
            wholeLoads.Finish();
            dirty = pushes.GatherLanded();
            lying = pushes.landed.Count > 0 || pushes.isStruck;
            sinceAsked = 0;
            Ask();
        }

        /// <summary>Works out, beside the game, what everything that still stands carries now.</summary>
        internal void Ask()
        {
            using var perf = RupturePerf.Measure("Baked.AskStrain");
            solver ??= new StrainSolver();
            solver.bend = spans.Now();
            int parts = strainParts.Number(false);
            if (parts == 0) return;
            joints.Fill(solver, parts, false);
            parts = solver.parts;
            if (parts == 0) return;
            pieceSag ??= new double[structure.pieceCount];
            for (int i = 0; i < parts; i++) solver.sag[i] = pieceSag[pieces.FirstOf(strainParts.partSource[i])];
            foreach (var (level, weight, at) in pushes.landed) loads.PutOn(solver, level, weight, at);
            loads.PutOnByFields(solver);
            loads.Overturn(parts);
            solver.Schedule();
            JobHandle.ScheduleBatchedJobs();
        }

        /// <summary>Reads what was worked out, if anything was asked.</summary>
        internal void ReadIfAsked()
        {
            if (solver != null && solver.Busy) Read();
        }

        void Read()
        {
            using var perf = RupturePerf.Measure("Baked.ReadStrain");
            solver.Complete();
            wholeLoads.CheckSettled(solver);
            strains.overloaded.Clear();
            float most = 0f, height = 0f;
            for (int i = 0; i < solver.parts; i++)
            {
                int from = strainParts.partSource[i], first = pieces.FirstOf(from);
                float holds = (from >= 0 ? strains.elementHolds[from] : strains.pieceHolds[first]) * building.safety * strains.Strength(first) * strength.Of(first);
                float now = (loads.anyTipped ? Mathf.Max(0f, solver.carried[i] + loads.tipped[i]) : solver.carried[i]) / holds;
                Note(from, now, solver.sag[i]);
                float whole = from >= 0 ? strains.elementStrainWhole[from] : Mathf.Max(strains.pieceStrainWhole[first], strains.elementStrainWhole[pieces.ElementOf(from)]);
                cracked.Strained(from, now, whole);
                bends.Strained(from, now, whole);
                if (now > most) { most = now; height = pieces.CentreOf(from).y; }
                if (now > 1f) strains.overloaded.Add((from, now, solver.carried[i] <= holds));
            }
            // The worst first, and always in the same order.
            strains.overloaded.Sort((x, y) =>
            {
                int byStrain = y.strain.CompareTo(x.strain);
                return byStrain != 0 ? byStrain : x.source.CompareTo(y.source);
            });
            if (solver.bend != null) spans.Read(ref most, ref height); else spans.overbent.Clear();
            strains.stress = most;
            strains.stressHeight = levels.HeightInWorld(height);
        }

        void Note(int from, float strain, double sag)
        {
            int first = pieces.FirstOf(from), end = first + pieces.CountOf(from);
            for (int g = first; g < end; g++) pieceSag[g] = sag;
            if (from >= 0) strains.elementStrain[from] = strain; else strains.pieceStrain[first] = strain;
        }

        void Wear()
        {
            int gone = 0;
            // (A blow does not wait for a part to wear: more than it can take breaks it.)
            bool struck = pushes.all.Exists(p => BuildingPushes.Felt(p) != p.force);
            foreach (var (source, carries, pushed) in strains.overloaded)
            {
                if (struck && pushed && toppling.GoesOver(pieces.FirstOf(source))) return;
                if (!pieces.Stands(source) || !WearsOut(source, carries) || gone >= Wearing.MostAtOnce) continue;
                gone++;
                int first = pieces.FirstOf(source);
                if (pushed && toppling.GoesOver(first)) return;
                if (toppling.TurnsOver(first)) toppling.WithItsRow(first);
                else breaker.Overcome(source);
            }
        }

        // What carries too much wears, and the faster the more it has worn: it cracks, and then it can take no more. Returns whether it is that far.
        bool WearsOut(int source, float carries)
        {
            ref float wear = ref (source >= 0 ? ref elementWear[source] : ref pieceWear[~source]);
            float was = wear, over = carries / (1f - Wearing.Weakening * Mathf.Min(1f, wear)) - 1f;
            wear += Time.fixedDeltaTime / Mathf.Max(Wearing.Quickest, building.strainTime / over);
            cracked.Worn(source, wear);
            bends.Worn(source, wear);
            if (was < Wearing.CrackAt && wear >= Wearing.CrackAt)
            {
                Vector3 at = transform.TransformPoint(pieces.CentreOf(source));
                debris.Crunch(at, Vector3.zero, pieces.ElementOf(source), 3, 0f);
                building.TellStrained(at, carries);
            }

            return wear >= 1f;
        }

        /// <summary>What gave way is forgotten: it carries what it did as baked.</summary>
        internal void Forget()
        {
            solver?.Complete();
            strains.stress = strains.stressHeight = 0f;
            strains.overloaded.Clear();
            lying = false;
            spans.Forget(); snapping.Forget();
            dirty = false;
            sinceAsked = 0;
            if (strains.IsReady)
            {
                if (!Mathf.Approximately(building.uneven, strains.unevenOfWhole)) wholeLoads.Weigh();
                wholeLoads.Take();
            }
            if (elementWear == null) return;
            System.Array.Clear(elementWear, 0, elementWear.Length);
            System.Array.Clear(pieceWear, 0, pieceWear.Length);
            if (pieceSag != null) System.Array.Clear(pieceSag, 0, pieceSag.Length);
        }

        /// <summary>Lets go of what it is worked out with.</summary>
        public void Dispose()
        {
            solver?.Release();
            solver = null;
            wholeLoads.Dispose();
            spans.Dispose();
        }
    }
}
