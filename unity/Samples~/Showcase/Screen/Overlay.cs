using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>Everything that is drawn over the hall.</summary>
    public sealed class Overlay
    {
        const float Fast = 5f, Every = 0.2f;    // a second, s

        readonly VisualElement root, all, blind;
        readonly RewindSign sign = new();
        readonly Cross cross = new();
        readonly Meter meter;
        readonly Clicks clicks;
        float share, due;
        bool aims;

        /// <summary>Initializes a new instance of the <see cref="Overlay"/> class.</summary>
        /// <param name="document">What it is drawn by.</param>
        /// <param name="cost">What times the physics.</param>
        internal Overlay(UIDocument document, Cost cost)
        {
            meter = new Meter(cost);
            root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            all = root.Put(Lay.Box("screen"));
            all.Put(List);
            var below = all.Put(Lay.Box("below"));
            below.Put(Tools);
            below.Put(Replay);
            below.Put(Time);
            all.Put(Options);
            all.Put(meter);
            all.Put(sign);
            all.Put(cross);
            Aim(false);
            blind = root.Put(Lay.Box("cover blind"));
            Blind(0f);
            root.Put(Title);
            root.Put(Menu);
            Replay.Show(false);
            clicks = document.gameObject.AddComponent<Clicks>();
            clicks.Hear(root);
            if (root.panel != null) Watch(root.panel);
            root.RegisterCallback<AttachToPanelEvent>(on => Watch(on.destinationPanel));
            root.RegisterCallback<DetachFromPanelEvent>(off => Leave(off.originPanel));
        }

        // (With nothing in focus the keys go to the very top, above the root: there they would pick a field, and walking stopped, for someone typed.)
        void Watch(IPanel panel)
        {
            panel.visualTree.RegisterCallback<NavigationMoveEvent>(Hush, TrickleDown.TrickleDown);
            panel.visualTree.RegisterCallback<NavigationSubmitEvent>(Hush, TrickleDown.TrickleDown);
        }

        // (In the editor the panel is still there the next time it plays.)
        void Leave(IPanel panel)
        {
            panel.visualTree.UnregisterCallback<NavigationMoveEvent>(Hush, TrickleDown.TrickleDown);
            panel.visualTree.UnregisterCallback<NavigationSubmitEvent>(Hush, TrickleDown.TrickleDown);
        }

        /// <summary>The chapters.</summary>
        internal ChapterList List { get; } = new();

        /// <summary>The options.</summary>
        internal OptionsPanel Options { get; } = new();

        /// <summary>The tools.</summary>
        internal ToolBar Tools { get; } = new();

        /// <summary>Time.</summary>
        internal TimeBar Time { get; } = new();

        /// <summary>The recording, for the chapter that is about it.</summary>
        internal ReplayBar Replay { get; } = new();

        /// <summary>The title.</summary>
        internal Title Title { get; } = new();

        /// <summary>The menu.</summary>
        internal Menu Menu { get; } = new();

        /// <summary>Whether it is shown. (H hides it, for a picture.)</summary>
        internal bool Shown { get; set; } = true;

        /// <summary>Someone aims: there is a cross in the middle, and what is there to be clicked at is gone.</summary>
        /// <param name="on">Whether they do.</param>
        internal void Aim(bool on)
        {
            aims = on;
            all.EnableInClassList("screen--aims", on);
            cross.Show(on);
        }

        /// <summary>Whether someone types in it.</summary>
        internal bool IsTyping => Focused is { } one && (one is TextField || one.GetFirstAncestorOfType<TextField>() != null);

        VisualElement Focused => root.focusController?.focusedElement as VisualElement;

        /// <summary>Darkens the hall behind the title.</summary>
        /// <param name="how">0 to 1.</param>
        internal void Blind(float how) => blind.style.opacity = how;

        /// <summary>Whatever the keys went to: they are the hall's again.</summary>
        internal void Release() => Focused?.Blur();

        /// <summary>Whether something of it lies there.</summary>
        /// <param name="mouse">In points of the screen from the lower left.</param>
        internal bool Covers(Vector2 mouse)
        {
            if (root.panel == null) return false;
            var at = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(mouse.x, Screen.height - mouse.y));
            return root.panel.Pick(at) != null;
        }

        // The keys that walk from button to button are for the title, the menu and what has the focus; else they are the hall's.
        void Hush(EventBase pressed)
        {
            if (Title.Open || Menu.Open || (Focused != null && !aims)) return;
            pressed.StopImmediatePropagation();
            root.focusController.IgnoreEvent(pressed);
        }

        /// <summary>Shows how the chapter goes.</summary>
        /// <param name="status">The chapter's own line.</param>
        /// <param name="back">How far a rewind has to go, s; null: nothing runs backwards.</param>
        internal void Tell(string status, float? back)
        {
            sign.Tell(back);
            clicks.Rewinds = back != null;
            if (UnityEngine.Time.unscaledTime < due) return;
            due = UnityEngine.Time.unscaledTime + Every;
            List.Tell(status);
        }

        /// <summary>A frame has gone by.</summary>
        /// <param name="time">So long, s.</param>
        internal void Tick(float time)
        {
            share = Mathf.MoveTowards(share, Shown && !Title.Open ? 1f : 0f, time * Fast);
            all.style.opacity = share;
            all.Show(share > 0f);
            meter.Tick();
            Title.Tick(time);
            Menu.Tick(time);
        }
    }
}
