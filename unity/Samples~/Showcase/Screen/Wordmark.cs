using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>The name, with an orange bar under it.</summary>
    public sealed class Wordmark : VisualElement
    {
        /// <summary>Initializes a new instance of the <see cref="Wordmark"/> class.</summary>
        /// <param name="high">How large its letters are.</param>
        internal Wordmark(float high)
        {
            pickingMode = PickingMode.Ignore;
            this.Named("wordmark");
            style.height = high * 1.36f;
            var name = this.Put(Lay.Say("RUPTURE", "heavy wordmark__name"));
            name.style.fontSize = high;
            var bar = this.Put(Lay.Box("wordmark__bar"));
            (bar.style.left, bar.style.top, bar.style.width, bar.style.height) = (high * 0.03f, high * 1.23f, high * 1.03f, high * 0.1f);
        }
    }
}
