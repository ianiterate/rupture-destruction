using System;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>Beside the tools: how fast time goes, the rewind, and all of it put back.</summary>
    public sealed class TimeBar : VisualElement
    {
        const double Slowest = 0.05, Nearly = 0.985;

        readonly Label says;
        readonly Track track = new(0.0, 1.0, 0.005);

        /// <summary>Initializes a new instance of the <see cref="TimeBar"/> class.</summary>
        internal TimeBar()
        {
            this.Named("pane bar bar--time");
            var top = this.Put(Lay.Box("bar__top"));
            says = top.Put(Lay.Say("Full speed", "bar__says"));
            top.Put(Lay.Press("Rewind  T", () => Rewind?.Invoke(), "press press--small"));
            top.Put(Lay.Press("Put back  R", () => PutBack?.Invoke(), "press press--small"));
            track.focusable = false;
            track.Stand(1.0);
            this.Put(track);
        }

        /// <summary>The rewind was asked for.</summary>
        internal event Action Rewind;

        /// <summary>All of it is to be put back.</summary>
        internal event Action PutBack;

        /// <summary>How fast time goes: 1 as it is.</summary>
        internal float Speed
        {
            get => (float)Math.Pow(Slowest, 1.0 - track.Value);
            set => track.Stand(1.0 - Math.Log(Math.Clamp(value, Slowest, 1.0)) / Math.Log(Slowest));
        }

        /// <summary>Says how fast it goes.</summary>
        /// <param name="stands">Whether time stands still.</param>
        internal void Tell(bool stands)
        {
            double times = 1.0 / Speed;
            if (stands) says.text = "Paused";
            else if (Speed > Nearly) says.text = "Full speed";
            else says.text = $"Slow motion  1/{(times < 3.0 ? $"{times:0.0}" : $"{times:0}")}";
        }
    }
}
