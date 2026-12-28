using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>The choices of the menu: picture, sound, and the whole screen.</summary>
    public sealed class ChoicesPanel : VisualElement
    {
        readonly PickRow picture = new("Low", "Medium", "High");
        readonly Track volume = new();
        readonly Flip full = new();
        Choices choices;

        /// <summary>Initializes a new instance of the <see cref="ChoicesPanel"/> class.</summary>
        internal ChoicesPanel()
        {
            foreach (var (name, what) in new (string, VisualElement)[] { ("Picture", picture), ("Sound", volume), ("Full screen", full) })
            {
                var row = this.Put(Lay.Box("choice"));
                row.Put(Lay.Say(name, "choice__name"));
                row.Put(what);
            }

            picture.Picked += which => choices.Picture = (Picture)which;
            volume.Moved += to => choices.Volume = (float)to;
            full.Turned += on => Choices.Full = on;
        }

        /// <summary>Shows how they stand.</summary>
        /// <param name="now">They.</param>
        internal void Tell(Choices now)
        {
            choices = now;
            picture.Mark((int)now.Picture);
            volume.Stand(now.Volume);
            full.Stand(Choices.Full);
        }
    }
}
