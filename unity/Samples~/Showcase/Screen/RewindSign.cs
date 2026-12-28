using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>Two arrows back and how far there is to go, while a recording runs backwards.</summary>
    public sealed class RewindSign : VisualElement
    {
        readonly Label moment;

        /// <summary>Initializes a new instance of the <see cref="RewindSign"/> class.</summary>
        internal RewindSign()
        {
            pickingMode = PickingMode.Ignore;
            this.Named("pane rewind");
            var arrows = this.Put(Lay.Box("rewind__arrows"));
            arrows.generateVisualContent += Draw;
            this.Put(Lay.Say("REWIND", "heavy"));
            moment = this.Put(Lay.Say("", "rewind__moment"));
        }

        /// <summary>Shows it, or puts it away.</summary>
        /// <param name="at">How far it is from the start, s; null: nothing runs backwards.</param>
        internal void Tell(float? at)
        {
            EnableInClassList("rewind--there", at != null);
            if (at is { } there) moment.text = $"{there:0.0} s";
        }

        static void Draw(MeshGenerationContext on)
        {
            var pen = on.painter2D;
            pen.fillColor = Style.Orange;
            foreach (float x in new[] { 0f, 20f })
            {
                pen.BeginPath();
                pen.MoveTo(new Vector2(x, 12f));
                pen.LineTo(new Vector2(x + 18f, 0f));
                pen.LineTo(new Vector2(x + 18f, 24f));
                pen.ClosePath();
                pen.Fill();
            }
        }
    }
}
