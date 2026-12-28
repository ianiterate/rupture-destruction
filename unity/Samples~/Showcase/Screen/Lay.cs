using System;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>Makes what the screen is laid out with. How each looks is written in Screen.uss, under the names given here.</summary>
    static class Lay
    {
        /// <summary>A line of text.</summary>
        /// <param name="text">It.</param>
        /// <param name="looks">Its names in Screen.uss, apart by spaces.</param>
        internal static Label Say(string text, string looks)
        {
            var made = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false };
            return Named(made, looks);
        }

        /// <summary>A part that holds others. The mouse goes through it.</summary>
        internal static VisualElement Box(string looks) => Named(new VisualElement { pickingMode = PickingMode.Ignore }, looks);

        /// <summary>The same, and the mouse does not go through it.</summary>
        internal static VisualElement Pane(string looks) => Named(new VisualElement(), looks);

        /// <summary>A button.</summary>
        /// <param name="text">What it says.</param>
        /// <param name="what">What it does.</param>
        /// <param name="looks">Its names in Screen.uss.</param>
        internal static Button Press(string text, Action what, string looks = "press")
        {
            var made = new Button(what) { text = text, focusable = false, enableRichText = false };
            made.ClearClassList();
            return Named(made, looks + " clicks");
        }

        /// <summary>Gives something its names.</summary>
        /// <typeparam name="T">What it is.</typeparam>
        internal static T Named<T>(this T one, string looks)
            where T : VisualElement
        {
            foreach (string name in looks.Split(' ')) one.AddToClassList(name);
            return one;
        }

        /// <summary>Puts something under another, and gives it back.</summary>
        /// <typeparam name="T">What it is.</typeparam>
        internal static T Put<T>(this VisualElement under, T one)
            where T : VisualElement
        {
            under.Add(one);
            return one;
        }

        /// <summary>Shows something, or takes it out of the layout.</summary>
        internal static void Show(this VisualElement one, bool on) => one.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Whether it is shown.</summary>
        internal static bool Shows(this VisualElement one) => one.style.display != DisplayStyle.None;
    }
}
