using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <content>The title, the menu, and the hall being furnished behind them.</content>
    public sealed partial class Showcase
    {
        const float Bright = 0.16f;     // how dark the hall stays behind the title

        readonly List<BreakableObject> first = new();
        Stroll stroll;
        int waited;
        bool stood;     // time stood still before the menu was opened

        // For a film: all of it at once, and straight into a chapter.
        void Furnish()
        {
            for (int i = 0; i < Chapters.All.Count; i++) Stand(i);
            Go(take.Chapter, false);
        }

        void Open()
        {
            stroll = eye.Strolls = new Stroll();
            rig.Light(Hall.Of(stroll.Bay), true);
            Blind(1f);
            overlay.Title.Again();
        }

        // (The screen is mixed as light is: to look half as bright it has to be a good deal darker.)
        void Blind(float dark) => overlay.Blind(1f - (1f - dark) * (1f - dark));

        // One chapter after the other comes to stand, a few frames apart, so that the title goes on moving.
        void AtTitle(float time)
        {
            if (stroll.Go(time)) rig.Light(Hall.Of(stroll.Bay), true);
            Blind(1f - stroll.Seen * (1f - Bright));
            if (overlay.Title.IsReady) return;
            int bays = Chapters.All.Count;
            if (chapters.Count < bays)
            {
                if (++waited % 3 != 0) return;
                overlay.Title.Tell(0.5f * chapters.Count / bays, $"Bay {chapters.Count + 1} of {bays}: {Chapters.All[chapters.Count].Name}");
                Stand(chapters.Count);
                // (What the first chapter has is cut first. The rest follows while one looks round.)
                if (chapters.Count == 1) first.AddRange(chapters[0].GetComponentsInChildren<BreakableObject>());
                return;
            }

            int ready = first.Count(one => !one || one.IsReady);
            overlay.Title.Tell(ready >= first.Count ? 1f : 0.5f + 0.499f * ready / first.Count, $"Cutting the first {first.Count} things into pieces: {ready} done");
            if (overlay.Title.IsReady) take?.Tell("the hall can be opened");
        }

        void Enter()
        {
            overlay.Title.Open = false;
            overlay.Release();
            eye.Strolls = null;
            Blind(0f);
            Go(Mathf.Max(0, take?.Chapter ?? 0), true);
        }

        void ToTitle()
        {
            Resume();
            if (Now) Now.Leave();
            times.PutBack();
            here = -1;
            eye.Walker = null;
            tools.Serve(null);
            Open();
        }

        void Pause()
        {
            if (overlay.Menu.Open) return;
            Catch(false);
            stood = times.Stands;
            times.Stand(true);
            tools.Let();
            overlay.Menu.Tell(choices, overlay.Title.Open);
        }

        void Resume()
        {
            if (!overlay.Menu.Open) return;
            overlay.Menu.Open = false;
            overlay.Release();
            if (overlay.Title.Open) overlay.Title.Again();
            times.Stand(stood);
        }

        /// <summary>Opens the menu or closes it, goes to the title or into the hall, for a film.</summary>
        /// <param name="where">menu, title or enter.</param>
        internal void Turn(string where)
        {
            if (where == "enter") Enter();
            else if (where == "title") ToTitle();
            else Back();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
