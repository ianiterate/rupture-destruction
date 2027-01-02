using System.Collections.Generic;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The Baked Building inspector: the baked asset and what it holds up front, every tuning number
    /// folded away under Tuning. The defaults suit most buildings.
    /// </summary>
    [CustomEditor(typeof(BakedBuilding))]
    [CanEditMultipleObjects]
    public class BakedBuildingEditor : UnityEditor.Editor
    {
        const double Rest = 1.0;              // s between one look at what can be merged and the next

        static bool tuning;

        string merging;
        string bricks;                        // what there is to say of the brick of the bake it was counted of
        BakedElement[] bricksOf;
        double mergingAt = double.NegativeInfinity;

        // How it gives way and crumbles is a matter of taste, so it is up front.
        static readonly string[] Crumbling =
        {
            nameof(BakedBuilding.giveWayTime), nameof(BakedBuilding.raggedBreak), nameof(BakedBuilding.largeToSmall), nameof(BakedBuilding.landingCrackReach), nameof(BakedBuilding.chunkSize), nameof(BakedBuilding.chunkAmount), nameof(BakedBuilding.debrisBelow),
        };

        // What its brick does, with what that can cost right under it.
        static readonly string[] Brick = { nameof(BakedBuilding.looseBricksFall), nameof(BakedBuilding.bricksStickOut) };

        // Whether its small rubble stays, as well.
        static readonly string[] Leaving =
        {
            nameof(BakedBuilding.pieceLife), nameof(BakedBuilding.pieceLifeBelow), nameof(BakedBuilding.lifeFromRest), nameof(BakedBuilding.pieceEnd), nameof(BakedBuilding.endTime),
        };

        // How it carries its load, too: whether as a whole or part by part, and how much more than its own.
        static readonly string[] Carrying =
        {
            nameof(BakedBuilding.strain), nameof(BakedBuilding.strainTime), nameof(BakedBuilding.uneven), nameof(BakedBuilding.bending), nameof(BakedBuilding.bendingSafety),
            nameof(BakedBuilding.safety), nameof(BakedBuilding.rubbleCarries), nameof(BakedBuilding.pushShare),
        };

        static readonly HashSet<string> UpFront = new(Crumbling) { "m_Script", nameof(BakedBuilding.structure) };

        static BakedBuildingEditor()
        {
            UpFront.UnionWith(Carrying);
            UpFront.UnionWith(Leaving);
            UpFront.UnionWith(Brick);
        }

        BakedBuilding Building => (BakedBuilding)target;

        bool One => !serializedObject.isEditingMultipleObjects;

        /// <inheritdoc />
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            RuptureProblems.Draw(targets);
            serializedObject.Update();
            StructureSection();
            CarryingSection();
            Section("Giving way and crumbling", Crumbling);
            Section("Brick", Brick);
            BrickLine();
            Section("Small rubble", Leaving);
            if (Application.isPlaying && One && Building.PieceCount > 0) PlaySection(Building);
            TuningSection();
            serializedObject.ApplyModifiedProperties();
        }

        void StructureSection()
        {
            var structure = serializedObject.FindProperty(nameof(BakedBuilding.structure));
            EditorGUILayout.PropertyField(structure);
            if (!One) return;
            if (structure.objectReferenceValue is BakedStructure baked)
            {
                EditorGUILayout.HelpBox(StructureBaker.Describe(baked), MessageType.None);
                RuptureGUI.ImpactLine(Building.GetComponent<BreakableBuilding>(), baked);
            }
            else EditorGUILayout.HelpBox("No baked structure: add a Breakable Building to the building's root and press Bake.", MessageType.Info);
        }

        void Section(string heading, string[] settings)
        {
            EditorGUILayout.LabelField(heading, EditorStyles.boldLabel);
            foreach (string name in settings) if (Applies(name)) RuptureGUI.FieldWithUnit(serializedObject.FindProperty(name));
        }

        // How much Loose Bricks Fall can bring down, once there is a bake.
        void BrickLine()
        {
            if (!One || Building.structure is not { } baked || !baked || baked.elements.Length == 0) return;
            if (bricksOf != baked.elements) (bricksOf, bricks) = (baked.elements, BrickCount.Of(baked).Describe());
            EditorGUILayout.HelpBox(bricks, MessageType.None);
        }

        void CarryingSection()
        {
            Section("Carrying its load", Carrying);
            serializedObject.ApplyModifiedProperties();   // so the preview is of what the fields now say
            if (One && Building.strain && !Application.isPlaying) LoadPreviewPanel.Draw(Building);
        }

        // Whether a setting does anything as the others are set.
        bool Applies(string name) => name switch
        {
            nameof(BakedBuilding.strainTime) or nameof(BakedBuilding.uneven) or nameof(BakedBuilding.bending) => On(nameof(BakedBuilding.strain)),
            nameof(BakedBuilding.bendingSafety) => On(nameof(BakedBuilding.strain)) && On(nameof(BakedBuilding.bending)),
            nameof(BakedBuilding.pieceLifeBelow) or nameof(BakedBuilding.lifeFromRest) or nameof(BakedBuilding.pieceEnd) => SmallOnesLeave,
            nameof(BakedBuilding.bricksStickOut) => On(nameof(BakedBuilding.looseBricksFall)),
            nameof(BakedBuilding.endTime) => SmallOnesLeave && serializedObject.FindProperty(nameof(BakedBuilding.pieceEnd)).enumValueIndex is (int)PieceEnd.Sink or (int)PieceEnd.Shrink,
            _ => true,
        };

        bool SmallOnesLeave
        {
            get
            {
                var life = serializedObject.FindProperty(nameof(BakedBuilding.pieceLife));
                return life.floatValue > 0f || life.hasMultipleDifferentValues;
            }
        }

        bool On(string name)
        {
            var property = serializedObject.FindProperty(name);
            return property.boolValue || property.hasMultipleDifferentValues;
        }

        static void PlaySection(BakedBuilding building)
        {
            EditorGUILayout.LabelField("Standing", $"{building.StandingPieces} of {building.PieceCount} pieces");
            EditorGUILayout.LabelField(
                new GUIContent("Most strained part", "How much the hardest pressed part of it carries, as a share of the most it can. Over 100% it gives way."), new GUIContent($"{building.Stress * 100f:0}%"));
            if (building.Hottest > HeatLimits.Cold)
                EditorGUILayout.LabelField(
                    new GUIContent("Hottest part", "How hot the hottest part of it is, in what a Rupture Heater gives it."), new GUIContent($"{building.Hottest:0} degrees C"));
            if (building.strain)
                StrainView.Shown = EditorGUILayout.Toggle(
                    new GUIContent("Show loads", "Colours the building in the Scene view by what each part carries: green no more than it was made for, yellow halfway to its limit, red at its limit or over."), StrainView.Shown);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Collapse", "Bring it down now, bottom up over three seconds."))) building.Collapse();
                if (GUILayout.Button(new GUIContent("Restore", "Put it back whole."))) building.Restore();
            }
        }

        void TuningSection()
        {
            tuning = EditorGUILayout.Foldout(tuning, "Tuning", true);
            if (!tuning) return;
            EditorGUI.indentLevel++;
            var it = serializedObject.GetIterator();
            for (bool enter = true; it.NextVisible(enter); enter = false)
            {
                if (UpFront.Contains(it.name)) continue;
                EditorGUILayout.PropertyField(it, true);
                if (it.name == nameof(BakedBuilding.mergeOnGpu) && One && Building.mergeDraws && Building.structure) MergingLine();
            }

            EditorGUI.indentLevel--;
        }

        // What of it is merged, what is not and why: right under the settings. (In play nothing of that changes.)
        void MergingLine()
        {
            if (merging == null || (!Application.isPlaying && Event.current.type == EventType.Layout && EditorApplication.timeSinceStartup - mergingAt > Rest))
            {
                merging = UnmergedParts.Of(Building.structure).Describe(!Building.mergeOnGpu || !MergedCard.IsPossible);
                if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL) merging += "\n" + PlacedMaterials.Describe(Building.structure);
                mergingAt = EditorApplication.timeSinceStartup;
            }

            EditorGUILayout.HelpBox(merging, MessageType.None);
        }
    }
}
