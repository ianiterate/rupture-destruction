using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>The cross in the middle of the view of whoever walks and aims: four strokes and a dot, light with a dark edge so that it shows on anything.</summary>
    public sealed class Cross : VisualElement
    {
        /// <summary>Initializes a new instance of the <see cref="Cross"/> class.</summary>
        internal Cross()
        {
            pickingMode = PickingMode.Ignore;
            this.Named("cross");
            foreach (string where in new[] { "left", "right", "up", "down", "middle" }) this.Put(Lay.Box($"cross__stroke cross__{where}"));
        }
    }
}
