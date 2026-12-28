using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    /// <summary>The reach of a selected <see cref="RuptureField"/> in the Scene view, in lines thick enough to follow: clear where it is in sight, faint where something stands before it.</summary>
    static class FieldLines
    {
        const float Thick = 2.5f, Hidden = 0.22f;     // points; how much is left of a line behind something

        static readonly Color reach = new(0.55f, 0.95f, 0.45f), front = new(0.85f, 1f, 0.7f);

        /// <summary>All that a field can reach.</summary>
        /// <param name="field">The field.</param>
        internal static void Reach(RuptureField field)
        {
            var t = field.transform;
            var place = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
            float radius = field.radius;
            Twice(reach, place, () =>
            {
                switch (field.shape)
                {
                    case FieldShape.Box:
                        Box(Vector3.zero, field.size);
                        Arrow(field.size.z * -0.5f, field.size.z * 0.5f);
                        break;
                    case FieldShape.Column: Column(radius, field.height); break;
                    case FieldShape.Plane:
                        Box(Vector3.zero, new Vector3(radius, radius, 0f));
                        Box(Vector3.forward * radius, new Vector3(radius, radius, 0f));
                        Arrow(0f, radius);
                        break;
                    case FieldShape.Path: Path(field); break;
                    default: Ball(Vector3.zero, radius); break;
                }
            });
        }

        /// <summary>How far the wave of a field has come.</summary>
        /// <param name="field">The field.</param>
        /// <param name="way">That way, m.</param>
        internal static void Front(RuptureField field, float way)
        {
            if (field.waveSpeed <= 0f) return;
            var t = field.transform;
            Twice(front, Matrix4x4.TRS(t.position, t.rotation, Vector3.one), () =>
            {
                switch (field.shape)
                {
                    case FieldShape.Box:
                        float deep = Mathf.Abs(field.size.z);
                        if (way <= deep) Box(Vector3.forward * (way - deep * 0.5f), new Vector3(field.size.x, field.size.y, 0f));
                        break;
                    case FieldShape.Plane:
                        if (way <= field.radius) Box(Vector3.forward * way, new Vector3(field.radius, field.radius, 0f));
                        break;
                    case FieldShape.Column:
                        if (way <= field.radius) Column(way, field.height);
                        break;
                    case FieldShape.Path:
                        Handles.matrix = Matrix4x4.identity;
                        if (field.TryAlongPath(way, out var at)) Ball(at, field.radius);
                        break;
                    default:
                        if (way <= field.radius) Ball(Vector3.zero, way);
                        break;
                }
            });
        }

        // Once what is in sight, and once, faint, what is not.
        static void Twice(Color colour, Matrix4x4 place, System.Action draw)
        {
            using var plain = PlainHandles.Begin();
            (Handles.matrix, Handles.color) = (place, colour);
            draw();
            Handles.zTest = CompareFunction.Greater;
            (Handles.matrix, Handles.color) = (place, new Color(colour.r, colour.g, colour.b, Hidden));
            draw();
        }

        static void Ball(Vector3 middle, float radius)
        {
            foreach (var axis in new[] { Vector3.right, Vector3.up, Vector3.forward }) Handles.DrawWireDisc(middle, axis, radius, Thick);
        }

        static void Column(float radius, float height)
        {
            for (int ring = 0; ring < 3; ring++) Handles.DrawWireDisc(Vector3.up * (height * ring * 0.5f), Vector3.up, radius, Thick);
            foreach (var side in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) Line(side * radius, side * radius + Vector3.up * height);
        }

        static void Box(Vector3 middle, Vector3 size)
        {
            Vector3 x = Vector3.right * (size.x * 0.5f), y = Vector3.up * (size.y * 0.5f), z = Vector3.forward * (size.z * 0.5f);
            foreach (var (along, a, b) in new[] { (x, y, z), (y, z, x), (z, x, y) })
                foreach (var edge in new[] { a + b, a - b, b - a, -a - b })
                    if (along != Vector3.zero) Line(middle + edge - along, middle + edge + along);
        }

        static void Path(RuptureField field)
        {
            Handles.matrix = Matrix4x4.identity;
            var points = field.PathPoints;
            for (int i = 0; i < points.Count; i++)
            {
                Ball(points[i], field.radius);
                if (i > 0) Stretch(points[i - 1], points[i], field.radius);
            }
        }

        static void Stretch(Vector3 from, Vector3 to, float radius)
        {
            Line(from, to);
            if ((to - from).sqrMagnitude < 1e-6f) return;
            var (u, v) = Geometry.Sideways((to - from).normalized);
            foreach (var side in new[] { u, -u, v, -v }) Line(from + side * radius, to + side * radius);
        }

        // The way it faces, from one depth to another.
        static void Arrow(float from, float to)
        {
            Vector3 tip = Vector3.forward * to, back = Vector3.back * ((to - from) * 0.12f), side = Vector3.right * ((to - from) * 0.05f);
            Line(Vector3.forward * from, tip);
            Line(tip, tip + back + side);
            Line(tip, tip + back - side);
        }

        static void Line(Vector3 from, Vector3 to) => Handles.DrawLine(from, to, Thick);
    }
}
