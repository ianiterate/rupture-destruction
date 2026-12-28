using UnityEditor;

namespace Rupture.Editor
{
    /// <summary>Fits a Rupture sample's materials to the project's render pipeline when the sample is imported.</summary>
    sealed class SampleImport : AssetPostprocessor
    {
        const string Waiting = "Rupture.SampleImport.Waiting";

#pragma warning disable S1172 // Unity calls it with these four lists, used or not.
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
#pragma warning restore S1172
        {
            foreach (string path in imported)
            {
                if (!path.StartsWith(SampleMaterialFitter.SamplesFolder, System.StringComparison.Ordinal) || !path.EndsWith(".mat", System.StringComparison.Ordinal)) continue;
                // (After the import has ended: assets cannot be changed while they are being imported.)
                SessionState.SetBool(Waiting, true);
                EditorApplication.delayCall += Fit;
                return;
            }
        }

        // The sample's scripts come with its materials: Unity compiles them and then loads the Editor's code anew, which forgets what was to be done.
        [InitializeOnLoadMethod]
        static void AfterReload()
        {
            if (SessionState.GetBool(Waiting, false)) EditorApplication.delayCall += Fit;
        }

        static void Fit()
        {
            if (!SessionState.GetBool(Waiting, false)) return;
            SessionState.EraseBool(Waiting);
            SampleMaterialFitter.Fit();
        }
    }
}
