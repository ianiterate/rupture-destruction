using Rupture.Baked;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    // The scene view of a building that is selected: its pieces, what holds them, and the baked parts pulled apart.
    public partial class BreakableBuildingEditor
    {
        static readonly Color JointColour = new(0.3f, 1f, 0.45f), GroundColour = new(1f, 0.6f, 0.15f), LooseColour = new(1f, 0.25f, 0.2f);

        static float explode;

        // The building's own pieces, while the baked parts are pulled apart.
        readonly HiddenRenderers pulledApart = new();

        static bool ShowMaterials { get => EditorPrefs.GetBool("Rupture.ShowMaterials", true); set => EditorPrefs.SetBool("Rupture.ShowMaterials", value); }

        static bool ShowJoints { get => EditorPrefs.GetBool("Rupture.ShowJoints", true); set => EditorPrefs.SetBool("Rupture.ShowJoints", value); }

        static bool ShowGround { get => EditorPrefs.GetBool("Rupture.ShowGround", true); set => EditorPrefs.SetBool("Rupture.ShowGround", value); }

        /// <summary>The colour a Rupture material is shown in: the ready-made ones by name, any other by its behaviour.</summary>
        public static Color ColourOf(RuptureMaterial material) => RuptureGUI.ColourOf(material);

        static void ViewSection(bool baked)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Scene view", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
            {
                ShowMaterials = GUILayout.Toggle(ShowMaterials, new GUIContent("Materials", "Outline each piece in its material's colour."), EditorStyles.miniButtonLeft);
                ShowJoints = GUILayout.Toggle(ShowJoints, new GUIContent("Joints", "Green: where pieces touch and are joined."), EditorStyles.miniButtonMid);
                ShowGround = GUILayout.Toggle(ShowGround, new GUIContent("Ground", "Orange: where the building stands on the ground."), EditorStyles.miniButtonRight);
            }

            using (new EditorGUI.DisabledScope(!baked || Application.isPlaying))
                explode = EditorGUILayout.Slider(new GUIContent("Pull apart", "Shows the baked parts pulled away from the building's middle, each in its own shade, to see how every piece was cut."), baked ? explode : 0f, 0f, 1f);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();
        }

        void OnSceneGUI()
        {
            if (Application.isPlaying) return;   // (its joints as built say nothing about a building that is being broken)
            var building = Building;
            if (Event.current.type == EventType.Layout && !stale && Parts.HasMoved(building)) MarkStale();
            bool exploding = explode > 0f && building.baked;
            HideParts(building, exploding);
            if (Event.current.type != EventType.Repaint) return;
            if (exploding && PreviewDraw.SceneCamera) DrawPulledApart(building.baked, building.transform.localToWorldMatrix, PreviewDraw.SceneCamera);
            // (The loads are drawn over the same pieces: one of the two at a time can be read.)
            if (StrainView.Shown && LoadPreview.Ready(building.GetComponent<BakedBuilding>()) != null) return;
            using (new Handles.DrawingScope(building.transform.localToWorldMatrix)) DrawParts(exploding);
        }

        // While it is shown pulled apart, its own parts are hidden. (The bake's own list also has the decoration.)
        void HideParts(BreakableBuilding building, bool exploding)
        {
            if (!exploding) pulledApart.Show();
            else if (!pulledApart.Any) pulledApart.Hide(building.bakedFrom.ConvertAll(go => go && go.TryGetComponent<Renderer>(out var drawn) ? drawn : null));
        }

        void DrawParts(bool exploding)
        {
            // Twice: faint where something is in front, then bright where it shows, so joints inside
            // walls and pieces behind others still read.
            if (!exploding)
            {
                DrawHeld(Parts, CompareFunction.Greater, 0.35f);
                DrawHeld(Parts, CompareFunction.LessEqual, 1f);
            }

            Handles.zTest = CompareFunction.Always;
            DrawLoose(Parts);
        }

        static void DrawHeld(BuildingParts of, CompareFunction where, float alpha)
        {
            Handles.zTest = where;
            if (ShowMaterials)
                for (int i = 0; i < of.elements.Count; i++)
                {
                    Handles.color = Faded(RuptureGUI.ColourOf(of.elements[i].material), alpha * 0.8f);
                    Handles.DrawWireCube(of.boxes[i].center, of.boxes[i].size * 0.995f);
                }

            foreach (var joint in of.joints)
            {
                bool onGround = joint.b < 0;
                if (onGround ? ShowGround : ShowJoints) DrawContact(joint, onGround ? GroundColour : JointColour, alpha);
            }
        }

        static void DrawLoose(BuildingParts of)
        {
            Handles.color = LooseColour;
            foreach (int i in of.loose)
            {
                Handles.DrawWireCube(of.boxes[i].center, of.boxes[i].size);
                Handles.Label(of.boxes[i].center, of.ObjectOf(i).name + ": nothing holds it", EditorStyles.whiteBoldLabel);
            }
        }

        static Color Faded(Color c, float a) => new(c.r, c.g, c.b, c.a * a);

        // A joint is flat: one of its three sizes is nothing.
        static void DrawContact(BakeJoint joint, Color colour, float alpha)
        {
            var size = joint.extent;
            int thin = Geometry.Thinnest(size);
            Vector3 u = Vector3.zero, v = Vector3.zero;
            u[(thin + 1) % 3] = size[(thin + 1) % 3];
            v[(thin + 2) % 3] = size[(thin + 2) % 3];
            var corners = new[] { joint.point - u - v, joint.point + u - v, joint.point + u + v, joint.point - u + v };
            Handles.DrawSolidRectangleWithOutline(corners, Faded(colour, 0.3f * alpha), Faded(colour, alpha));
            Handles.color = Faded(colour, alpha);
            Handles.DrawSolidDisc(joint.point, Vector3.Cross(u, v).normalized, Mathf.Min(0.08f, 0.3f * Mathf.Min(u.magnitude, v.magnitude) + 0.03f));
        }

        static void DrawPulledApart(BakedStructure s, Matrix4x4 root, Camera camera)
        {
            float spread = 0.6f * explode;
            foreach (var element in s.elements)
            {
                var shape = s.shapes[element.shape];
                var colour = RuptureGUI.ColourOf(s.physical.Length > shape.physical ? s.physical[shape.physical] : null);
                for (int k = 0; k < shape.pieces.Length; k++)
                {
                    var piece = shape.pieces[k];
                    Vector3 centre = element.toStructure.MultiplyPoint3x4(piece.centre);
                    var place = root * Matrix4x4.Translate((centre - s.bounds.center) * spread) * element.toStructure;
                    // Each part its own shade of its material's colour, so neighbouring parts read apart.
                    var shade = PreviewDraw.Shade(colour, element.firstPiece + k);
                    if (piece.subMeshSurface >= 0) PreviewDraw.Draw(shape.pieceMesh, piece.subMeshSurface, place, shade, camera);
                    if (piece.subMeshInside >= 0) PreviewDraw.Draw(shape.pieceMesh, piece.subMeshInside, place, PreviewDraw.Darker(shade, 0.55f), camera);
                    if (element.decoration > 0) DrawDecoration(s, s.decorations[element.decoration - 1], k, place, camera);
                }
            }
        }

        // The decoration on one piece, in the colours of its own materials.
        static void DrawDecoration(BakedStructure s, BakedDecoration on, int piece, Matrix4x4 place, Camera camera)
        {
            for (int i = on.firstPart[piece]; i < on.firstPart[piece + 1]; i++)
                PreviewDraw.Draw(on.mesh, on.materials.Length + i, place, PreviewDraw.ColourOf(s.materials[on.partMaterials[i]]), camera);
        }
    }
}
