using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rupture.Showcase
{
    /// <summary>
    /// What a film can have done: tool name, use x,y,z (press and let go there, in the bay), hold x,y,z, lead x,y,z, let, wheel notches, key name, down name, up name,
    /// seek s, play speed, rewind, back, deed n, view yaw,pitch,distance, look x,y,z, go n, speed share, menu, enter, title, set option value, tab n,
    /// point option, search word, list, say. For whoever walks: catch yes or no, aim x,y,z (to look there), sights up or down, fire (until let).
    /// </summary>
    sealed class TakeWords
    {
        static readonly char[] space = { ' ' };

        readonly Showcase of;

        /// <summary>Initializes a new instance of the <see cref="TakeWords"/> class.</summary>
        /// <param name="of">The showcase.</param>
        internal TakeWords(Showcase of) => this.of = of;

        static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);

        static Vector3 Three(string text)
        {
            string[] parts = text.Split(',');
            return new Vector3(Number(parts[0]), Number(parts[1]), Number(parts[2]));
        }

        Vector3 There(string text) => of.Now.transform.TransformPoint(Three(text));

        /// <summary>Does one.</summary>
        /// <param name="what">The word.</param>
        /// <param name="with">What comes after it.</param>
        internal void Do(string what, string with)
        {
            if (!Hands(what, with) && !Time(what, with) && !Panel(what, with)) Debug.LogWarning($"{what} means nothing to the showcase");
        }

        bool Hands(string what, string with)
        {
            var eye = of.Eye;
            switch (what)
            {
                case "tool": of.Tools.Take(with); return true;
                case "use": of.Tools.Press(There(with)); of.Tools.Let(); return true;
                case "hold": of.Tools.Press(There(with)); return true;
                case "lead": of.Tools.Lead(There(with)); return true;
                case "let": of.Tools.Let(); return true;
                case "wheel": of.Tools.Wheel((int)Number(with)); return true;
                case "key": of.Press(Enum.Parse<Key>(with)); return true;
                case "down" or "up": Keys.Hold(Enum.Parse<Key>(with), what == "down"); return true;
                case "aim": eye.Walker.LookAt(There(with)); return true;
                case "sights": eye.Walker.Aims = with == "up"; return true;
                case "catch": of.Catch(with == "yes"); return true;
                case "fire": of.Tools.Press(); return true;
                case "view": eye.Look(new View(eye.Now.At, Three(with).x, Three(with).y, Three(with).z)); return true;
                case "look": eye.Look(eye.Now.To(Three(with))); return true;
                default: return false;
            }
        }

        bool Time(string what, string with)
        {
            switch (what)
            {
                case "seek": of.Times.Seek(Number(with)); return true;
                case "play": of.Times.Play(Number(with)); return true;
                case "rewind": of.Times.Rewind(); return true;
                case "back": of.Times.PutBack(); return true;
                case "deed": of.Now.Deeds[(int)Number(with)].Do(); return true;
                case "go": of.Go((int)Number(with) - 1, true); return true;
                case "speed": of.Overlay.Time.Speed = Number(with); return true;
                case "enter" or "title" or "menu": of.Turn(what); return true;
                default: return false;
            }
        }

        bool Panel(string what, string with)
        {
            var options = of.Overlay.Options;
            switch (what)
            {
                case "tab": options.Turn((int)Number(with)); return true;
                case "point": options.Point(with); return true;
                case "advanced": options.Unfold(with != "no"); return true;
                case "search": options.Search(with); return true;
                case "set": Set(options.Now, with.Split(space, 2)); return true;
                case "list": foreach (var one in options.Now.Options) Debug.Log($"Take: {one.On.Title} / {one.Heading} / {one.Name} = {one.Say(one.Value)} [{one.Kind}] {(one.IsMoved ? "MOVED " : "")}{(one.Does ? "" : "(does nothing now)")}"); return true;
                case "say": Debug.Log($"Take: {(of.Now ? of.Now.Status : "at the title")}"); return true;
                default: return false;
            }
        }

        static void Set(Subject on, string[] what)
        {
            var one = on.Named(what[0]);
            one.Value = one.Kind switch
            {
                OptionKind.Switch => bool.Parse(what[1]),
                OptionKind.Number => one.Made(Number(what[1])),
                OptionKind.Choice => Enum.Parse(one.Type, what[1]),
                OptionKind.Matter => Matters.Named(what[1]),
                OptionKind.Numbers => Numbers.Join(what[1].Split(',').Select(Number).ToArray(), one.Start),
                _ => what[1],
            };
        }
    }
}
