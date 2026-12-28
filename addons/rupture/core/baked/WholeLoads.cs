// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using static Rupture.NativeRoom;

namespace Rupture.Baked
{
    /// <summary>What the parts of a baked building carry while it is whole. It is worked out once for all buildings of one bake.</summary>
    sealed class WholeLoads : System.IDisposable
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly PartStrains strains;
        readonly StrainParts strainParts;
        readonly BendSpans spans;
        readonly StrainJoints joints;

        int[] wholeFromPieces;                // what the parts were when it was taken piece by piece
        StrainSolver wholeElements, wholePieces;
        NativeArray<StrainShare> shareOf;
        NativeArray<float> shares;
        JobHandle sharing;
        bool toldUnsettled;

        /// <summary>Initializes a new instance of the <see cref="WholeLoads"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal WholeLoads(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            strains = building.strains;
            strainParts = building.strainParts;
            spans = building.spans;
            joints = building.joints;
        }

        /// <summary>Whether they have all been worked out, and only wait to be read.</summary>
        internal bool IsThere => wholeElements.Done && wholePieces.Done && sharing.IsCompleted;

        /// <summary>Everything that only depends on the building as baked. The long part goes on beside the game.</summary>
        internal void Begin()
        {
            if (strainParts.HasBegun) return;
            strainParts.Measure();
            MeasureShares();
            joints.FindFaces();
            wholeElements = new StrainSolver { mostRounds = StrainJob.RoundsAhead };
            wholePieces = new StrainSolver { mostRounds = StrainJob.RoundsAhead };
            int parts = strainParts.Number(true);
            if (building.bending) wholeElements.bend = spans.Begin();
            joints.Fill(wholeElements, parts, true);
            strains.wholeFrom = strainParts.SourcesOf(wholeElements.parts);
            ShareOut();
            wholeElements.Schedule();
            joints.Fill(wholePieces, strainParts.NumberPieces(), true);
            wholeFromPieces = strainParts.SourcesOf(wholePieces.parts);
            wholePieces.Schedule();
            sharing = new StrainShareJob { elements = shareOf, share = shares }.Schedule();
            JobHandle.ScheduleBatchedJobs();
        }

        // What each element has of what a storey is shared out by.
        void MeasureShares()
        {
            var s = structure;
            shareOf = Room<StrainShare>(s.elements.Length);
            shares = Room<float>(s.elements.Length);
            for (int m = 0; m < s.elements.Length; m++)
            {
                var e = s.elements[m];
                shareOf[m] = new StrainShare { foot = e.bounds.min.y, top = e.bounds.max.y, mass = e.mass,
                    strength = s.shapes[e.shape].volume * Mathf.Abs(e.toStructure.determinant) / Mathf.Max(0.01f, e.bounds.size.y) * strainParts.Stiffness(m) };
            }
        }

        // Every element's part in carrying its storey. One that nothing joins to the ground counts for itself alone.
        void ShareOut()
        {
            for (int m = 0; m < shareOf.Length; m++)
            {
                var share = shareOf[m];
                share.held = false;
                shareOf[m] = share;
            }
            foreach (int from in strains.wholeFrom)
            {
                int m = pieces.ElementOf(from);
                var share = shareOf[m];
                share.held = true;
                shareOf[m] = share;
            }
        }

        /// <summary>What every part was made for, from the whole building's loads.</summary>
        internal void Finish()
        {
            if (strains.IsReady) return;
            Begin();
            wholeElements.Complete(); wholePieces.Complete(); sharing.Complete();
            CheckSettled(wholeElements); CheckSettled(wholePieces);
            FindHolds();
            joints.StrengthenWhereItStands();
            for (int i = 0; i < wholeFromPieces.Length; i++) strains.pieceHolds[~wholeFromPieces[i]] = Mathf.Max(strains.pieceHolds[~wholeFromPieces[i]], wholePieces.carried[i]);
            strains.wholeCarried = new float[strains.wholeFrom.Length];
            for (int i = 0; i < strains.wholeFrom.Length; i++)
            {
                int from = strains.wholeFrom[i];
                strains.wholeCarried[i] = wholeElements.carried[i];
                if (from < 0) strains.pieceHolds[~from] = Mathf.Max(strains.pieceHolds[~from], strains.wholeCarried[i]);
            }
            spans.Finish();
            strains.elementStrain = new float[strains.elementHolds.Length]; strains.pieceStrain = new float[strains.pieceHolds.Length];
            strains.elementStrainWhole = new float[strains.elementHolds.Length]; strains.pieceStrainWhole = new float[strains.pieceHolds.Length];
            Weigh();
            Take();
            wholeFromPieces = null;
            wholeElements.Release(); wholePieces.Release();
            wholeElements = wholePieces = null;
            shareOf.Dispose(); shares.Dispose();
        }

        // Each element holds what it carries, or its fair share; each piece of it as much of that as it has of its section.
        void FindHolds()
        {
            var s = structure;
            strains.elementHolds = new float[s.elements.Length]; strains.pieceHolds = new float[s.pieceCount];
            for (int m = 0; m < strains.elementHolds.Length; m++) strains.elementHolds[m] = Mathf.Max(shares[m], 1f);
            for (int i = 0; i < strains.wholeFrom.Length; i++)
                if (strains.wholeFrom[i] >= 0) strains.elementHolds[strains.wholeFrom[i]] = Mathf.Max(strains.elementHolds[strains.wholeFrom[i]], wholeElements.carried[i]);
            for (int m = 0; m < strains.elementHolds.Length; m++)
            {
                var e = s.elements[m];
                float section = 0f;
                int count = s.PieceCountOf(m);
                for (int k = 0; k < count; k++) section += strainParts.pieceSection[e.firstPiece + k] * s.shapes[e.shape].pieces[k].volume;
                section /= Mathf.Max(1e-6f, s.shapes[e.shape].volume);
                // (The section its pieces share at one height: a column of pieces on top of each other has that of one.)
                float across = s.shapes[e.shape].volume * Mathf.Abs(e.toStructure.determinant) / Mathf.Max(0.01f, e.bounds.size.y);
                for (int k = 0; k < count; k++)
                {
                    int g = e.firstPiece + k;
                    float part = Mathf.Clamp01(strainParts.pieceSection[g] / Mathf.Max(1e-4f, Mathf.Max(across, section)));
                    strains.pieceHolds[g] = Mathf.Max(strains.elementHolds[m] * part, 1f);
                }
            }
        }

        /// <summary>What is not at rest is not to be trusted: say so, once.</summary>
        internal void CheckSettled(StrainSolver solved)
        {
            if (solved.Settled || toldUnsettled) return;
            toldUnsettled = true;
            Debug.LogWarning(
                $"{building.name}: its loads did not settle: after {solved.Rounds} rounds {solved.GroundShare * 100f:0} % of the weight reaches the ground, "
                + "so its strain may be wrong and parts may give way that should hold. Look in Window > Rupture > Scene Check for parts that hang on almost nothing.",
                building);
        }

        /// <summary>The shares of all the whole building carries, bent or not, for how uneven its parts are now.</summary>
        internal void Weigh()
        {
            strains.ShareWhole();
            spans.WeighWhole();
        }

        /// <summary>The building is as baked, and so is all it carries.</summary>
        internal void Take()
        {
            strains.CarryWhole();
            spans.TakeWhole();
        }

        /// <summary>Lets go of what it was worked out with.</summary>
        public void Dispose()
        {
            sharing.Complete();
            wholeElements?.Release(); wholePieces?.Release();
            wholeElements = wholePieces = null;
            if (shareOf.IsCreated) shareOf.Dispose();
            if (shares.IsCreated) shares.Dispose();
        }
    }
}
