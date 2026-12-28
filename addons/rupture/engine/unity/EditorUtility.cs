using System;

namespace UnityEditor;

static class EditorUtility
{
    /// <summary>Called with what is being cut and how far it is, 0 to 1. It returns true to stop.</summary>
    internal static Func<string, float, bool> Progress;
    internal static bool DisplayCancelableProgressBar(string title, string what, float share) => Progress?.Invoke(what, share) ?? false;
    internal static void ClearProgressBar() { }
}
