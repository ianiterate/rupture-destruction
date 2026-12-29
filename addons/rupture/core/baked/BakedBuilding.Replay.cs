// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture.Baked
{
    // Recorded and played back: see BuildingTape and RuptureRecorder.
    public partial class BakedBuilding
    {
        // The recordings it is on.
        internal readonly List<BuildingTape> taping = new();
        internal int tapes => taping.Count;
        internal BuildingTape replay;   // drawn from instead of from its bodies

        // Whether a recording of it is shown.
        internal bool IsReplayed => replay != null;

        internal IReadOnlyList<BakedBody> LooseParts => IsReady ? bodies.all : System.Array.Empty<BakedBody>();

        internal bool WasMerged(BakedBody body, int use) => IsReady && bodies.merged.Contains((body, use));

        internal void ReadState(BuildingTape tape, float now)
        {
            if (!IsReady) return;
            for (int g = 0; g < pieces.state.Length; g++) tape.Piece(g, pieces.state[g], now);
            for (int m = 0; m < pieces.elementState.Length; m++) tape.Element(m, pieces.elementState[m], now);
            for (int k = 0; k < sections.sectionOpen.Length; k++) tape.Section(k, sections.sectionOpen[k], now);
        }

        // While it is played back nothing of it moves or gives way: its parts wait where they are.
        internal void BeginReplay(BuildingTape tape)
        {
            replay = tape;
            foreach (var body in bodies.all)
            {
                if (!body.active || body.frozen) continue;
                body.heldVelocity = body.rb.linearVelocity; body.heldSpin = body.rb.angularVelocity;
                body.rb.isKinematic = true;
            }
        }

        internal void EndReplay()
        {
            replay = null;
            foreach (var body in bodies.all)
            {
                // (As a scene is left while it plays, they may have gone before the recorder.)
                if (!body || !body.rb || !body.active || body.frozen || !body.rb.isKinematic) continue;
                body.rb.isKinematic = false;
                body.rb.linearVelocity = body.heldVelocity; body.rb.angularVelocity = body.heldSpin;
            }
            for (int k = 0; k < sections.sectionOpen.Length; k++) sections.Show(k, !sections.sectionOpen[k]);
            pieces.changes++;
        }
    }
}
