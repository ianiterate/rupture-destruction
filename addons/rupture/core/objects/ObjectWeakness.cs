// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>How much of its strength fields have left an object.</summary>
    sealed class ObjectWeakness
    {
        readonly Weakening byFields = new(1);

        /// <summary>The share it still has.</summary>
        internal float Left => byFields.Left(0);

        /// <summary>A field takes a share of its strength, once each time it is fired.</summary>
        internal void Take(RuptureField field, float share)
        {
            if (share > 0f) byFields.Take(byFields.By(field), 0, share);
        }

        /// <summary>It is as strong as it was.</summary>
        internal void Forget() => byFields.Forget();
    }
}
