using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>A slider: a thin line, filled up to its knob.</summary>
    public sealed class Track : VisualElement
    {
        const float Knob = 8f, Line = 5f, Tick = 6f;

        readonly double least, step;
        double most, now;
        bool over;

        /// <summary>Initializes a new instance of the <see cref="Track"/> class.</summary>
        /// <param name="least">The least it may be.</param>
        /// <param name="most">The most.</param>
        /// <param name="step">The smallest step.</param>
        internal Track(double least = 0.0, double most = 1.0, double step = 0.01)
        {
            this.Named("track");
            (this.least, this.most, this.step) = (least, most, step);
            focusable = true;
            generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(Grab);
            RegisterCallback<PointerMoveEvent>(Drag);
            RegisterCallback<PointerUpEvent>(Leave);
            RegisterCallback<PointerEnterEvent>(_ => Light(true));
            RegisterCallback<PointerLeaveEvent>(_ => Light(false));
            RegisterCallback<NavigationMoveEvent>(Nudge);
        }

        /// <summary>It was drawn to another value.</summary>
        internal event Action<double> Moved;

        /// <summary>Whether it is held by the mouse.</summary>
        internal bool Held { get; private set; }

        /// <summary>The end of it.</summary>
        internal double Most
        {
            get => most;
            set => Stretch(value);
        }

        /// <summary>Where a mark stands on it, for the value it had at the start; null: no mark.</summary>
        internal double? Mark { get; set; }

        /// <summary>What it is now.</summary>
        internal double Value => now;

        /// <summary>Shows a value, and says so to nobody.</summary>
        /// <param name="value">It.</param>
        internal void Stand(double value)
        {
            now = Math.Clamp(value, least, most);
            MarkDirtyRepaint();
        }

        void Stretch(double to)
        {
            most = to;
            MarkDirtyRepaint();
        }

        void Light(bool on)
        {
            over = on;
            MarkDirtyRepaint();
        }

        void Grab(PointerDownEvent down)
        {
            if (down.button != 0) return;
            Held = true;
            this.CapturePointer(down.pointerId);
            To(down.localPosition.x);
            down.StopPropagation();
        }

        void Drag(PointerMoveEvent moved) { if (Held) To(moved.localPosition.x); }

        void Leave(PointerUpEvent up)
        {
            if (!Held) return;
            Held = false;
            this.ReleasePointer(up.pointerId);
            Blur();
            MarkDirtyRepaint();
        }

        void Nudge(NavigationMoveEvent moved)
        {
            int way = moved.direction switch { NavigationMoveEvent.Direction.Left => -1, NavigationMoveEvent.Direction.Right => 1, _ => 0 };
            if (way == 0) return;
            Move(now + way * Math.Max(step, (most - least) / 50.0));
            moved.StopPropagation();
            focusController.IgnoreEvent(moved);
        }

        void To(float x) => Move(least + (most - least) * Mathf.InverseLerp(Knob, contentRect.width - Knob, x));

        void Move(double to)
        {
            double stepped = Math.Clamp(least + Math.Round((to - least) / step) * step, least, most);
            if (Math.Abs(stepped - now) < 1e-12) return;
            Stand(stepped);
            Moved?.Invoke(now);
        }

        float Along(double value) => Mathf.Lerp(Knob, contentRect.width - Knob, (float)((value - least) / Math.Max(1e-9, most - least)));

        void Draw(MeshGenerationContext on)
        {
            float y = contentRect.height / 2f, at = Along(now);
            var pen = on.painter2D;
            pen.lineCap = LineCap.Round;
            pen.lineWidth = Line;
            Stroke(pen, Style.On(0.18f), contentRect.width - Line / 2f, y);
            Stroke(pen, Style.Orange, at, y);
            if (Mark is { } was && Math.Abs(was - now) > 1e-6 * Math.Max(1.0, Math.Abs(was))) Notch(pen, Along(was), y);
            if (over || Held || focusController?.focusedElement == this) Dot(pen, Style.On(0.3f), at, y, Knob + 4f);
            Dot(pen, Style.Cream, at, y, Knob);
        }

        static void Stroke(Painter2D pen, Color colour, float to, float y)
        {
            pen.strokeColor = colour;
            pen.BeginPath();
            pen.MoveTo(new Vector2(Line / 2f, y));
            pen.LineTo(new Vector2(to, y));
            pen.Stroke();
        }

        static void Notch(Painter2D pen, float x, float y)
        {
            (pen.strokeColor, pen.lineWidth) = (Style.On(0.55f), 2f);
            pen.BeginPath();
            pen.MoveTo(new Vector2(x, y - Tick));
            pen.LineTo(new Vector2(x, y + Tick));
            pen.Stroke();
        }

        static void Dot(Painter2D pen, Color colour, float x, float y, float round)
        {
            pen.fillColor = colour;
            pen.BeginPath();
            pen.Arc(new Vector2(x, y), round, 0f, 360f);
            pen.Fill();
        }
    }
}
