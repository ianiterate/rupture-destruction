using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>
    /// The demo of Rupture: a testing hall with a bay for every chapter, each with its tools and every option of what stands in it. This puts
    /// it all together and takes the keys.
    /// </summary>
    [DefaultExecutionOrder(2000)]
    public sealed partial class Showcase : MonoBehaviour
    {
        const float Slowly = 0.2f;      // slow motion at the press of a key

        [Tooltip("What it finds by name: materials, sounds, baked buildings, fonts.")]
        [SerializeField] Stores stores;
        [Tooltip("The camera.")]
        [SerializeField] Eye eye;
        [Tooltip("The air of the hall, and how the picture is developed.")]
        [SerializeField] Volume air;
        [Tooltip("What the screen is drawn by.")]
        [SerializeField] UIDocument screen;

        readonly List<Chapter> chapters = new();
        Overlay overlay;
        Rig rig;
        Common common;
        Toolbox tools;
        Times times;
        Take take;
        Choices choices;
        int here = -1;

        /// <summary>The camera.</summary>
        internal Eye Eye => eye;

        /// <summary>The tools.</summary>
        internal Toolbox Tools => tools;

        /// <summary>Time.</summary>
        internal Times Times => times;

        /// <summary>What is on screen.</summary>
        internal Overlay Overlay => overlay;

        /// <summary>What the screen is drawn by.</summary>
        internal UIDocument Document => screen;

        /// <summary>The chapter that is played.</summary>
        internal Chapter Now => here < 0 ? null : chapters[here];

        void Awake()
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;      // (one kind of decimal point, in the panel as in code)
            stores.Open();
            Words.Begin();
            Keys.Begin();
            Paints.Begin();
            Puffs.Begin();
            OptionList.Begin();
            Made.Of<Hall>(transform, "Hall").Build();
            rig = Made.Of<Rig>(transform, "Light");
            rig.Build();
            common = Common.Put(transform, eye);
            tools = Toolbox.Put(transform, eye);
            times = Made.Of<Times>(transform, "Times");
            times.Begin(common.Replay);
        }

        void Start()
        {
            take = Take.Asked(this);
            overlay = new Overlay(screen, gameObject.AddComponent<Cost>());
            Wire();
            choices = new Choices(eye.Camera, air.profile, rig, take == null);
            if (take != null) choices.Picture = take.Picture;
            if (take is { AtTitle: false }) Furnish();
            else Open();
        }

        void OnDestroy() => choices?.PutBack();

        /// <summary>What the player chose in the menu.</summary>
        internal Choices Choices => choices;

        void Stand(int which)
        {
            var place = Made.Place(transform, Chapters.All[which].Name);
            place.SetPositionAndRotation(Hall.Of(which).position, Hall.Of(which).rotation);
            var made = (Chapter)place.gameObject.AddComponent(Chapters.All[which].Kind);
            made.Stand(common);
            chapters.Add(made);
        }

        void Wire()
        {
            overlay.List.Chosen += which => Go(which, true);
            overlay.List.Menu += Pause;
            overlay.Tools.Chosen += which => tools.Take(which);
            overlay.Title.Entered += Enter;
            overlay.Title.Menu += Pause;
            overlay.Title.Left += Quit;
            overlay.Menu.Closed += Resume;
            overlay.Menu.Title += ToTitle;
            overlay.Menu.Left += Quit;
            overlay.Time.Rewind += times.Rewind;
            overlay.Time.PutBack += times.PutBack;
            overlay.Replay.Play += times.Play;
            overlay.Replay.Seek += times.Seek;
            tools.Used += common.Stir;
            common.Stirred += times.Wake;
            tools.Changed += () =>
            {
                overlay.Tools.Mark(tools);
                Tell();
                ShowOptions();
            };
            times.Restored += () =>
            {
                tools.Clear();
                if (Now) Now.Restore();
            };
        }

        // Those of the chapter's things, and of the tool in hand.
        void ShowOptions()
        {
            var all = new List<Subject>(Now.Subjects);
            if (tools.Now) all.Add(tools.Now.Subject);
            overlay.Options.Serve(all);
        }

        /// <summary>Goes to a chapter.</summary>
        /// <param name="which">Its number, from 0.</param>
        /// <param name="fly">Flies there.</param>
        internal void Go(int which, bool fly)
        {
            if (which == here || which < 0 || which >= chapters.Count) return;
            if (Now) Now.Leave();
            Catch(false);
            here = which;
            eye.Walker = Now.Walker;
            times.PutBack();
            eye.Go(Hall.Of(which), Now.View, fly);
            rig.Light(Hall.Of(which), !fly);
            tools.Serve(Now);
            overlay.List.Tell(which, Now.Legend);
            overlay.Replay.Show(Now.ShowsReplay);
            overlay.Tools.Serve(tools, Now);
            Tell();
            Now.Enter();
            // (Whatever stands here is cut before the rest of the hall, the first of it first.)
            foreach (var one in Now.GetComponentsInChildren<BreakableObject>().Reverse()) one.CutNext();
            ShowOptions();
        }

        /// <summary>A key was pressed.</summary>
        /// <param name="key">Which.</param>
        internal void Press(Key key)
        {
            switch (key)
            {
                case >= Key.Digit1 and <= Key.Digit0: tools.Take(key - Key.Digit1); break;
                case Key.E: tools.Turn(); break;
                case Key.T: times.Rewind(); break;
                case Key.R: times.PutBack(); break;
                case Key.Space: times.Stand(!times.Stands); break;
                case Key.H: overlay.Shown = !overlay.Shown; break;
                case Key.F: eye.Home(); break;
                case Key.Q: overlay.Time.Speed = overlay.Time.Speed > 0.5f ? Slowly : 1f; break;
                case Key.PageUp: Go((here + chapters.Count - 1) % chapters.Count, true); break;
                case Key.PageDown: Go((here + 1) % chapters.Count, true); break;
                default: break;
            }
        }

        void FixedUpdate() => take?.Step();

        void Update()
        {
            if (Time.timeScale <= 0f) take?.Step();     // (else a film would stand still for good)
            overlay.Tick(Clock.Real);
            if (overlay.Title.Open) AtTitle(Clock.Real);
            Hear();
            if (here < 0) return;
            times.Speed = overlay.Time.Speed;
            overlay.Time.Tell(times.Stands);
            tools.Usable = !times.RunsBack && !eye.Flies;
            if (Now.ShowsReplay) overlay.Replay.Tell(common.Replay);
            overlay.Tell(Now.Status, times.RunsBack ? common.Replay.Time : null);
        }

        void LateUpdate() => take?.Drawn();
    }
}
