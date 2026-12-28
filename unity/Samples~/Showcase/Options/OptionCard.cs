using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>What an option does, beside its row: its name, a sentence or two, what it usually is, and its name in code.</summary>
    public sealed class OptionCard : VisualElement
    {
        readonly Label title, says, usual, code;
        VisualElement beside;

        /// <summary>Initializes a new instance of the <see cref="OptionCard"/> class.</summary>
        internal OptionCard()
        {
            pickingMode = PickingMode.Ignore;
            this.Named("pane card");
            title = this.Put(Lay.Say("", "heavy card__title"));
            says = this.Put(Lay.Say("", "card__says"));
            usual = this.Put(Lay.Say("", "card__usual"));
            code = this.Put(Lay.Say("", "card__code"));
            RegisterCallback<GeometryChangedEvent>(_ => Place());
        }

        /// <summary>Shows what an option does.</summary>
        /// <param name="row">Its row, which the card stands level with.</param>
        internal void Tell(OptionRow row)
        {
            var of = row.Of;
            beside = row;
            (title.text, says.text, code.text) = (of.Title, of.Says, of.Name);
            string by = of.Say(of.Usual), here = of.Say(of.Start);
            usual.text = by == here ? $"Default {by}" : $"Default {by}, here {here}";
            AddToClassList("card--there");
            Place();
        }

        /// <summary>Goes away.</summary>
        internal void Leave() => RemoveFromClassList("card--there");

        // Level with its row, and never past the end of the panel.
        void Place()
        {
            if (beside?.panel == null || parent == null) return;
            float at = parent.WorldToLocal(beside.worldBound.position).y - 14f, most = parent.layout.height - layout.height - 24f;
            if (!float.IsNaN(most)) style.top = Mathf.Clamp(at, 0f, Mathf.Max(0f, most));
        }
    }
}
