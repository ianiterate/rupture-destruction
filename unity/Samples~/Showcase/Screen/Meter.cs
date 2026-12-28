using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>What the picture costs: frames a second, how much of a frame goes to the physics, and how many pieces are on the move.</summary>
    public sealed class Meter : VisualElement
    {
        const float Every = 0.25f;      // s

        readonly Label says;
        readonly Cost cost;
        float due, time;
        double worked;
        int frames;

        /// <summary>Initializes a new instance of the <see cref="Meter"/> class.</summary>
        /// <param name="cost">What times the physics.</param>
        internal Meter(Cost cost)
        {
            this.cost = cost;
            pickingMode = PickingMode.Ignore;
            this.Named("meter");
            says = this.Put(Lay.Say("", "meter__says"));
        }

        /// <summary>A frame has gone by.</summary>
        internal void Tick()
        {
            (time, frames) = (time + Time.unscaledDeltaTime, frames + 1);
            if (Time.unscaledTime < due) return;
            due = Time.unscaledTime + Every;
            says.text = $"{frames / Mathf.Max(1e-4f, time):0} frames a second     physics {(cost.Worked - worked) / frames:0.0} ms     {Moving():0} pieces on the move";
            (time, frames, worked) = (0f, 0, cost.Worked);
        }

        static int Moving() => Baked.BakedBuilding.ActiveBodies + RuptureManager.LoosePieces;
    }
}
