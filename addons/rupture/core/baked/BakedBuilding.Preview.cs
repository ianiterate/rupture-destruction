// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    // What the Editor asks a building that is not playing: what it carries, and what it would without some of its parts.
    public partial class BakedBuilding
    {
        internal bool isPreview;        // never in play: what fields do to it is only added up

        /// <summary>Makes ready what the loads are worked out on, and nothing else: no objects, colliders or bodies.</summary>
        internal void BeginPreview()
        {
            isPreview = true;
            MakeWorkings();
            pieces.FindMatter();
            StandWhole();
            wholeLoads.Begin();
            wholeLoads.Finish();
        }

        /// <summary>The loads with these elements taken away.</summary>
        /// <param name="gone">Indices of elements.</param>
        /// <param name="falls">Filled with the elements that nothing holds up any more.</param>
        internal void PreviewWithout(ICollection<int> gone, List<int> falls)
        {
            falls.Clear();
            for (int g = 0; g < structure.pieceCount; g++) pieces.state[g] = Standing;
            for (int m = 0; m < pieces.elementState.Length; m++) pieces.elementState[m] = ElementStanding;
            foreach (int m in gone) TakeAway(m);
            int held = links.MarkHeld();
            for (int m = 0; m < pieces.elementState.Length; m++)
            {
                if (pieces.elementState[m] != ElementStanding || Holds(m, held)) continue;
                falls.Add(m);
            }
            foreach (int m in falls) TakeAway(m);
            strainer.Forget();
            if (gone.Count == 0) return;
            strainer.Ask();
            strainer.ReadIfAsked();
        }

        /// <summary>
        /// What some fields will have done to it by some time after they began: it is as damaged, as weak, as hot and as loaded as it
        /// is then, or was at the worst of an earthquake, and all of it still stands.
        /// </summary>
        /// <param name="by">The fields.</param>
        /// <param name="seconds">How long they act.</param>
        internal void PreviewIn(IReadOnlyList<RuptureField> by, float seconds)
        {
            heater.Forget();
            fields.Forget();
            foreach (var field in by)
            {
                field.Foresee(seconds);
                if (seconds > 0f && field.ReachesEver(structure.bounds, transform)) fields.Take(field);
            }

            heater.Weaken();
            sway.Foresee(by, seconds);
            strainer.Forget();
            if (strain)
            {
                pushes.GatherLanded();
                strainer.Ask();
                strainer.ReadIfAsked();
            }

            foreach (var field in by) field.EndForeseeing();
        }

        internal void EndPreview() => strainer.Dispose();

        bool Holds(int m, int held)
        {
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) if (links.mark[g] == held) return true;
            return false;
        }

        void TakeAway(int m)
        {
            pieces.elementState[m] = ElementBroken;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) pieces.state[g] = Gone;
        }
    }
}
