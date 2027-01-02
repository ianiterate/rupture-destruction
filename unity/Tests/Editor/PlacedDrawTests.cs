using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>Loose pieces whose shapes stay on the graphics card: they are where their own meshes would be, and nothing is left behind of those that went.</summary>
    public class PlacedDrawTests
    {
        static Mesh Shape(PrimitiveType kind)
        {
            var go = GameObject.CreatePrimitive(kind);
            var from = go.GetComponent<MeshFilter>().sharedMesh;
            var mesh = new Mesh();
            mesh.SetVertices(from.vertices); mesh.SetNormals(from.normals); mesh.SetTangents(from.tangents); mesh.SetUVs(0, from.uv);
            mesh.SetTriangles(from.triangles, 0);
            Object.DestroyImmediate(go);
            return mesh;
        }

        // Every triangle that is seen, as the three places of its corners, in an order that does not depend on how they are drawn.
        static List<string> Sorted(IEnumerable<(Vector3 a, Vector3 b, Vector3 c)> triangles) =>
            triangles.Where(t => Vector3.Cross(t.b - t.a, t.c - t.a).sqrMagnitude > 1e-12f).Select(t => $"{t.a:F2} {t.b:F2} {t.c:F2}").OrderBy(t => t, System.StringComparer.Ordinal).ToList();

        static IEnumerable<(Vector3 a, Vector3 b, Vector3 c)> Wanted(Mesh[] meshes, Dictionary<int, Matrix4x4> things)
        {
            foreach (var (thing, at) in things)
            {
                var mesh = meshes[thing % meshes.Length];
                var (corners, numbers) = (mesh.vertices, mesh.triangles);
                bool mirrored = at.determinant < 0f;
                for (int i = 0; i < numbers.Length; i += 3)
                    yield return (at.MultiplyPoint3x4(corners[numbers[i]]), at.MultiplyPoint3x4(corners[numbers[i + (mirrored ? 2 : 1)]]), at.MultiplyPoint3x4(corners[numbers[i + (mirrored ? 1 : 2)]]));
            }
        }

        static IEnumerable<(Vector3 a, Vector3 b, Vector3 c)> Seen(PlacedDraw draw)
        {
            foreach (var mesh in draw.Meshes)
            {
                var part = mesh.GetSubMesh(0);
                var corners = new MergedVertex[mesh.vertexCount];
                var beside = new Vector2[mesh.vertexCount];     // (its colour, and the number of its piece)
                var numbers = new ushort[part.indexCount];
                using (var buffer = mesh.GetVertexBuffer(0)) buffer.GetData(corners);
                using (var buffer = mesh.GetVertexBuffer(1)) buffer.GetData(beside);
                using (var buffer = mesh.GetIndexBuffer()) buffer.GetData(numbers, 0, 0, numbers.Length);
                Vector3 At(int corner)
                {
                    var at = draw.PlaceOf(Mathf.RoundToInt(beside[corner].y) - 1).MultiplyPoint3x4(corners[corner].position);
                    if (at != Vector3.zero) Assert.That(mesh.bounds.SqrDistance(at), Is.LessThan(1e-4f), "inside the mesh's box");
                    return at;
                }

                for (int i = 0; i < numbers.Length; i += 3) yield return (At(numbers[i]), At(numbers[i + 1]), At(numbers[i + 2]));
            }
        }

        [Test]
        public void WhatIsSeenIsWhatIsThereHoweverPiecesComeAndGo()
        {
            var meshes = new[] { Shape(PrimitiveType.Cube), Shape(PrimitiveType.Sphere), Shape(PrimitiveType.Cylinder) };
            var views = new MergedViews();
            var draw = new PlacedDraw(views);
            var random = new System.Random(11);
            float R(float most) => ((float)random.NextDouble() - 0.5f) * 2f * most;
            // (Every fourth is mirrored, and stays so.)
            Matrix4x4 Somewhere(int thing) => Matrix4x4.TRS(new Vector3(10f + R(9f), 10f + R(9f), 10f + R(9f)), Quaternion.Euler(R(180f), R(180f), R(180f)), new Vector3(thing % 4 == 0 ? -1f : 1f, 0.5f, 2f));
            var things = new Dictionary<int, Matrix4x4>();
            int next = 0;
            try
            {
                for (int turn = 0; turn < 40; turn++)
                {
                    // (Many come at once now and then, as when a house is struck, and many go.)
                    for (int i = turn % 9 == 0 ? 90 : random.Next(6); i > 0; i--) things[next] = Somewhere(next++);
                    foreach (int thing in things.Keys.Where(_ => random.Next(turn % 13 == 12 ? 2 : 25) == 0).ToList()) things.Remove(thing);
                    foreach (int thing in things.Keys.Where(_ => random.Next(3) == 0).ToList()) things[thing] = Somewhere(thing);
                    draw.Begin();
                    foreach (var (thing, at) in things.OrderBy(t => (t.Key * 7919) % 101)) draw.Add(views.Find(thing % 3, meshes[thing % 3], 0), thing, 0, thing % 2, thing % 5 == 0, at);
                    draw.End();
                    Assert.That(Sorted(Seen(draw)), Is.EqualTo(Sorted(Wanted(meshes, things))), $"turn {turn}, {things.Count} things");
                }
            }
            finally
            {
                draw.Dispose(); views.Dispose();
                foreach (var mesh in meshes) Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void WhatOnlyMovesIsNotWrittenAgain()
        {
            var ball = Shape(PrimitiveType.Sphere);
            var views = new MergedViews();
            var draw = new PlacedDraw(views);
            try
            {
                void Gather(int balls, float height)
                {
                    draw.Begin();
                    for (int i = 0; i < balls; i++) draw.Add(views.Find(0, ball, 0), i, 0, 0, true, Matrix4x4.Translate(new Vector3(i, height, 0f)));
                    draw.End();
                }

                Gather(40, 10f);
                Assert.That(draw.CornersWritten, Is.EqualTo(40 * ball.vertexCount));
                int meshes = draw.Meshes.Count();
                for (int i = 1; i < 20; i++) Gather(40, 10f - (i * 0.5f));
                Assert.That(draw.CornersWritten, Is.EqualTo(40 * ball.vertexCount), "they fell for 19 frames");
                Gather(41, 0f);
                Assert.That(draw.CornersWritten, Is.LessThan(40 * ball.vertexCount * 2), "one more: not all of it again");
                Assert.That(draw.Meshes.Count(), Is.LessThanOrEqualTo(meshes + 1));
                Gather(0, 0f);
                Assert.That(draw.Meshes, Is.Empty, "and nothing is kept of what is gone");
            }
            finally
            {
                draw.Dispose(); views.Dispose();
                Object.DestroyImmediate(ball);
            }
        }
    }
}
