using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The tools, the one that is in hand, and the mouse that uses it.</summary>
    public sealed class Toolbox : MonoBehaviour
    {
        HandTool[] all, hand = Array.Empty<HandTool>();
        Thrown thrown;
        Held hands;
        Eye eye;
        bool held;
        Vector3? led;

        /// <summary>Another tool was taken up.</summary>
        internal event Action Changed;

        /// <summary>One is about to be used.</summary>
        internal event Action Used;

        /// <summary>All there are, in the order of the bar.</summary>
        internal IReadOnlyList<HandTool> All => all;

        /// <summary>The tools of this chapter.</summary>
        internal IReadOnlyList<HandTool> Hand => hand;

        /// <summary>The one in hand.</summary>
        internal HandTool Now { get; private set; }

        /// <summary>Whether it can be used now.</summary>
        internal bool Usable { get; set; } = true;

        /// <summary>Puts them there.</summary>
        /// <param name="under">What they go under.</param>
        /// <param name="eye">The camera they are used from.</param>
        internal static Toolbox Put(Transform under, Eye eye)
        {
            var made = Made.Of<Toolbox>(under, "Tools");
            made.eye = eye;
            made.thrown = Made.Of<Thrown>(made.transform, "Thrown");
            made.hands = Held.Put(eye);
            made.all = new HandTool[]
            {
                made.Make<BallTool>(), made.Make<RifleTool>(), made.Make<RocketTool>(), made.Make<LaserTool>(), made.Make<SawTool>(), made.Make<FlameTool>(), made.Make<WindTool>(),
                made.Make<TwisterTool>(), made.Make<ShockTool>(), made.Make<ChargeTool>(), made.Make<CarveTool>(), made.Make<TouchTool>(), made.Make<TakeTool>(), made.Make<TruckTool>(),
                made.Make<CannonTool>(), made.Make<GrenadeTool>(),
            };
            return made;
        }

        T Make<T>()
            where T : HandTool
        {
            var made = Made.Of<T>(transform, typeof(T).Name);
            made.name = made.Title;
            made.Thrown = thrown;
            return made;
        }

        /// <summary>Lays out the tools of a chapter.</summary>
        /// <param name="chapter">It; null for none.</param>
        internal void Serve(Chapter chapter)
        {
            Let();
            if (Now) Now.Away();
            Clear();
            foreach (var one in all) one.In = chapter;
            hand = chapter ? chapter.Tools.Select(name => all.First(one => one.Title == name)).ToArray() : Array.Empty<HandTool>();
            Now = hand.FirstOrDefault();
            Arm();
        }

        /// <summary>Takes one up.</summary>
        /// <param name="which">Its place among those of the chapter.</param>
        internal void Take(int which)
        {
            if (which < 0 || which >= hand.Length || hand[which] == Now) return;
            Let();
            if (Now) Now.Away();
            Now = hand[which];
            Arm();
            Changed?.Invoke();
        }

        /// <summary>Takes one up by its name, for a film.</summary>
        internal void Take(string name) => Take(Array.FindIndex(hand, one => one.Title == name));

        /// <summary>Takes up the next one, or the one before.</summary>
        /// <param name="by">1 or -1.</param>
        internal void Next(int by) { if (hand.Length > 0) Take((Array.IndexOf(hand, Now) + by + hand.Length) % hand.Length); }

        // Whoever walks has it in their hands.
        void Arm()
        {
            var grip = eye.Walker && Now ? Now.Grip : null;
            foreach (var one in all) one.Held = null;
            if (grip != null) Now.Held = hands;
            hands.Take(grip);
            if (grip != null) hands.Ready(Now.In.Common.Impacts);
        }

        /// <summary>Presses the button.</summary>
        /// <param name="at">For a film: on this point of the world, not at the mouse.</param>
        internal void Press(Vector3? at = null)
        {
            if (!Usable || !Now) return;
            Used?.Invoke();
            (led, held) = (at, true);
            Now.Press(Aimed());
        }

        /// <summary>For a film: draws the mouse to a point.</summary>
        internal void Lead(Vector3 to) => led = to;

        /// <summary>Turns the one in hand.</summary>
        internal void Turn() { if (Now) Now.Turn(); }

        /// <summary>The wheel turns while the button is held.</summary>
        /// <param name="by">1 away from the hand, -1 towards it.</param>
        /// <returns>Whether the tool had a use for it.</returns>
        internal bool Wheel(int by) => held && Now && Now.Wheel(by);

        /// <summary>Lets the button go.</summary>
        internal void Let()
        {
            if (held && Now) Now.Let();
            (held, led) = (false, null);
        }

        /// <summary>Takes away what was thrown and placed.</summary>
        internal void Clear()
        {
            thrown.Clear();
            foreach (var one in all) one.Clear();
        }

        Aim Aimed() => led is { } point ? Aim.At(eye.Camera, point) : eye.Walker ? Aim.Ahead(eye.Camera) : Aim.Of(eye.Camera, Keys.Mouse);

        void FixedUpdate()
        {
            if (!Now) return;
            if (!Usable)
            {
                Let();
                Now.Away();
                return;
            }

            var aim = Aimed();
            Now.Point(aim);
            if (held) Now.Hold(aim, Time.fixedDeltaTime);
        }
    }
}
