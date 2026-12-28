using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>A switch that slides from off to on.</summary>
    public sealed class Flip : VisualElement
    {
        const float Wide = 50f, High = 26f, Fast = 9f;      // points, a second

        bool on;
        float share = -1f;    // how far it has slid; before it was ever seen, less than nothing

        /// <summary>Initializes a new instance of the <see cref="Flip"/> class.</summary>
        internal Flip()
        {
            this.Named("flip clicks");
            focusable = true;
            generateVisualContent += Draw;
            RegisterCallback<ClickEvent>(_ => Turn());
            RegisterCallback<NavigationSubmitEvent>(_ => Turn());
            RegisterCallback<PointerUpEvent>(_ => Blur());
            schedule.Execute(Slide).Every(0);
        }

        /// <summary>It was turned by whoever plays.</summary>
        internal event Action<bool> Turned;

        /// <summary>Shows how it stands, and says so to nobody.</summary>
        /// <param name="now">On.</param>
        internal void Stand(bool now) => on = now;

        void Turn()
        {
            on = !on;
            Turned?.Invoke(on);
        }

        void Slide(TimerState time)
        {
            float to = on ? 1f : 0f;
            if (Mathf.Approximately(share, to)) return;
            share = share < 0f ? to : Mathf.MoveTowards(share, to, time.deltaTime * 0.001f * Fast);
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext on)
        {
            const float round = High / 2f;
            float slid = Mathf.Max(0f, share);
            var pen = on.painter2D;
            pen.fillColor = Color.Lerp(Style.On(0.2f), Style.Orange, slid);
            pen.BeginPath();
            pen.Arc(new Vector2(round, round), round, 90f, 270f);
            pen.Arc(new Vector2(Wide - round, round), round, 270f, 450f);
            pen.ClosePath();
            pen.Fill();
            pen.fillColor = Style.Cream;
            pen.BeginPath();
            pen.Arc(new Vector2(Mathf.SmoothStep(round, Wide - round, slid), round), round - 3f, 0f, 360f);
            pen.Fill();
        }
    }
}
