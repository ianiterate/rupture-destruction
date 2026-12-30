using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rupture.Showcase
{
    /// <content>The keyboard and the mouse: whose they are now, and what they do in the hall.</content>
    public sealed partial class Showcase
    {
        static readonly Key[] known = Array.FindAll((Key[])Enum.GetValues(typeof(Key)), one => one is >= Key.Digit1 and <= Key.Digit0 or Key.E or Key.T or Key.R or Key.Space or Key.H or Key.F or Key.Q or Key.PageUp or Key.PageDown);

        bool drags;     // the view is turned: the button went down over the hall, wherever the mouse is now
        bool caught;    // the mouse turns the head of whoever walks
        bool locked;    // and the window has it for itself (where there is such a thing: a remote screen may not have it)

        /// <summary>Whether the mouse turns the head of whoever walks.</summary>
        internal bool Caught => caught;

        void Hear()
        {
            bool typed = overlay.IsTyping;      // (before Escape takes it out of the field)
            Keys.Free = here >= 0 && !overlay.Menu.Open && !typed;
            if (Keys.Down(Key.Escape) && !typed) Back();
            var mouse = Mouse.current;
            if (mouse != null && take == null) Point(mouse);     // (a film has its own hands)
            if (!Keys.Free) return;
            foreach (var key in known) if (Keys.Down(key)) Press(key);
        }

        void Point(Mouse mouse)
        {
            if (mouse.leftButton.wasReleasedThisFrame) tools.Let();
            if (here < 0 || overlay.Menu.Open) return;
            if (eye.Walker)
            {
                if (!eye.Flies) Aim(mouse, eye.Walker);
                return;
            }

            bool over = overlay.Covers(Keys.Mouse), turns = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame) drags = !over;
            if (!turns) drags = false;
            if (mouse.leftButton.wasPressedThisFrame && !over)
            {
                overlay.Release();
                tools.Press();
            }

            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f && tools.Wheel(wheel > 0f ? 1 : -1)) return;
            if (drags || (!turns && !over)) eye.Take(mouse);
        }

        // A click takes hold of the mouse, and fires nothing. From then on it turns the head, until Escape, or until the window loses it.
        void Aim(Mouse mouse, Walker who)
        {
            bool down = mouse.leftButton.wasPressedThisFrame;
            if (!caught)
            {
                if (down && !overlay.Covers(Keys.Mouse)) Catch(true);
                return;
            }

            bool has = Cursor.lockState == CursorLockMode.Locked;
            if (locked && !has)
            {
                Catch(false);
                return;
            }

            locked = has;

            who.Look(mouse.delta.ReadValue());
            who.Aims = mouse.rightButton.isPressed;
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f) tools.Next(wheel > 0f ? -1 : 1);
            if (down) tools.Press();
        }

        /// <summary>Takes hold of the mouse for whoever walks, or lets it go.</summary>
        internal void Catch(bool on)
        {
            if (on == caught) return;
            (caught, locked) = (on, false);
            overlay.Release();
            overlay.Aim(on);
            if (!on) tools.Let();
            if (!on && eye.Walker) eye.Walker.Aims = false;
            Tell();
            if (take != null) return;       // (A film needs no mouse.)
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        // How the tool in hand is used.
        void Tell()
        {
            string hint = tools.Now ? tools.Now.Hint : "";
            if (eye.Walker) hint = caught ? $"{hint}  /  Right button: look closely  /  W A S D: walk, Shift: run  /  Esc: let go of the mouse" : "Click into the range to take aim";
            overlay.Tools.Tell(hint);
        }

        // Escape: the mouse is let go; else out of the menu, or into it.
        void Back()
        {
            if (caught) Catch(false);
            else if (overlay.Menu.Open) Resume();
            else Pause();
        }
    }
}
