using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The Inspector of the <see cref="RuptureManager"/>: its settings, those of the moving limit only while that is on, and in
    /// play how many parts move and lie settled against what is allowed.
    /// </summary>
    [CustomEditor(typeof(RuptureManager))]
    public class RuptureManagerEditor : UnityEditor.Editor
    {
        RuptureManager Manager => (RuptureManager)target;

        /// <inheritdoc />
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var it = serializedObject.GetIterator();
            for (bool enter = true; it.NextVisible(enter); enter = false)
                if (it.name != "m_Script") Field(it);
            serializedObject.ApplyModifiedProperties();
            if (Application.isPlaying) InPlay(Manager);
        }

        // Whether a setting belongs to one that is switched on or off, and if that is on.
        (bool below, bool on) Below(string name) => name switch
        {
            nameof(RuptureManager.behindCamera) or nameof(RuptureManager.behindTime) or nameof(RuptureManager.behindDistance) or nameof(RuptureManager.removeBehind) => (true, Manager.freezeBehind),
            nameof(RuptureManager.fewestBodies) or nameof(RuptureManager.physicsShare) or nameof(RuptureManager.frameRateToKeep) => (true, Manager.adaptBodies),
            nameof(RuptureManager.piecesAheadTime) or nameof(RuptureManager.readyForFirstBlow) or nameof(RuptureManager.readyToBurst) => (true, Manager.piecesAhead > 0),
            _ => (false, true),
        };

        void Field(SerializedProperty property)
        {
            var (below, on) = Below(property.name);
            if (!on) return;
            if (below) EditorGUI.indentLevel++;
            RuptureGUI.FieldWithUnit(property);
            if (below) EditorGUI.indentLevel--;
            switch (property.name)
            {
                case nameof(RuptureManager.behindCamera) when !Manager.behindCamera:
                    var main = Camera.main;
                    if (main) EditorGUILayout.HelpBox($"The main camera is used: {main.name}.", MessageType.Info);
                    else EditorGUILayout.HelpBox("There is no main camera in the scene: until there is one, nothing is frozen.", MessageType.Warning);
                    break;
                case nameof(RuptureManager.adaptBodies) when Manager.adaptBodies && InScene<RuptureWorld>.All.Length > 0:
                    EditorGUILayout.HelpBox("This level has a Rupture World, which makes every round the same, so the limit does not move here.", MessageType.Info);
                    break;
                case nameof(RuptureManager.readyToBurst) when Manager.readyToBurst && InScene<RuptureWorld>.All.Length > 0:
                    EditorGUILayout.HelpBox("This level has a Rupture World, which makes every round the same, so these pieces wait switched off here.", MessageType.Info);
                    break;
                case nameof(RuptureManager.mergeLoosePieces) when Manager.mergeLoosePieces && EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL:
                    EditorGUILayout.HelpBox("The build is set to Web: with WebGL each piece is drawn by itself, as without this.", MessageType.Info);
                    break;
            }
        }

        static void InPlay(RuptureManager manager)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("In play", EditorStyles.boldLabel);
            Bar("Parts moving", BakedBuilding.ActiveBodies, RuptureManager.BodyLimit, BodyBudget.MostIsOwn);
            Bar("Parts settled", BakedBuilding.FrozenBodies, BakedBuilding.MaxSettled, BodyBudget.MostSettledIsOwn);
            if (manager.piecesAhead > 0 && BreakableObject.Everything.Count > 0) Bar("Pieces made ahead", ReadyPieces.Waiting, manager.piecesAhead, false);
            if (manager.mergeLoosePieces) EditorGUILayout.LabelField(new GUIContent("Pieces drawn together", $"Pieces of broken objects that are drawn in shared meshes, and in how many draws. A shadow draws each again. From {MergedLoose.Fewest} pieces on. See-through ones stay as they are, and so do those with more than one set of texture coordinates in a shader of your own."), new GUIContent(MergedLoose.Pieces > 0 ? $"{MergedLoose.Pieces} in {MergedLoose.Draws} draws" : "none"));
            if (manager.freezeBehind) EditorGUILayout.LabelField("Stopped behind the camera", $"{manager.HeldBehind}");
            Costs(manager);
        }

        // What the loose parts cost, both ways: they are moved, and they are drawn.
        static void Costs(RuptureManager manager)
        {
            manager.Watch();
            EditorGUILayout.LabelField(new GUIContent("Physics in a frame", "What the physics steps of a frame take, and with Adapt Bodies on how much they may."), new GUIContent(Of(manager.PhysicsMs, manager.PhysicsMsAllowed, manager.adaptBodies)));
            EditorGUILayout.LabelField(new GUIContent("Drawing in a frame", "What the game's thread takes to draw the scene. The number of draws is that of what is loose or opened up in baked buildings: a shadow draws each again."), new GUIContent($"{ImpactText.Ms(manager.DrawMs)}, {RuptureManager.LooseDraws} draws for loose parts"));
            EditorGUILayout.LabelField(new GUIContent("Whole frame", "From one frame to the next, and with Adapt Bodies on how long it may be."), new GUIContent(Of(manager.FrameMs, manager.FrameMsAllowed, manager.adaptBodies)));
            if (RuptureManager.MergesSooner) EditorGUILayout.LabelField("Settled rubble", "merged sooner: frames are still too long");
        }

        static string Of(float ms, float allowed, bool counts) => counts ? $"{ImpactText.Ms(ms)} of {ImpactText.Ms(allowed)}" : ImpactText.Ms(ms);

        static void Bar(string name, int now, int most, bool inCode)
        {
            var rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), new GUIContent(name));
            EditorGUI.ProgressBar(rect, now / Mathf.Max(1f, most), $"{now} of {most}{(inCode ? ", set by a script" : string.Empty)}");
        }
    }
}
