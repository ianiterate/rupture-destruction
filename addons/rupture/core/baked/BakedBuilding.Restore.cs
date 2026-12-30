// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture.Baked
{
    // Putting a building back: its falling and fallen parts go, and it stands whole again, every link unbroken.
    public partial class BakedBuilding
    {
        /// <summary>Raised when the building has been put back whole by <see cref="Restore"/>.</summary>
        public event System.Action<BakedBuilding> Restored;

        /// <summary>
        /// Put every baked building in the loaded scenes back whole, and clear the rubble they left: what was
        /// merged into the <see cref="RubbleField"/> and the visual debris. A level restarted without reloading it.
        /// </summary>
        /// <returns>How many buildings were put back.</returns>
        public static int RestoreAll()
        {
            int n = 0;
            // (A copy: restoring raises events, and a listener may enable or disable buildings.)
            foreach (var b in new List<BakedBuilding>(All))
                if (b && b.Restore()) n++;
            RubbleField.Clear();
            RuptureDebris.Clear();
            RuptureWorld.Renew();
            return n;
        }

        /// <summary>
        /// Put this building back whole: its falling and settled parts are removed, every piece stands again and
        /// every link holds, as when the scene started. Nothing is cut or cooked again, so it is quick. Rubble of
        /// its that was already merged into the scene's <see cref="RubbleField"/> is not this building's any more
        /// and stays; <see cref="RestoreAll"/> clears that too.
        /// </summary>
        /// <returns>False if it was whole and straight already and nothing had pushed it (nothing was done).</returns>
        public bool Restore()
        {
            if (!IsReady) return false;
            // (Its clock runs from the first blow or push: one that was only leaned on has that to forget.)
            bool straight = bends.All.Count == 0;
            heater.Forget();
            fields.Forget();
            hotLook.Forget();
            bends.Forget();
            bendLook.Forget();
            marks.Forget();
            cracked.Forget();
            crackLook.Forget();
            if (straight && pieces.StandingCount == structure.pieceCount && bodies.all.Count == 0 && clock <= 0.0) return false;
            bodies.Forget();
            memory.Forget();
            sections.Forget();
            collapse.Forget();
            landings.Forget();
            givingWay.Forget();
            proppedParts.Forget();
            air.Forget();
            rubble.Forget();
            connectivity.ForgetTurning();
            toppling.Forget();
            sway.Forget();
            pushes.Forget();
            strainer.Forget();
            debris.Forget();
            saw.Forget();
            sawnLook.Dispose();
            sawn.Forget();
            drawing.Forget();
            cracks.Restart(FirstCrack);
            clock = 0.0;
            Stand();
            Restored?.Invoke(this);
            return true;
        }
    }
}
