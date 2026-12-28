using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Rupture.Samples
{
    /// <summary>The keys and the mouse as the demos read them, under whichever of Unity's two input systems the project uses.</summary>
    static class DemoInput
    {
    #if ENABLE_INPUT_SYSTEM
        /// <summary>A key of the row of numbers went down in this frame.</summary>
        /// <param name="digit">Which: 0 to 9.</param>
        internal static bool Pressed(int digit) => Keyboard.current != null && Keyboard.current[Key.Digit1 + ((digit + 9) % 10)].wasPressedThisFrame;
        internal static bool Reload => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        internal static bool Back => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        internal static bool Hide => Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
        internal static bool Jump => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        internal static bool Run => Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
        /// <summary>The mouse button is held down.</summary>
        internal static bool Held => Mouse.current != null && Mouse.current.leftButton.isPressed;
        internal static bool Clicked => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        internal static Vector3 MousePosition => Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : new Vector3(Screen.width / 2f, Screen.height / 2f);
        /// <summary>How far the mouse went in this frame, pixels.</summary>
        internal static Vector2 MouseMove => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        /// <summary>The arrow keys: x to the right, y up.</summary>
        internal static Vector2 Arrows => Keyboard.current is { } k ? Axes(k.rightArrowKey.isPressed, k.leftArrowKey.isPressed, k.upArrowKey.isPressed, k.downArrowKey.isPressed) : Vector2.zero;
        /// <summary>W A S D, by their place on the keyboard: x to the right, y ahead.</summary>
        internal static Vector2 Steps => Keyboard.current is { } k ? Axes(k.dKey.isPressed, k.aKey.isPressed, k.wKey.isPressed, k.sKey.isPressed) : Vector2.zero;
    #else
        /// <summary>A key of the row of numbers went down in this frame.</summary>
        /// <param name="digit">Which: 0 to 9.</param>
        internal static bool Pressed(int digit) => Input.GetKeyDown(KeyCode.Alpha0 + digit);
        internal static bool Reload => Input.GetKeyDown(KeyCode.R);
        internal static bool Back => Input.GetKeyDown(KeyCode.Escape);
        internal static bool Hide => Input.GetKeyDown(KeyCode.H);
        internal static bool Jump => Input.GetKeyDown(KeyCode.Space);
        internal static bool Run => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        /// <summary>The mouse button is held down.</summary>
        internal static bool Held => Input.GetMouseButton(0);
        internal static bool Clicked => Input.GetMouseButtonDown(0);
        internal static Vector3 MousePosition => Input.mousePosition;
        /// <summary>How far the mouse went in this frame, about in pixels.</summary>
        internal static Vector2 MouseMove => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 20f;
        /// <summary>The arrow keys: x to the right, y up.</summary>
        internal static Vector2 Arrows => Axes(Input.GetKey(KeyCode.RightArrow), Input.GetKey(KeyCode.LeftArrow), Input.GetKey(KeyCode.UpArrow), Input.GetKey(KeyCode.DownArrow));
        /// <summary>W A S D: x to the right, y ahead.</summary>
        internal static Vector2 Steps => Axes(Input.GetKey(KeyCode.D), Input.GetKey(KeyCode.A), Input.GetKey(KeyCode.W), Input.GetKey(KeyCode.S));
    #endif

        static Vector2 Axes(bool right, bool left, bool up, bool down) => new((right ? 1f : 0f) - (left ? 1f : 0f), (up ? 1f : 0f) - (down ? 1f : 0f));
    }
}
