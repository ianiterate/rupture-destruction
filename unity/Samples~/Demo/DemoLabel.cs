using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>A line of text drawn on screen at this object's place in the scene: the name under a demo's exhibit.</summary>
    public class DemoLabel : MonoBehaviour
    {
        /// <summary>What it says.</summary>
        [Tooltip("What it says.")]
        public string text = "";

        static GUIStyle style;

        void OnGUI()
        {
            var view = Camera.main;
            if (!view || text.Length == 0) return;
            Vector3 at = view.WorldToScreenPoint(transform.position);
            if (at.z <= 0f) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 15, fontStyle = FontStyle.Bold };
            var box = new Rect(at.x - 110f, Screen.height - at.y, 220f, 44f);
            var was = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(box.x + 1f, box.y + 1f, box.width, box.height), text, style);
            GUI.color = Color.white;
            GUI.Label(box, text, style);
            GUI.color = was;
        }
    }
}
