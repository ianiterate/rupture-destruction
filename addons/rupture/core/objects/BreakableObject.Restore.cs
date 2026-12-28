// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    // Putting a broken object back: its pieces go, and it stands whole again where it started, ready to break anew.
    public partial class BreakableObject
    {
        /// <summary>Raised when it has been put back whole by <see cref="Restore"/>.</summary>
        public event System.Action<BreakableObject> Restored;

        /// <summary>
        /// Put every broken Breakable Object in the loaded scenes back whole (see <see cref="Restore"/>):
        /// a level restarted without reloading it.
        /// </summary>
        /// <returns>How many were put back.</returns>
        public static int RestoreAll()
        {
            int n = 0;
            // (A copy: restoring raises events, and a listener may enable or disable objects.)
            foreach (var b in all.ToArray())
            {
                if (!b) continue;
                b.Slicing.CallOff();
                b.InField.Forget();
                if (b.Again.pieceOf) continue;
                if (b.IsBroken) { b.Restore(); n++; continue; }
                // (Whole, but it may show that it was struck.)
                b.Cracks.Forget();
                b.Dents.Forget();
            }
            if (n > 0) RuptureWorld.Renew();
            return n;
        }

        /// <summary>
        /// Put it back whole: its pieces are removed, and it stands again where it stood when the scene
        /// started, at rest, drawn and solid, ready to break again. Its cut is kept, so the next break costs no
        /// new cut (a skinned mesh cut In Pose is cut afresh, in the pose it then holds). A cut that
        /// <see cref="SliceSoon"/> or <see cref="CutSoon"/> started and that has not landed yet is called off. Does
        /// nothing else to an object that has not broken.
        /// </summary>
        public void Restore()
        {
            Heat.Forget();
            InField.Forget();
            Slicing.CallOff();
            RuptureMarks.Forget(this);
            Cracks.Forget();
            Dents.Forget();
            if (!IsBroken) return;
            StopAllCoroutines();
            // (Pieces that broke again take their own pieces away first.)
            Again.Forget();
            Maker.Forget();
            Held.Forget();
            BlowDamage.Forget();
            Waiting.Forget();
            Blows.Forget();
            IsBroken = false;
            Whole.StandAgain();
            if (Solid.skinned && !Solid.restCut) Cutting.Forget();
            else Solid.ForgetPose();
            Restored?.Invoke(this);
        }
    }
}
