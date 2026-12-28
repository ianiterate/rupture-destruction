using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The Inspector of a <see cref="RuptureRecorder"/>: with the buttons of a tape recorder.</summary>
    [CustomEditor(typeof(RuptureRecorder))]
    [CanEditMultipleObjects]
    sealed class RuptureRecorderEditor : RuptureComponentEditor
    {
        /// <inheritdoc />
        private protected override void InPlay()
        {
            var recorder = (RuptureRecorder)target;
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(recorder.IsRecording))
                    if (GUILayout.Button(new GUIContent("Record", "Start a new recording; the old one is dropped."))) recorder.Record();
                using (new EditorGUI.DisabledScope(!recorder.IsRecording))
                    if (GUILayout.Button(new GUIContent("Stop", "End the recording."))) recorder.Stop();
                using (new EditorGUI.DisabledScope(recorder.IsRecording || recorder.Duration <= 0f))
                {
                    if (GUILayout.Button(new GUIContent("Rewind", "Play it backwards to the start."))) recorder.Rewind();
                    if (GUILayout.Button(new GUIContent("Play", "Play it from the start."))) recorder.Play();
                }
            }
        }
    }
}
