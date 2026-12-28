// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>A beam, a floor or a bridge deck of a baked building that has lost what held it up snaps where it is bent hardest.</summary>
    sealed class SpanSnapping
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly BuildingDebris debris;
        readonly PieceCracks cracked;
        readonly PieceBends bends;
        readonly Connectivity connectivity;
        readonly PieceBreaker breaker;
        readonly DeckRiders riders;
        readonly BendSpans spans;

        /// <summary>How far each span is worn, by its lowest piece and the axis it is bent across: at 1 it snaps.</summary>
        readonly Dictionary<long, float> wear = new();
        readonly List<int> snapped = new();            // the pieces of the span that snaps
        readonly List<int> hanging = new();           // what is held up with a piece
        readonly List<int> holding = new();           // the joints a side of a cut is held up by
        readonly List<int> bitten = new();            // the pieces crushed at a cut
        readonly List<int> onDeck = new();            // the pieces of a deck and of what lies on it

        /// <summary>Initializes a new instance of the <see cref="SpanSnapping"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal SpanSnapping(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            debris = building.debris;
            cracked = building.cracked;
            bends = building.bends;
            connectivity = building.connectivity;
            breaker = building.breaker;
            riders = building.riders;
            spans = building.spans;
        }

        /// <summary>Those bent too far wear, crack, and snap.</summary>
        internal void Wear()
        {
            int gone = 0;
            foreach (var (span, axis, share, at) in spans.overbent)
            {
                var (m, first) = spans.spansNow[span];
                if (pieces.state[first] != Standing) continue;
                long key = first * 2L + axis;
                wear.TryGetValue(key, out float was);
                float now = was + Time.fixedDeltaTime / Mathf.Max(Wearing.Quickest, building.strainTime / (share - 1f));
                wear[key] = now;
                var s = spans.elementSpan[m];
                Vector3 way = axis == 0 ? s.along : s.across, there = spans.PlaceOf(m, axis, at), place = transform.TransformPoint(there);
                cracked.WornBent(m, there, now);
                bends.Worn(m, now);
                if (was < Wearing.CrackAt && now >= Wearing.CrackAt)
                {
                    debris.Crunch(place, Vector3.zero, m, 3, 0f);
                    building.TellStrained(place, share);
                }
                if (now < 1f || gone >= Wearing.MostAtOnce) continue;
                gone++;
                wear.Remove(key);
                Snap(m, first, way, at + (axis == 0 ? s.from : s.fromAcross), place);
            }
        }

        // Every joint across the cut goes. Bent hardest at its very end, it tears off what it was held by.
        void Snap(int m, int first, Vector3 way, float cut, Vector3 at)
        {
            snapped.Clear();
            links.Follow(first, links.NewMark(), snapped, m);
            bool through = false;
            foreach (int g in snapped)
                for (int i = links.start[g]; i < links.start[g + 1]; i++)
                {
                    int o = links.other[i];
                    if (pieces.elementOf[o] != m || links.broken[links.id[i]] || Beyond(g) == Beyond(o)) continue;
                    links.broken[links.id[i]] = true;
                    through = true;
                }
            if (through)
            {
                BreakAlong(m, snapped, way, cut);
                TipOff(m, way, cut, false);
                TipOff(m, way, cut, true);
            }
            else TearOff(way, cut);
            if (pieces.elementState[m] == ElementStanding) connectivity.BreakElement(m);
            pieces.supportDirty = true;
            debris.Crunch(at, Vector3.down, m, 8, pieces.mass[first]);
            if (through) BiteOut(m, way, cut, at);
            building.TellSnapped(at);

            bool Beyond(int g) => Vector3.Dot(pieces.centre[g], way) > cut;
        }

        // The joints of the part just walked to anything else, at the end that is bent: the nearest to the cut, and what lies within half a metre of it.
        void TearOff(Vector3 way, float cut)
        {
            var joints = new List<(int id, float far)>();
            foreach (int g in snapped)
                for (int i = links.start[g]; i < links.start[g + 1]; i++)
                    if (!links.broken[links.id[i]] && pieces.elementOf[links.other[i]] != pieces.elementOf[g])
                        joints.Add((links.id[i], Mathf.Abs(Vector3.Dot(links.point[links.id[i]], way) - cut)));
            float nearest = float.MaxValue;
            foreach (var (_, far) in joints) nearest = Mathf.Min(nearest, far);
            foreach (var (id, far) in joints) if (far <= nearest + 0.5f) links.broken[id] = true;
        }

        /// <summary>None is worn.</summary>
        internal void Forget() => wear.Clear();

        // The deck is cut (deck: the pieces of the span that is): what lies on it comes apart along the same cut, and what hangs under it lets go of one side.
        // (What has come off it already keeps its joints.)
        void BreakAlong(int m, List<int> deck, Vector3 way, float cut)
        {
            for (int r = 0; r < riders.deckOf.Length; r++) if (riders.deckOf[r] == m) CutRider(r, way, cut);
            // (The head of a pier that is gone, say: it cannot hold the two halves together.)
            foreach (int g in deck)
                for (int i = links.start[g]; i < links.start[g + 1]; i++)
                {
                    int o = links.other[i], r = pieces.elementOf[o];
                    if (!riders.GoesWith(r, m) && pieces.state[o] == Standing && !links.broken[links.id[i]] && Hangs(o, m)) LetGo(m, r, way, cut);
                }
        }

        void CutRider(int r, Vector3 way, float cut)
        {
            var (first, end) = structure.PiecesOf(r);
            bool split = false;
            for (int g = first; g < end; g++)
                for (int i = links.start[g]; i < links.start[g + 1]; i++)
                {
                    int o = links.other[i];
                    if (!links.Joins(links.id[i]) || Vector3.Dot(pieces.centre[g], way) > cut == Vector3.Dot(pieces.centre[o], way) > cut) continue;
                    links.broken[links.id[i]] = true;
                    split |= pieces.elementOf[o] == r;
                }

            if (split && pieces.elementState[r] == ElementStanding) connectivity.BreakElement(r);
        }

        // One side of a cut: when its weight lies beyond all that still holds it up, it tips off that, whole, and folds down.
        void TipOff(int m, Vector3 way, float cut, bool beyond)
        {
            float weight = 0f, turn = 0f, from = float.MaxValue, to = float.MinValue;
            holding.Clear();
            FindOnDeck(m);
            foreach (int g in onDeck)
            {
                float x = Vector3.Dot(pieces.centre[g], way);
                if (x > cut != beyond) continue;
                weight += pieces.mass[g];
                turn += pieces.mass[g] * x;
                FindHolding(g, m);
            }

            if (holding.Count == 0) return;
            foreach (int id in holding)
            {
                float at = Vector3.Dot(links.point[id], way);
                from = Mathf.Min(from, at);
                to = Mathf.Max(to, at);
            }

            if (turn >= from * weight && turn <= to * weight) return;
            foreach (int id in holding) links.broken[id] = true;
        }

        // What is crushed right at the cut falls out, so the two sides do not jam against each other.
        void BiteOut(int m, Vector3 way, float cut, Vector3 at)
        {
            bitten.Clear();
            float reach = structure.elements[m].bounds.size.y * 0.8f;
            FindOnDeck(m);
            foreach (int g in onDeck) if (Mathf.Abs(Vector3.Dot(pieces.centre[g], way) - cut) < reach) bitten.Add(g);
            if (bitten.Count > 0) breaker.Free(bitten, at, Loosening.Struck(Vector3.down));
        }

        // What still stands of a deck and of what lies on it, into `onDeck`.
        void FindOnDeck(int m)
        {
            onDeck.Clear();
            for (int e = 0; e < riders.deckOf.Length; e++)
            {
                if (!riders.GoesWith(e, m)) continue;
                var (first, end) = structure.PiecesOf(e);
                for (int g = first; g < end; g++) if (pieces.state[g] == Standing) onDeck.Add(g);
            }
        }

        // The joints a piece of a deck is held up by, added to `holding`: those to what does not hang on that deck itself.
        void FindHolding(int g, int deck)
        {
            for (int i = links.start[g]; i < links.start[g + 1]; i++)
            {
                int o = links.other[i];
                if (!riders.GoesWith(pieces.elementOf[o], deck) && pieces.state[o] == Standing && !links.broken[links.id[i]] && !Hangs(o, deck)) holding.Add(links.id[i]);
            }
        }

        // Whether a piece is held up by the element it is joined to and what lies on it, and by nothing else.
        bool Hangs(int piece, int by)
        {
            int seen = links.NewMark();
            hanging.Clear(); hanging.Add(piece); links.mark[piece] = seen;
            for (int q = 0; q < hanging.Count; q++)
            {
                if (pieces.grounded[hanging[q]]) return false;
                for (int i = links.start[hanging[q]]; i < links.start[hanging[q] + 1]; i++)
                {
                    int o = links.other[i];
                    if (links.mark[o] == seen || links.broken[links.id[i]] || pieces.state[o] != Standing || riders.GoesWith(pieces.elementOf[o], by)) continue;
                    links.mark[o] = seen;
                    hanging.Add(o);
                }
            }
            return true;
        }

        // An element that hangs from both sides of a cut keeps to the side it holds best.
        void LetGo(int m, int r, Vector3 way, float cut)
        {
            var (first, end) = structure.PiecesOf(r);
            var held = new List<(int joint, bool beyond)>();
            for (int g = first; g < end; g++)
                for (int i = links.start[g]; i < links.start[g + 1]; i++)
                    if (pieces.elementOf[links.other[i]] == m && links.Joins(links.id[i])) held.Add((links.id[i], Vector3.Dot(pieces.centre[links.other[i]], way) > cut));
            int beyond = held.FindAll(h => h.beyond).Count, before = held.Count - beyond;
            if (beyond == 0 || before == 0) return;
            foreach (var h in held) if (h.beyond != beyond > before) links.broken[h.joint] = true;
        }
    }
}
