using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // Whether the links between the pieces are drawn, and the box that breaks.
    public partial class BreakableObjectEditor
    {
        static bool ShowLinks { get => EditorPrefs.GetBool("Rupture.ShowObjectLinks", false); set => EditorPrefs.SetBool("Rupture.ShowObjectLinks", value); }

        static void LinksToggle()
        {
            EditorGUI.BeginChangeCheck();
            bool show = EditorGUILayout.Toggle(new GUIContent(
                "Show Links",
                "With Hold Together and the break preview on: draws in the scene view which pieces touch (green) and which are fixed (orange), those inside a Rupture Foundation box or, with none, at the base."), ShowLinks);
            if (!EditorGUI.EndChangeCheck()) return;
            ShowLinks = show;
            SceneView.RepaintAll();
        }

        readonly UnityEditor.IMGUI.Controls.BoxBoundsHandle regionBox = new();

        // The box that breaks, with handles on its faces.
        void RegionHandle(BreakableObject b)
        {
            using (new Handles.DrawingScope(new Color(1f, 0.35f, 0.2f, 1f), b.transform.localToWorldMatrix))
            {
                regionBox.center = b.breakRegion.center; regionBox.size = b.breakRegion.size;
                EditorGUI.BeginChangeCheck();
                regionBox.DrawHandle();
                if (!EditorGUI.EndChangeCheck()) return;
                Undo.RecordObject(b, "Change where it breaks");
                b.breakRegion = new Bounds(regionBox.center, regionBox.size);
                MarkStale();
            }
        }
    }
}
