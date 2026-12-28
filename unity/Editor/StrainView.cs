using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The strain in a baked building, drawn in the scene view while the building is selected, in play and before it, in the colours
    /// of <see cref="LoadColour"/>.
    /// </summary>
    static class StrainView
    {
        const string Key = "Rupture.ShowStrain";

        public static bool Shown { get => EditorPrefs.GetBool(Key, true); set => EditorPrefs.SetBool(Key, value); }

        [InitializeOnLoadMethod]
        static void Listen() => SceneView.duringSceneGui += _ => DrawSelected();

        static void DrawSelected()
        {
            if (!Shown || Event.current.type != EventType.Repaint) return;
            using var plain = PlainHandles.Begin();
            foreach (var go in Selection.gameObjects)
                if (go.TryGetComponent(out BakedBuilding building) && building.strain && building.structure) Draw(building);
        }

        static void Draw(BakedBuilding building)
        {
            var trial = Application.isPlaying ? null : LoadPreview.Ready(building);
            var carrying = Application.isPlaying ? building : trial?.Copy;
            if (!carrying) return;
            var elements = building.structure.elements;
            var to = building.transform.localToWorldMatrix;
            for (int m = 0; m < elements.Length; m++)
                if (carrying.strainer.TryStrainOf(m, out float carries)) DrawElement(carrying, to, m, LoadColour.Of(carries, building.safety));
            if (trial == null) return;
            foreach (int m in trial.Gone) Outlined(to, elements[m].bounds, LoadColour.Taken, Color.white);
            foreach (int m in trial.Falls) Outlined(to, elements[m].bounds, LoadColour.Falling, LoadColour.Over);
        }

        // Of what stands in pieces only those that still do: where the middle of a column is gone there is no column.
        static void DrawElement(BakedBuilding of, Matrix4x4 to, int m, Color colour)
        {
            var element = of.structure.elements[m];
            if (!of.pieces.InPieces(m)) { PreviewDraw.Box(to, element.bounds, 0.02f, colour); return; }
            var shape = of.structure.shapes[element.shape];
            for (int k = 0; k < shape.pieces.Length; k++)
            {
                if (!of.pieces.StandsYet(element.firstPiece + k)) continue;
                PreviewDraw.Cover(shape.pieceMesh, shape.pieces[k].subMeshSurface, to * element.toStructure, colour);
                PreviewDraw.Cover(shape.pieceMesh, shape.pieces[k].subMeshInside, to * element.toStructure, colour);
            }
        }

        static void Outlined(Matrix4x4 to, Bounds bounds, Color inside, Color edge)
        {
            PreviewDraw.Box(to, bounds, 0.04f, inside);
            Handles.color = edge;   // (the matrix is still the box's)
            Handles.DrawWireCube(Vector3.zero, Vector3.one);
        }
    }
}
