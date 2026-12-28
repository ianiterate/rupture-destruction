// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Baked
{
    // Bringing it down on command.
    public partial class BakedBuilding
    {
        /// <summary>Whether a collapse asked for is under way.</summary>
        public bool Collapsing => IsReady && collapse.IsComingDown;

        /// <summary>Raised when a collapse asked for starts.</summary>
        public event System.Action<BakedBuilding> CollapseStarted;

        internal void TellCollapseStarted() => CollapseStarted?.Invoke(this);

        /// <summary>
        /// Bring it down: over <paramref name="seconds"/>, this <paramref name="share"/> of the pieces that still
        /// stand give way, in the order chosen, and whatever they leave unsupported falls by physics. The pieces
        /// give way and do not merely let go: a storey left in place would only be sat upon by the one above.
        /// Pieces standing on the ground stay. Calling it again starts afresh with what still stands.
        /// </summary>
        /// <param name="share">The share of its standing pieces that give way, 0 to 1.</param>
        /// <param name="seconds">Over how long, seconds. 0: at once.</param>
        /// <param name="order">Which pieces go first.</param>
        /// <param name="seed">For <see cref="CollapseOrder.Random"/>.</param>
        /// <returns>The number of pieces that will give way.</returns>
        public int Collapse(float share = 1f, float seconds = 3f, CollapseOrder order = CollapseOrder.BottomUp, int seed = 0) => IsReady ? collapse.BringDown(share, seconds, order, seed) : 0;

        /// <summary>Stop a collapse asked for: the pieces that have not yet given way keep standing, if they are still held up.</summary>
        public void StopCollapse()
        {
            if (IsReady) collapse.Stop();
        }
    }
}
