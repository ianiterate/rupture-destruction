using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Showcase
{
    /// <summary>
    /// Plays the showcase by itself, for a check or a film. On the command line: --chapter 6 begins in that one, --title yes at the title, --steps n ends it,
    /// --shots folder saves a picture every --each steps, and --do "50:tool Ball; 60:use 0,3,4" does things in those physics steps (see
    /// <see cref="TakeWords"/>). Without pictures it goes as fast as it would for a player, says how long its frames took, and with --sound file keeps
    /// what would be heard. --picture Low draws it as on a laptop.
    /// </summary>
    sealed class Take
    {
        const int Settles = 50;     // steps after which it is timed

        static readonly char[] colon = { ':' }, space = { ' ' }, semicolon = { ';' };

        readonly Showcase of;
        readonly TakeWords words;
        readonly List<(int step, string what, string with)> script = new();
        readonly Pace pace = new();
        readonly float began = Time.realtimeSinceStartup;
        string folder, sound;
        Tape tape;
        bool isCut;
        int step, last, shown = -1, each = 1;
        (int wide, int high) size = (1920, 1080);
        RenderTexture picture, small, over;
        Color32[] below;

        Take(Showcase of) => (this.of, words) = (of, new TakeWords(of));

        /// <summary>The chapter it begins in, from 0.</summary>
        internal int Chapter { get; private set; }

        /// <summary>It begins at the title.</summary>
        internal bool AtTitle { get; private set; }

        /// <summary>How fine the picture is.</summary>
        internal Picture Picture { get; private set; } = Picture.High;

        /// <summary>What the command line asks for; null if it asks for nothing.</summary>
        /// <param name="of">The showcase.</param>
        internal static Take Asked(Showcase of)
        {
            string[] given = Environment.GetCommandLineArgs();
            if (Array.IndexOf(given, "--steps") < 0) return null;
            var take = new Take(of);
            for (int i = 1; i < given.Length; i++) if (given[i - 1].StartsWith("--", StringComparison.Ordinal)) take.Hear(given[i - 1], given[i]);
            take.Begin();
            return take;
        }

        // Every frame is one physics step long, however long it takes to draw.
        void Begin()
        {
            if (sound != null) of.Eye.GetComponent<Limiter>().Tape = tape = new Tape();
            if (folder == null) return;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            Directory.CreateDirectory(folder);
            // (The hall is drawn as the picture is: in one of 8 bits nothing could glow, and without this its edges would be rough.)
            picture = new RenderTexture(size.wide, size.high, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { antiAliasing = 4 };
            small = new RenderTexture(size.wide, size.high, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            of.Eye.Camera.targetTexture = picture;
            // (The screen is drawn apart, and laid over the picture when it is kept.)
            over = new RenderTexture(size.wide, size.high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var panel = of.Document.panelSettings = UnityEngine.Object.Instantiate(of.Document.panelSettings);
            (panel.targetTexture, panel.clearColor, panel.colorClearValue) = (over, true, Color.clear);
        }

        void Hear(string what, string value)
        {
            switch (what)
            {
                case "--chapter": Chapter = Whole(value) - 1; break;
                case "--title": AtTitle = value == "yes"; break;
                case "--steps": last = Whole(value); break;
                case "--shots": folder = value; break;
                case "--sound": sound = value; break;
                case "--picture": Picture = Enum.Parse<Picture>(value); break;
                case "--each": each = Whole(value); break;
                case "--size": size = (Whole(value.Split('x')[0]), Whole(value.Split('x')[1])); break;
                case "--do": foreach (string one in value.Split(semicolon, StringSplitOptions.RemoveEmptyEntries)) Add(one.Trim()); break;
                default: break;     // (Unity's own)
            }
        }

        void Add(string line)
        {
            string[] both = line.Split(colon, 2), parts = both[1].Trim().Split(space, 2);
            script.Add((Whole(both[0]), parts[0], parts.Length > 1 ? parts[1] : ""));
        }

        static int Whole(string text) => int.Parse(text, CultureInfo.InvariantCulture);

        /// <summary>A physics step begins. In a chapter the first is the one in which everything in the hall has been cut: a film may run faster than that takes.</summary>
        internal void Step()
        {
            if (!AtTitle && !isCut && !Cut()) return;
            step++;
            foreach (var (at, what, with) in script) if (at == step) words.Do(what, with);
        }

        bool Cut()
        {
            isCut = Array.TrueForAll(UnityEngine.Object.FindObjectsByType<BreakableObject>(), one => one.IsReady);
            if (isCut) Tell("all is cut");
            return isCut;
        }

        /// <summary>Says when something was done.</summary>
        /// <param name="what">What was.</param>
        internal void Tell(string what) => Debug.Log($"Showcase: {what} {Time.realtimeSinceStartup - began:0.0} s after it began");

        /// <summary>A frame is over: what it drew is kept.</summary>
        internal void Drawn()
        {
            if (folder == null && step > Settles) pace.Add(Time.unscaledDeltaTime, step);
            if (folder != null && step > 0 && step % each == 0 && step != shown)
            {
                shown = step;
                string file = $"{folder}/f_{step:0000}.jpg";
                Graphics.Blit(picture, small);
                AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, got => below = got.GetData<Color32>().ToArray());
                AsyncGPUReadback.Request(over, 0, TextureFormat.RGBA32, got => Mixed.Keep(file, below, got.GetData<Color32>().ToArray(), size.wide, size.high));
            }

            if (last <= 0 || step < last) return;
            End();
        }

        void End()
        {
            AsyncGPUReadback.WaitAllRequests();
            tape?.Keep(sound, AudioSettings.outputSampleRate);
            if (folder == null) Debug.Log($"Showcase: {pace}");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit();
#endif
        }
    }
}
