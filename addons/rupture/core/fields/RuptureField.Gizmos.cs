// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // How its zone shows in the scene view.
    public partial class RuptureField
    {
        void OnDrawGizmos()
        {
            zone.Take(this);
            var t = transform;
            Gizmos.matrix = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
            Gizmos.color = new Color(0.55f, 0.85f, 0.45f, isActiveAndEnabled ? 0.9f : 0.3f);
            switch (shape)
            {
                case FieldShape.Box:
                    Gizmos.DrawWireCube(Vector3.zero, size);
                    Arrow(size.z * -0.5f, size.z * 0.5f);
                    break;
                case FieldShape.Column: ZoneLines.Column(radius, height); break;
                case FieldShape.Plane: DrawPlane(); break;
                case FieldShape.Path: DrawPath(); break;
                default: Gizmos.DrawWireSphere(Vector3.zero, radius); break;
            }

            Gizmos.matrix = Matrix4x4.identity;
        }

        // Without end sideways: it is drawn as wide as it is deep.
        void DrawPlane()
        {
            var face = new Vector3(radius, radius, 0f);
            Gizmos.DrawWireCube(Vector3.zero, face);
            Gizmos.DrawWireCube(Vector3.forward * radius, face);
            Arrow(0f, radius);
        }

        void DrawPath()
        {
            Gizmos.matrix = Matrix4x4.identity;
            var points = zone.Path.Points;
            for (int i = 0; i < points.Count; i++)
            {
                Gizmos.DrawWireSphere(points[i], radius);
                if (i > 0) DrawStretch(points[i - 1], points[i]);
            }
        }

        void DrawStretch(Vector3 from, Vector3 to)
        {
            Gizmos.DrawLine(from, to);
            if ((to - from).sqrMagnitude < 1e-6f) return;
            var (u, v) = Geometry.Sideways((to - from).normalized);
            foreach (var side in new[] { u, -u, v, -v }) Gizmos.DrawLine(from + side * radius, to + side * radius);
        }

        // The way it faces, from one depth to another.
        static void Arrow(float from, float to)
        {
            Vector3 tip = Vector3.forward * to, back = Vector3.back * ((to - from) * 0.12f), side = Vector3.right * ((to - from) * 0.05f);
            Gizmos.DrawLine(Vector3.forward * from, tip);
            Gizmos.DrawLine(tip, tip + back + side);
            Gizmos.DrawLine(tip, tip + back - side);
        }
    }
}
