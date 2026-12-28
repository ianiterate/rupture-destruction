using System.Collections.Generic;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The Breakable Building inspector and scene view. The inspector sets the material with one click on a
    /// ready-made one, sums up the pieces, lists any piece nothing holds up, and bakes. While the building is
    /// selected the scene view shows the pieces in their material's colour, the joints between them (green),
    /// where it stands on the ground (orange) and loose pieces (red); after a bake, a slider pulls the baked
    /// parts apart to show how each piece was cut.
    /// </summary>
    [CustomEditor(typeof(BreakableBuilding))]
    public partial class BreakableBuildingEditor : UnityEditor.Editor
    {
        static readonly string[] BakeSettings =
        {
            nameof(BreakableBuilding.keepSurface), nameof(BreakableBuilding.pieceMass), nameof(BreakableBuilding.maxPieces), nameof(BreakableBuilding.glassPieces),
            nameof(BreakableBuilding.sectionHeight), nameof(BreakableBuilding.contactGap), nameof(BreakableBuilding.groundHeight),
        };

        BuildingParts parts;
        bool stale = true, settingsOpen;

        BreakableBuilding Building => (BreakableBuilding)target;

        // As the pieces stand now.
        BuildingParts Parts
        {
            get
            {
                if (stale || parts == null) parts = new BuildingParts(Building);
                stale = false;
                return parts;
            }
        }

        void OnEnable()
        {
            stale = true;
            Undo.undoRedoPerformed += MarkStale;
            EditorApplication.hierarchyChanged += MarkStale;
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= MarkStale;
            EditorApplication.hierarchyChanged -= MarkStale;
            pulledApart.Show();
        }

        void MarkStale()
        {
            stale = true;
            Repaint();
        }

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            MaterialSection();
            PiecesSection(Parts);
            SettingsSection();
            if (serializedObject.ApplyModifiedProperties()) stale = true;
            BakeSection(Building, Parts);
            ViewSection(Building.baked);
        }

        void MaterialSection()
        {
            EditorGUILayout.LabelField("Material", EditorStyles.boldLabel);
            var material = serializedObject.FindProperty(nameof(BreakableBuilding.material));
            EditorGUILayout.PropertyField(material, new GUIContent("Made of", material.tooltip));
            if (RuptureGUI.PresetRow(material)) stale = true;
            var inside = serializedObject.FindProperty(nameof(BreakableBuilding.inside));
            EditorGUILayout.PropertyField(inside, new GUIContent("Inside faces", inside.tooltip));
        }

        static void PiecesSection(BuildingParts of)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Pieces", EditorStyles.boldLabel);
            if (of.elements.Count == 0)
            {
                EditorGUILayout.HelpBox("No pieces yet: give this object children with a Mesh Filter and a Mesh Renderer (walls, slabs, columns, panes), or use GameObject > Rupture > Sample Building.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField($"{of.elements.Count} pieces, about {Tonnes(of.Mass)}, {of.joints.Count} joints");
            foreach (var (name, (count, mass, colour)) in of.byMaterial)
            {
                var row = EditorGUILayout.GetControlRect();
                EditorGUI.DrawRect(new Rect(row.x + 2, row.y + 4, 10, 10), colour);
                EditorGUI.LabelField(new Rect(row.x + 18, row.y, row.width - 18, row.height), name, $"{count} pieces, {Tonnes(mass)}");
            }

            string it = of.loose.Count == 1 ? "it" : "them";
            PieceList(of, of.loose, $"{Pieces(of.loose.Count, "touches", "touch")} nothing and not the ground, so nothing holds {it} up (red in the scene). Move {it} against a neighbour, or put a Breakable Piece on {it} and tick Ignore.");
            PieceList(of, of.flat, $"{Pieces(of.flat.Count, "has", "have")} no thickness (a Plane or Quad, or a mesh with holes), so there is nothing to break. Pieces must be closed solids: use cubes or modelled walls. A floor or ground belongs outside the building, not under Breakable Building.");
        }

        static string Pieces(int count, string does, string do_) => count == 1 ? $"1 piece {does}" : $"{count} pieces {do_}";

        // What is wrong with some of the pieces, and the first few of them, each with a button that selects it.
        static void PieceList(BuildingParts of, List<int> pieces, string wrong)
        {
            const int Most = 6;
            if (pieces.Count == 0) return;
            EditorGUILayout.HelpBox(wrong, MessageType.Warning);
            for (int k = 0; k < Mathf.Min(pieces.Count, Most); k++)
            {
                var go = of.ObjectOf(pieces[k]);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(go.name);
                    if (!GUILayout.Button("Select", GUILayout.Width(60))) continue;
                    Selection.activeGameObject = go;
                    EditorGUIUtility.PingObject(go);
                }
            }

            if (pieces.Count > Most) EditorGUILayout.LabelField($"and {pieces.Count - Most} more");
        }

        static string Tonnes(float kg) => kg >= 1000f ? $"{kg / 1000f:0.#} t" : $"{kg:0} kg";

        void SettingsSection()
        {
            EditorGUILayout.Space();
            settingsOpen = EditorGUILayout.Foldout(settingsOpen, "Bake settings", true);
            if (!settingsOpen) return;
            EditorGUI.indentLevel++;
            foreach (var name in BakeSettings) EditorGUILayout.PropertyField(serializedObject.FindProperty(name));
            EditorGUI.indentLevel--;
        }

        static void BakeSection(BreakableBuilding building, BuildingParts now)
        {
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(Application.isPlaying || now.elements.Count == 0))
                if (GUILayout.Button(building.baked ? "Bake again" : "Bake", GUILayout.Height(30)))
                    Bake(building);
            if (building.baked)
            {
                bool changed = building.bakedFingerprint.Length > 0 && now.fingerprint.Length > 0 && building.bakedFingerprint != now.fingerprint;
                if (changed && !Application.isPlaying)
                    EditorGUILayout.HelpBox("The pieces or the bake settings have changed since the last bake, so the building in Play mode is the old one. Press Bake again.", MessageType.Warning);
                EditorGUILayout.HelpBox(StructureBaker.Describe(building.baked), MessageType.None);
                RuptureGUI.ImpactLine(building, building.baked);
                using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField("Baked asset", building.baked, typeof(BakedStructure), false);
            }
            else if (now.elements.Count > 0)
            {
                EditorGUILayout.HelpBox("Not baked yet: press Bake, then Play.", MessageType.Info);
                if (GUILayout.Button(new GUIContent("What will it cost?", "Opens Window > Rupture > Impact on this building: frame time, memory and file size, before you bake it.")))
                    RuptureImpactWindow.Open(building, null);
            }
        }

        /// <summary>Bakes a building as its button does: what went wrong is said in the Console.</summary>
        internal static void Bake(BreakableBuilding building)
        {
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var baked = BreakableBuildingBaker.Bake(building);
                Debug.Log($"{building.name} baked in {watch.Elapsed.TotalSeconds:F1} s: {StructureBaker.Describe(baked)}", baked);
            }
            catch (System.Exception e) { Debug.LogError($"{building.name}: bake failed: {e.Message}", building); }
        }
    }
}
