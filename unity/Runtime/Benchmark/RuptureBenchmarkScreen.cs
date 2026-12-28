using UnityEngine;

namespace Rupture
{
    // The benchmark's words on screen. Switched off while frames are measured, so drawing it costs them nothing.
    [AddComponentMenu("")]
    sealed class RuptureBenchmarkScreen : MonoBehaviour
    {
        public string text;
        GUIStyle style;

        void OnGUI()
        {
            if (string.IsNullOrEmpty(text)) return;
            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 15, richText = false, padding = new RectOffset(12, 12, 10, 10) };
            var size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(16f, 16f, size.x, size.y), text, style);
        }
    }
}
