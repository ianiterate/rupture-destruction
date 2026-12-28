using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>The sounds of the screen: something to press is under the mouse, it is pressed, and all of it runs backwards.</summary>
    public sealed class Clicks : MonoBehaviour
    {
        const float Over = 0.1f, Press = 0.35f, Back = 0.3f, Fade = 5f;     // how loud, a second

        AudioSource once, back;
        VisualElement last;

        /// <summary>Whether all of it runs backwards.</summary>
        internal bool Rewinds { get; set; }

        /// <summary>Listens to a screen.</summary>
        /// <param name="root">All of it.</param>
        internal void Hear(VisualElement root)
        {
            (once, back) = (Source(), Source());
            (back.clip, back.loop, back.volume) = (Stores.Get<AudioClip>("rewind_loop"), true, 0f);
            root.RegisterCallback<PointerOverEvent>(over => Came(Pressed(over.target)));
            root.RegisterCallback<ClickEvent>(click => { if (Pressed(click.target) != null) Play("press", Press); });
            root.RegisterCallback<NavigationSubmitEvent>(click => { if (Pressed(click.target) != null) Play("press", Press); }, TrickleDown.TrickleDown);
        }

        AudioSource Source()
        {
            var made = gameObject.AddComponent<AudioSource>();
            (made.spatialBlend, made.playOnAwake, made.ignoreListenerPause) = (0f, false, true);
            return made;
        }

        // What can be pressed there, if anything can.
        static VisualElement Pressed(IEventHandler at)
        {
            var one = at as VisualElement;
            while (one != null && !one.ClassListContains("clicks")) one = one.parent;
            return one is { enabledInHierarchy: true } ? one : null;
        }

        void Came(VisualElement on)
        {
            if (on != null && on != last) Play("over", Over);
            last = on;
        }

        void Play(string name, float loud) => once.PlayOneShot(Stores.Get<AudioClip>(name), loud);

        void Update()
        {
            back.volume = Mathf.MoveTowards(back.volume, Rewinds ? Back : 0f, Clock.Real * Fade * Back);
            if (back.volume > 0f != back.isPlaying)
            {
                if (back.isPlaying) back.Stop();
                else back.Play();
            }
        }
    }
}
