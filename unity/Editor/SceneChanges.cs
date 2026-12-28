using UnityEditor;

namespace Rupture.Editor
{
    /// <summary>Counts the changes made to the open scenes, so that what is worked out from them is worked out again only after one.</summary>
    static class SceneChanges
    {
        /// <summary>How many there have been. Another number than before: something changed.</summary>
        internal static int Count { get; private set; }

        [InitializeOnLoadMethod]
        static void Listen()
        {
            EditorApplication.hierarchyChanged += Note;
            Undo.undoRedoPerformed += Note;
            ObjectChangeEvents.changesPublished += (ref ObjectChangeEventStream _) => Note();
        }

        static void Note() => Count++;
    }
}
