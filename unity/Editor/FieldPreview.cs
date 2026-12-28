using System.Collections.Generic;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// What a Rupture Field does, shown in the Scene view before the game plays: how far its wave has come some time after it began,
    /// and how much each part of the baked buildings it reaches has got of what it can take (see <see cref="FieldTrial"/>). Nothing
    /// in the scene changes.
    /// </summary>
    static class FieldPreview
    {
        const float Longest = 60f, WithoutEnd = 10f;    // s that the slider goes to: at most, and for a field that does not end by itself

        static readonly Dictionary<BakedBuilding, FieldTrial> trials = new();
        static readonly RuptureField[] one = new RuptureField[1];
        static int made, shown;

        /// <summary>Whether it is on.</summary>
        internal static bool Shown { get; private set; }

        /// <summary>How long after its beginning the field is shown, s.</summary>
        internal static float Seconds { get; private set; }

        [InitializeOnLoadMethod]
        static void Listen()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Drop;
            EditorApplication.playModeStateChanged += _ => Drop();
            // (A bake says that the selection changed when it did not.)
            Selection.selectionChanged += () => { if (!one[0] || Selection.activeGameObject != one[0].gameObject) Drop(); };
            SceneView.duringSceneGui += _ => Draw();
        }

        /// <summary>The switch, the slider and what comes of the field, for its inspector.</summary>
        internal static void Panel(RuptureField field)
        {
            bool on = EditorGUILayout.Toggle(new GUIContent(
                "Preview field",
                "Shows in the Scene view what the field does. Move the slider to see it so many seconds after it begins: how far its wave has come, and how much each part of a baked building has got of what it can take. Green: hardly anything. Yellow: halfway. Red: it breaks or gives way. Cover is not counted. Nothing in the scene changes. No Play mode needed."), Shown);
            if (!on) { if (Shown) { Drop(); SceneView.RepaintAll(); } return; }
            float ends = field.Ends;
            float to = EditorGUILayout.Slider(new GUIContent("Seconds", "How long after it begins."), Seconds, 0f, float.IsPositiveInfinity(ends) ? WithoutEnd : Mathf.Clamp(Mathf.Ceil(ends * 10f) / 10f, 0.1f, Longest));
            if (!Shown || !Mathf.Approximately(to, Seconds)) SceneView.RepaintAll();
            Show(field, to);
            if (trials.Count > 0) Legend();
            foreach (var (building, trial) in trials)
                EditorGUILayout.HelpBox(trial.Text(building.name), trial.Broken + trial.Over > 0 ? MessageType.Warning : MessageType.None);
            if (!Unbaked(field) && trials.Count == 0) EditorGUILayout.HelpBox("It reaches no building. Loose things move in Play mode only.", MessageType.None);
        }

        // A building that is not baked yet has no parts to colour: it is said, with the button that bakes it.
        static bool Unbaked(RuptureField field)
        {
            var waiting = System.Array.FindAll(Object.FindObjectsByType<BreakableBuilding>(FindObjectsInactive.Exclude), b => !b.baked && Reaches(field, b));
            foreach (var building in waiting)
            {
                EditorGUILayout.HelpBox($"{building.name} is not baked yet: bake it to see what the field does to it.", MessageType.Info);
                if (!GUILayout.Button($"Bake {building.name}")) continue;
                BreakableBuildingEditor.Bake(building);
                GUIUtility.ExitGUI();
            }

            return waiting.Length > 0;
        }

        /// <summary>Whether a field reaches any part of a building that need not be baked, however long it acts.</summary>
        internal static bool Reaches(RuptureField field, BreakableBuilding building) =>
            System.Array.Exists(building.GetComponentsInChildren<MeshFilter>(), part => part.sharedMesh && field.ReachesEver(part.sharedMesh.bounds, part.transform));

        // What the colours say.
        static void Legend()
        {
            Rect row = EditorGUILayout.GetControlRect();
            row.width /= 3f;
            foreach (var (colour, means) in new[] { (LoadColour.Easy, "Holds"), (LoadColour.Near, "Halfway"), (LoadColour.Over, "Breaks") })
            {
                var box = new Rect(row.x, row.y + 4f, 10f, 10f);
                EditorGUI.DrawRect(box, colour);
                EditorGUI.LabelField(new Rect(box.xMax + 5f, row.y, row.width - 15f, row.height), means, EditorStyles.miniLabel);
                row.x += row.width;
            }
        }

        /// <summary>Shows what the field has done by some time after it began.</summary>
        /// <param name="field">The field.</param>
        /// <param name="seconds">That time, s.</param>
        internal static void Show(RuptureField field, float seconds)
        {
            (Shown, Seconds) = (true, seconds);
            Follow(field);
        }

        /// <summary>What the field shown does to a building, or null when it does not reach it.</summary>
        internal static FieldTrial Of(BakedBuilding building) => trials.TryGetValue(building, out var trial) ? trial : null;

        /// <summary>Shows nothing any more.</summary>
        internal static void Drop()
        {
            Forget();
            (Shown, Seconds, one[0]) = (false, 0f, null);
        }

        static void Forget()
        {
            foreach (var trial in trials.Values)
            {
                var copy = trial.Copy;
                trial.Dispose();
                if (copy) Object.DestroyImmediate(copy.gameObject);
            }

            trials.Clear();
            made = shown = 0;
        }

        // Works out again what changed: all of it when a building did, and what the field does when that did, or another time is asked for.
        static void Follow(RuptureField field)
        {
            var buildings = System.Array.FindAll(
                Object.FindObjectsByType<BakedBuilding>(FindObjectsInactive.Exclude), b => b.structure && field.ReachesEver(b.structure.bounds, b.transform));
            var sum = default(System.HashCode);
            foreach (var building in buildings)
            {
                sum.Add(building);
                sum.Add(building.structure);
                sum.Add(building.transform.localToWorldMatrix);
                sum.Add(EditorUtility.GetDirtyCount(building));
            }

            int now = sum.ToHashCode();
            if (now != made || trials.Count != buildings.Length)
            {
                Forget();
                foreach (var building in buildings) trials[building] = new FieldTrial(CopyOf(building));
                made = now;
            }

            sum.Add(field);
            sum.Add(field.transform.localToWorldMatrix);
            sum.Add(EditorUtility.GetDirtyCount(field));
            foreach (Transform point in field.transform) sum.Add(point.position);
            sum.Add(Seconds);
            now = sum.ToHashCode();
            if (now == shown && one[0] == field) return;
            (shown, one[0]) = (now, field);
            foreach (var trial in trials.Values) trial.Work(one, Seconds);
        }

        // (Hidden, never saved and never in play. It stands where the building does: a field looks at places in the scene.)
        static BakedBuilding CopyOf(BakedBuilding building)
        {
            var holder = new GameObject("Rupture field preview") { hideFlags = HideFlags.HideAndDontSave };
            var from = building.transform;
            holder.transform.SetPositionAndRotation(from.position, from.rotation);
            holder.transform.localScale = from.lossyScale;
            var copy = holder.AddComponent<BakedBuilding>();
            EditorUtility.CopySerialized(building, copy);
            return copy;
        }

        static void Draw()
        {
            if (!Shown || !one[0] || Application.isPlaying) return;
            if (Event.current.type == EventType.Layout) Follow(one[0]);
            if (Event.current.type != EventType.Repaint) return;
            using var plain = PlainHandles.Begin();
            foreach (var (building, trial) in trials)
            {
                if (!building) continue;
                var elements = building.structure.elements;
                foreach (int m in trial.BreakingLast)
                    PreviewDraw.Box(building.transform.localToWorldMatrix, elements[m].bounds, 0.03f, LoadColour.Of(trial.ShareOf(m), building.safety));
            }

            FieldLines.Front(one[0], Seconds * one[0].waveSpeed);
        }
    }
}
