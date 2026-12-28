using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>Something that lies over the whole screen and comes and goes softly: the title and the menu.</summary>
    public abstract class Cover : VisualElement
    {
        const float Fast = 5f;      // a second

        float share;

        /// <summary>Initializes a new instance of the <see cref="Cover"/> class.</summary>
        private protected Cover()
        {
            this.Named("cover");
            this.Show(false);
        }

        /// <summary>Whether it is there.</summary>
        internal bool Open { get; set; }

        /// <summary>A frame has gone by.</summary>
        /// <param name="time">So long, s.</param>
        internal virtual void Tick(float time)
        {
            share = Mathf.MoveTowards(share, Open ? 1f : 0f, time * Fast);
            style.opacity = share;
            this.Show(share > 0f);
            // (What is on its way out can no longer be pressed.)
            SetEnabled(Open);
        }

        /// <summary>A large button.</summary>
        /// <param name="text">What it says.</param>
        /// <param name="what">What it does.</param>
        /// <param name="first">The one that is meant to be pressed.</param>
        private protected static Button Large(string text, System.Action what, bool first = false)
        {
            var made = Lay.Press(text, what, first ? "heavy press press--large press--first" : "heavy press press--large");
            made.focusable = true;
            return made;
        }
    }
}
