using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>A small sign: put back, or open and closed.</summary>
    public sealed class Glyph : VisualElement
    {
        readonly bool folds;
        bool open = true, over;

        /// <summary>Initializes a new instance of the <see cref="Glyph"/> class.</summary>
        /// <param name="folds">It points down when what is under it is open, and to the side when it is closed. Else: an arrow that turns back.</param>
        internal Glyph(bool folds)
        {
            this.folds = folds;
            this.Named(folds ? "glyph" : "glyph clicks");
            if (folds) pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<PointerEnterEvent>(_ => Light(true));
            RegisterCallback<PointerLeaveEvent>(_ => Light(false));
        }

        /// <summary>For one that folds: whether it is open.</summary>
        internal bool Open
        {
            get => open;
            set => Fold(value);
        }

        void Fold(bool to)
        {
            open = to;
            MarkDirtyRepaint();
        }

        void Light(bool on)
        {
            over = on;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext on)
        {
            var pen = on.painter2D;
            (pen.lineWidth, pen.lineCap, pen.lineJoin) = (2f, LineCap.Round, LineJoin.Round);
            if (folds) Corner(pen, contentRect.center);
            else Arrow(pen, contentRect.center);
        }

        void Corner(Painter2D pen, Vector2 middle)
        {
            pen.strokeColor = Style.On(0.7f);
            pen.BeginPath();
            pen.MoveTo(middle + (open ? new Vector2(-5f, -2.5f) : new Vector2(-2.5f, -5f)));
            pen.LineTo(middle + (open ? new Vector2(0f, 2.5f) : new Vector2(2.5f, 0f)));
            pen.LineTo(middle + (open ? new Vector2(5f, -2.5f) : new Vector2(-2.5f, 5f)));
            pen.Stroke();
        }

        void Arrow(Painter2D pen, Vector2 middle)
        {
            const float round = 6f, from = -135f, to = 144f;      // points, degrees
            pen.strokeColor = pen.fillColor = over ? Style.Cream : Style.Orange;
            pen.BeginPath();
            pen.Arc(middle, round, from, to);
            pen.Stroke();
            var tip = middle + round * new Vector2(Mathf.Cos(from * Mathf.Deg2Rad), Mathf.Sin(from * Mathf.Deg2Rad));
            pen.BeginPath();
            pen.MoveTo(tip + new Vector2(-4f, -3.5f));
            pen.LineTo(tip + new Vector2(4.5f, -2f));
            pen.LineTo(tip + new Vector2(-2.5f, 5f));
            pen.ClosePath();
            pen.Fill();
        }
    }
}
