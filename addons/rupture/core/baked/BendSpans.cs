// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>What bends in a baked building: its beams, floors and bridge decks, how much each is bent, and the most it can be.</summary>
    sealed class BendSpans : System.IDisposable
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly PieceStrength strength;
        readonly PieceCracks cracked;
        readonly PieceBends bends;
        readonly PartStrains strains;
        readonly StrainParts strainParts;
        readonly DeckRiders riders;

        const float Gravity = 9.81f;          // what turns a weight in kg into a force: the strength of a material is in N
        BendSolver bend, bendWhole;
        /// <summary>Per beam and floor: how it lies and how long and wide it is, as baked.</summary>
        internal BendSpan[] elementSpan;
        Vector2[] bendHolds;                  // the moment each bears along and across, kg m
        /// <summary>Per beam and floor: how much it is bent, as a share of the most it can be, now and in the whole building.</summary>
        internal float[] elementBend, elementBendWhole;
        Vector2[] bendsWhole;                 // the moment on each along and across in the whole building, kg m
        /// <summary>The element and the lowest piece of each span asked for.</summary>
        internal readonly List<(int element, int first)> spansNow = new();
        /// <summary>Those bent more than they can bear, the worst first: which span, across which of its axes, by what share, and where along it.</summary>
        internal readonly List<(int span, int axis, float share, float at)> overbent = new();
        readonly List<int> spanQueue = new();

        /// <summary>Initializes a new instance of the <see cref="BendSpans"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BendSpans(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            strength = building.strength;
            cracked = building.cracked;
            bends = building.bends;
            strains = building.strains;
            strainParts = building.strainParts;
            riders = building.riders;
        }

        bool Bends(int m) => riders.deckOf[m] < 0 && pieces.CanBend(m);

        /// <summary>What the bending of the whole building is worked out by, from now on.</summary>
        internal BendSolver Begin()
        {
            MeasureSpans();
            return bendWhole = new BendSolver();
        }

        /// <summary>And that of what stands now. (Turned on while the game plays, it has not been measured: it stays off for this building.)</summary>
        internal BendSolver Now() => building.bending && elementBendWhole != null ? bend ??= new BendSolver() : null;

        void MeasureSpans()
        {
            var s = structure;
            elementSpan = new BendSpan[s.elements.Length]; elementBend = new float[s.elements.Length];
            bendHolds = new Vector2[s.elements.Length];
            riders.Find();
            for (int m = 0; m < s.elements.Length; m++)
            {
                if (!Bends(m)) continue;
                var e = s.elements[m];
                var shape = s.shapes[e.shape];
                var span = SpanOf(e, shape, out float height);
                elementSpan[m] = span;
                // A solid bar of this section bears its width times its height squared over six, times what its material bears; hollow ones less.
                float solid = Mathf.Clamp01(shape.volume * Mathf.Abs(e.toStructure.determinant) / Mathf.Max(1e-6f, span.length * span.width * height));
                float bears = pieces.matter[shape.physical].tensile * height * height / 6f * solid / Gravity;
                bendHolds[m] = new Vector2(bears * span.width, bears * span.length);
            }
        }

        // Its own axes, so a beam that stands turned in the plan is measured along itself and not across its corners.
        static BendSpan SpanOf(BakedElement e, BakedShape shape, out float height)
        {
            var size = shape.bounds.size;
            Vector3 x = e.toStructure.MultiplyVector(new Vector3(size.x, 0f, 0f)),
                y = e.toStructure.MultiplyVector(new Vector3(0f, size.y, 0f)),
                z = e.toStructure.MultiplyVector(new Vector3(0f, 0f, size.z));
            // The most upright of the three is its thickness.
            float ux = Mathf.Abs(x.normalized.y), uy = Mathf.Abs(y.normalized.y), uz = Mathf.Abs(z.normalized.y);
            if (ux > uy && ux > uz) (x, y) = (y, x);
            else if (uz > uy) (z, y) = (y, z);
            height = Mathf.Max(0.01f, y.magnitude);
            var longest = x.magnitude >= z.magnitude ? x : z;
            var along = new Vector3(longest.x, 0f, longest.z).normalized;
            if (along == Vector3.zero) along = Vector3.right;
            var level = Quaternion.LookRotation(along);
            var span = new BendSpan { along = along, across = level * Vector3.left,
                length = Mathf.Max(0.01f, longest.magnitude), width = Mathf.Max(0.01f, Mathf.Min(x.magnitude, z.magnitude)) };
            Vector3 middle = e.toStructure.MultiplyPoint3x4(shape.bounds.center);
            span.from = Vector3.Dot(middle, span.along) - span.length * 0.5f;
            span.fromAcross = Vector3.Dot(middle, span.across) - span.width * 0.5f;
            return span;
        }

        /// <summary>The spans among the parts just numbered: a whole beam is one, a snapped one as many as still hang together.</summary>
        internal void Fill(BendSolver to, StrainSolver of, bool asBaked)
        {
            int most = 0;
            for (int m = 0; m < pieces.elementState.Length; m++) if (Bends(m)) most += asBaked || pieces.elementState[m] == ElementStanding ? 1 : structure.PieceCountOf(m);
            to.Room(of.parts, of.links.Length, most);
            spansNow.Clear();
            for (int i = 0; i < of.parts; i++) { to.spanOf[i] = -1; to.partAt[i] = pieces.CentreOf(strainParts.partSource[i]); }
            for (int m = 0; m < pieces.elementState.Length; m++)
            {
                if (!Bends(m)) continue;
                if (asBaked || pieces.elementState[m] == ElementStanding) AddWhole(to, m);
                else AddSnapped(to, m);
            }

            riders.PutOn(to, asBaked);
        }

        void AddWhole(BendSolver to, int m)
        {
            var (first, end) = structure.PiecesOf(m);
            spanQueue.Clear();
            for (int g = first; g < end; g++) if (strainParts.partOf[g] >= 0) spanQueue.Add(g);
            if (spanQueue.Count > 0) AddSpan(to, m, first);
        }

        void AddSnapped(BendSolver to, int m)
        {
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++)
            {
                if (strainParts.partOf[g] < 0 || to.spanOf[strainParts.partOf[g]] >= 0) continue;
                spanQueue.Clear();
                links.Follow(g, links.NewMark(), spanQueue, m);
                AddSpan(to, m, g);
            }
        }

        // The pieces in `spanQueue` are one span.
        void AddSpan(BendSolver to, int m, int first)
        {
            foreach (int g in spanQueue) to.spanOf[strainParts.partOf[g]] = to.count;
            to.spans[to.count++] = elementSpan[m];
            spansNow.Add((m, first));
        }

        /// <summary>What every beam bears, from the whole building's bending.</summary>
        internal void Finish()
        {
            if (bendWhole == null) return;
            bendsWhole = new Vector2[elementBend.Length];
            for (int i = 0; i < bendWhole.count; i++)
            {
                int m = spansNow[i].element;
                bendsWhole[m] = new Vector2(bendWhole.worst[i * 2].x, bendWhole.worst[i * 2 + 1].x);
                bendHolds[m] = new Vector2(Mathf.Max(bendHolds[m].x, bendsWhole[m].x), Mathf.Max(bendHolds[m].y, bendsWhole[m].y));
            }
            elementBendWhole = new float[elementBend.Length];
            bendWhole.Release();
            bendWhole = null;
        }

        /// <summary>How much each is bent in the whole building, as a share of the most it can be.</summary>
        internal void WeighWhole()
        {
            if (elementBendWhole == null) return;
            for (int m = 0; m < elementBendWhole.Length; m++) elementBendWhole[m] = Mathf.Max(bendsWhole[m].x / BendLimit(m, 0), bendsWhole[m].y / BendLimit(m, 1));
        }

        /// <summary>The building is as baked, and so is how much each is bent.</summary>
        internal void TakeWhole()
        {
            if (elementBendWhole != null) System.Array.Copy(elementBendWhole, elementBend, elementBend.Length);
        }

        /// <summary>None is bent too far.</summary>
        internal void Forget()
        {
            overbent.Clear();
            TakeWhole();
        }

        float BendLimit(int m, int axis) => Mathf.Max(1f, bendHolds[m][axis] * building.bendingSafety * strains.Strength(structure.elements[m].firstPiece));

        /// <summary>The place on a beam or floor where it is bent hardest, in the building's own space.</summary>
        /// <param name="m">The element.</param>
        /// <param name="axis">0: bent along its length, 1: across.</param>
        /// <param name="at">How far along that is, m.</param>
        internal Vector3 PlaceOf(int m, int axis, float at)
        {
            var s = elementSpan[m];
            Vector3 middle = structure.elements[m].bounds.center, way = axis == 0 ? s.along : s.across;
            return middle + way * (at + (axis == 0 ? s.from : s.fromAcross) - Vector3.Dot(middle, way));
        }

        /// <summary>Takes in what was worked out. The share of the worst span and its height go into most and height, if it is worse than what those say.</summary>
        internal void Read(ref float most, ref float height)
        {
            overbent.Clear();
            if (bend == null || bend.count == 0) return;
            foreach (var (m, _) in spansNow) elementBend[m] = 0f;
            for (int i = 0; i < bend.count; i++)
            {
                int m = spansNow[i].element;
                float left = strength.WeakestOf(m);
                for (int axis = 0; axis < 2; axis++)
                {
                    float share = bend.worst[i * 2 + axis].x / (BendLimit(m, axis) * left);
                    elementBend[m] = Mathf.Max(elementBend[m], share);
                    cracked.Bent(m, PlaceOf(m, axis, bend.worst[i * 2 + axis].y), share, elementBendWhole[m]);
                    bends.Strained(m, share, elementBendWhole[m]);
                    if (share > most) { most = share; height = structure.elements[m].bounds.center.y; }
                    if (share > 1f) overbent.Add((i, axis, share, bend.worst[i * 2 + axis].y));
                }
            }
            // The worst first, and always in the same order.
            overbent.Sort((a, b) =>
            {
                int byShare = b.share.CompareTo(a.share);
                return byShare != 0 ? byShare : (a.span * 2 + a.axis).CompareTo(b.span * 2 + b.axis);
            });
        }

        /// <summary>Lets go of what it is worked out with.</summary>
        public void Dispose()
        {
            bend?.Release(); bendWhole?.Release();
            bend = bendWhole = null;
        }
    }
}
