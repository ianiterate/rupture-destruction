// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// The damage that fields have done to each standing piece of a baked building, which adds up. At half of what shatters it an
    /// element lets go of those beside it; at all of it the piece breaks out. Both wait their turn (see <see cref="FieldBreaks"/>).
    /// </summary>
    sealed class PieceDamage : IBreaksInTurn
    {
        const float LetsGoAt = 0.5f;            // of what shatters it
        const float CracksBy = 0.2f;            // how much more cracked a piece has to look before it is drawn anew
        const float Outward = 0.5f;             // m/s: what breaks out goes apart a little, besides where the field drives it
        const float Spread = 12f;               // degrees: what it drives does not all go exactly the same way

        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly PieceStrength strength;
        readonly Connectivity connectivity;
        readonly PieceBreaker breaker;
        readonly PieceCracks cracked;
        readonly BuildingBodies bodies;
        readonly FieldDrive drive;

        // Per piece, J/m3, and whether it waits to break out. Per element: whether it waits to let go. Null: no field ever damaged it.
        float[] taken;
        bool[] breaks, letsGo;
        readonly List<int> loose = new();
        Vector3 source;                         // where the last damage came from, world space

        /// <summary>Initializes a new instance of the <see cref="PieceDamage"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PieceDamage(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            strength = building.strength;
            connectivity = building.connectivity;
            breaker = building.breaker;
            cracked = building.cracked;
            bodies = building.bodies;
            drive = building.fieldDrive;
        }

        /// <summary>Whether any was ever done.</summary>
        internal bool IsNone => taken == null;

        /// <summary>What a piece has taken as a share of what breaks it out.</summary>
        internal float ShareOf(int g) => taken == null ? 0f : taken[g] / Holds(g);

        /// <inheritdoc />
        int IBreaksInTurn.Place => ((ITakesTurns)building).Place;

        float Holds(int g) => Mathf.Max(1f, pieces.MatterOf(pieces.elementOf[g]).shatterEnergy * strength.Of(g));

        /// <summary>Whether a piece waits to break out.</summary>
        internal bool Breaks(int g) => breaks != null && breaks[g];

        /// <summary>A field damages a standing piece.</summary>
        /// <param name="g">The piece.</param>
        /// <param name="dose">What it does there.</param>
        /// <param name="push">What it pushes it with, m/s.</param>
        internal void Take(int g, in FieldDose dose, Vector3 push)
        {
            int m = pieces.elementOf[g];
            if (structure.elements[m].anchor) return;       // (a foundation stays)
            if (taken == null)
            {
                taken = new float[structure.pieceCount];
                breaks = new bool[structure.pieceCount];
                letsGo = new bool[structure.elements.Length];
            }

            float before = ShareOf(g);
            taken[g] += dose.damage;
            source = dose.source;
            float share = ShareOf(g);
            Crack(g, before, share);
            if (share >= LetsGoAt) drive.Push(g, breaks[g], dose.passes ? Late(before, share) : 0f, push);
            if (share < LetsGoAt || breaks[g] || building.isPreview) return;
            if (share >= 1f)
            {
                breaks[g] = true;
                FieldBreaks.Add(this, g, dose.way);
            }
            else if (!letsGo[m] && IsJoined(g))
            {
                letsGo[m] = true;
                drive.LetsGo(m, false);
                FieldBreaks.Add(this, ~m, dose.way);
            }
        }

        // How much of what it takes now comes after it came loose: when it let go, or if something held it even so when it broke.
        internal static float Late(float before, float now)
        {
            float loose = before < LetsGoAt ? LetsGoAt : 1f;
            return now > loose ? Mathf.Min(1f, (now - loose) / (now - before)) : 0f;
        }

        // What it has taken shows, a step at a time: a field that stays gives it a little more in every look.
        void Crack(int g, float before, float now)
        {
            float looks = Mathf.Sqrt(Mathf.Min(now, 1f));
            if ((int)(looks / CracksBy) > (int)(Mathf.Sqrt(before) / CracksBy)) cracked.Open(g, looks);
        }

        // Whether a joint still holds it to another element.
        bool IsJoined(int g)
        {
            for (int i = links.start[g]; i < links.start[g + 1]; i++) if (JoinsOther(g, i)) return true;
            return false;
        }

        bool JoinsOther(int g, int at) => pieces.elementOf[links.other[at]] != pieces.elementOf[g] && links.Joins(links.id[at]);

        /// <inheritdoc />
        int IBreaksInTurn.LoosenedBy(int part)
        {
            if (part < 0) return letsGo[~part] ? 1 : 0;
            // (A pane that came away whole meanwhile still goes to pieces. Anything else that did rides on.)
            return breaks[part] && (pieces.state[part] == Standing || (pieces.state[part] >= 0 && pieces.Shatters(pieces.elementOf[part]))) ? 1 : 0;
        }

        /// <inheritdoc />
        void IBreaksInTurn.Break(List<int> parts)
        {
            loose.Clear();
            foreach (int part in parts)
            {
                if (part < 0) LetGo(~part);
                else loose.Add(part);
            }

            if (loose.Count == 0) return;
            foreach (int g in loose) breaks[g] = false;
            var how = new Loosening { outward = Outward };
            Vector3 most = Vector3.zero;
            if (drive.Each != null) foreach (int g in loose) if (drive.Each[g].sqrMagnitude > most.sqrMagnitude) most = drive.Each[g];
            bool driven = most != Vector3.zero;
            if (driven) (how.each, how.spread, how.fastest) = (drive.Each, Spread, most.magnitude + Outward);
            breaker.Loosen(loose, source, how, most * 0.5f, Mathf.Clamp(building.crunch / 8, 1, 12), transform.TransformPoint(pieces.centre[loose[0]]));
            if (driven) foreach (int g in loose) if (pieces.state[g] >= 0) drive.SlipOut(g, bodies.all[pieces.state[g]]);
        }

        // The pieces of an element that are damaged that far let go of the elements beside it.
        void LetGo(int m)
        {
            letsGo[m] = false;
            drive.LetsGo(m, true);
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++)
            {
                if (pieces.state[g] != Standing || ShareOf(g) < LetsGoAt) continue;
                for (int i = links.start[g]; i < links.start[g + 1]; i++)
                    if (JoinsOther(g, i)) pieces.supportDirty |= connectivity.CutJoint(links.id[i]);
            }
        }

        /// <summary>None of it is damaged, and nothing waits to break.</summary>
        internal void Forget()
        {
            if (taken == null) return;
            taken = null;
            breaks = letsGo = null;
            FieldBreaks.Drop(this);
        }
    }
}
