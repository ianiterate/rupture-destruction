using System.Collections.Generic;
using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>Loose pieces drawn as one mesh: the graphics card puts them exactly where the processor would.</summary>
    public class MergedDrawTests
    {
        static Mesh Shape(PrimitiveType kind)
        {
            var go = GameObject.CreatePrimitive(kind);
            var from = go.GetComponent<MeshFilter>().sharedMesh;
            // As the baker writes them: position, normal, tangent and one texture coordinate.
            var mesh = new Mesh();
            mesh.SetVertices(from.vertices); mesh.SetNormals(from.normals); mesh.SetTangents(from.tangents); mesh.SetUVs(0, from.uv);
            mesh.SetTriangles(from.triangles, 0);
            Object.DestroyImmediate(go);
            return mesh;
        }

        static (MergedVertex[] corners, int[] numbers, Bounds bounds) Read(MergedDraw draw)
        {
            var mesh = draw.MeshOf(0, true);
            var part = mesh.GetSubMesh(0);
            var corners = new MergedVertex[part.vertexCount];
            var numbers = new int[part.indexCount];
            using (var buffer = mesh.GetVertexBuffer(0)) buffer.GetData(corners, 0, 0, corners.Length);
            using (var buffer = mesh.GetIndexBuffer()) buffer.GetData(numbers, 0, 0, numbers.Length);
            return (corners, numbers, mesh.bounds);
        }

        [Test]
        public void CopiesOfABuildingShareOnePoolUntilTheLastIsGone()
        {
            var structure = ScriptableObject.CreateInstance<BakedStructure>();
            var other = ScriptableObject.CreateInstance<BakedStructure>();
            structure.shapes = System.Array.Empty<BakedShape>();
            other.shapes = System.Array.Empty<BakedShape>();
            var first = MergedPools.Take(structure, true);
            Assert.That(MergedPools.Take(structure, true), Is.SameAs(first), "a copy draws from the same shapes");
            var apart = MergedPools.Take(other, true);
            Assert.That(apart, Is.Not.SameAs(first), "another building has its own");
            MergedPools.Give(structure, first);
            Assert.That(MergedPools.Take(structure, true), Is.SameAs(first), "it stays while one uses it");
            MergedPools.Give(structure, first);
            MergedPools.Give(structure, first);
            var again = MergedPools.Take(structure, true);
            Assert.That(again, Is.Not.SameAs(first), "and goes with the last");
            MergedPools.Give(structure, again);
            MergedPools.Give(other, apart);
            Object.DestroyImmediate(structure);
            Object.DestroyImmediate(other);
        }

        [Test]
        public void ALargerMeshIsMadeAheadOnceAFrame()
        {
            MergedMesh.ResetStatics();
            var ahead = MergedMesh.Ahead(1000, 3000, false);
            Assert.That(ahead, Is.Not.Null);
            Assert.That((ahead.VertexRoom, ahead.IndexRoom), Is.GreaterThanOrEqualTo((2000, 6000)), "with twice the room");
            Assert.That(MergedMesh.Ahead(1000, 3000, false), Is.Null, "a second one waits for the next frame");
            MergedMesh.Give(ahead);
            MergedMesh.ResetStatics();
        }

        [Test]
        public void AHeapThatIsTooLargeForOneMeshGoesInSeveral()
        {
            var ball = Shape(PrimitiveType.Sphere);
            var pool = new MergedPool();
            var draw = new MergedDraw(pool, false);
            try
            {
                int each = (int)ball.GetIndexCount(0), fit = Mathf.Min(MergedMesh.Corners / ball.vertexCount, MergedMesh.Numbers / each);
                foreach (int balls in new[] { fit, fit + 1, (2 * fit) + 1, 3 })
                {
                    draw.Begin();
                    for (int i = 0; i < balls; i++) draw.Add(pool.Find(0, ball, 0), 0, true, Matrix4x4.Translate(Vector3.right * i));
                    draw.End();
                    Assert.That(draw.Meshes, Is.EqualTo(((balls - 1) / fit) + 1), $"{balls} balls, {fit} in a mesh");
                    Assert.That(draw.IndicesOf(0), Is.EqualTo(balls * each), $"{balls} balls: all are in one");
                    var (corners, numbers, bounds) = Read(draw);
                    Assert.That(corners.Length, Is.EqualTo(Mathf.Min(balls, fit) * ball.vertexCount), "the first is filled first");
                    Assert.That(numbers.Length, Is.EqualTo(Mathf.Min(balls, fit) * each));
                    Assert.That(bounds.max.x, Is.EqualTo(Mathf.Min(balls, fit) - 0.5f).Within(0.01f), "each has the box round what is in it");
                }
            }
            finally
            {
                draw.Dispose(); pool.Dispose();
                Object.DestroyImmediate(ball);
            }
        }

        [Test]
        public void InABrowserItIsWrittenWholeAndIsTheSame()
        {
            MergedMesh.ResetStatics();
            var cube = Shape(PrimitiveType.Cube);
            var views = new MergedViews();
            var draw = new MergedDraw(views, false);
            OpenGles.Pretended = true;
            var whole = new MergedDraw(views, false);
            var random = new System.Random(5);
            var places = new List<Matrix4x4>();
            try
            {
                // (It grows and shrinks, and in some frames some of it only moves.)
                foreach (int cubes in new[] { 3, 3, 40, 41, 41, 300, 600, 600, 30, 30, 2, 2, 500 })
                {
                    while (places.Count > cubes) places.RemoveAt(places.Count / 2);
                    while (places.Count < cubes) places.Add(Matrix4x4.identity);
                    for (int i = 0; i < cubes; i += 2) places[i] = Matrix4x4.TRS(new Vector3(random.Next(9), random.Next(9), i * 0.1f), Quaternion.Euler(random.Next(360), i, 0f), Vector3.one);
                    foreach (var one in new[] { draw, whole })
                    {
                        one.Begin();
                        foreach (var at in places) one.Add(views.Find(0, cube, 0), 0, true, at);
                        one.End();
                    }

                    AssertSame(Read(draw), Read(whole), $"{cubes} cubes");
                }

                whole.Begin();
                for (int i = 0; i < 1500; i++) whole.Add(views.Find(0, cube, 0), 0, true, Matrix4x4.identity);
                whole.End();
                Assert.That(whole.Meshes, Is.EqualTo(3), "a heap goes in several small ones");
                Assert.That(whole.IndicesOf(0), Is.EqualTo(1500 * 36));
            }
            finally
            {
                OpenGles.Pretended = false;
                draw.Dispose(); whole.Dispose(); views.Dispose();
                MergedMesh.ResetStatics();
                Object.DestroyImmediate(cube);
            }
        }

        static void AssertSame((MergedVertex[] corners, int[] numbers, Bounds bounds) a, (MergedVertex[] corners, int[] numbers, Bounds bounds) b, string turn)
        {
            Assert.That(b.numbers, Is.EqualTo(a.numbers), $"{turn}: the same triangles");
            Assert.That(b.corners.Length, Is.EqualTo(a.corners.Length));
            float apart = 0f, turned = 0f;
            for (int i = 0; i < a.corners.Length; i++)
            {
                apart = Mathf.Max(apart, (a.corners[i].position - b.corners[i].position).magnitude);
                turned = Mathf.Max(turned, (a.corners[i].normal - b.corners[i].normal).magnitude, (a.corners[i].tangent - b.corners[i].tangent).magnitude, (a.corners[i].uv - b.corners[i].uv).magnitude);
                Assert.That(a.bounds.SqrDistance(b.corners[i].position), Is.LessThan(1e-6f), "inside the mesh's box");
            }
            Assert.That(apart, Is.LessThan(1e-4f), $"{turn}: a tenth of a millimetre at most");
            Assert.That(turned, Is.LessThan(1e-3f), $"{turn}: facing the same way, with the same texture");
        }

        [Test]
        public void ReadWhereTheyArePiecesLieWhereACopyOfThemWould([Values(false, true)] bool numbersOf32Bits)
        {
            var mesh = Shape(PrimitiveType.Sphere);
            // (Two parts: the second starts in the middle of the mesh, as a piece does.)
            var two = new Mesh { indexFormat = numbersOf32Bits ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            two.CombineMeshes(new[] { new CombineInstance { mesh = mesh, transform = Matrix4x4.identity }, new CombineInstance { mesh = mesh, transform = Matrix4x4.Translate(Vector3.up) } }, false);
            var pool = new MergedPool();
            var views = new MergedViews();
            var copied = new MergedDraw(pool, false);
            var read = new MergedDraw(views, true);
            try
            {
                Assert.That(read.OnCard, Is.False, "the graphics card cannot read them there");
                foreach (var (draw, shapes) in new (MergedDraw, MergedShapes)[] { (copied, pool), (read, views) })
                {
                    draw.Begin();
                    for (int i = 0; i < 6; i++) draw.Add(shapes.Find(i % 2, two, i % 2), 0, true, Matrix4x4.TRS(Vector3.right * i, Quaternion.Euler(10f * i, 0f, 5f), new Vector3(i == 3 ? -1f : 1f, 1f, 2f)));
                    draw.End();
                }

                AssertSame(Read(copied), Read(read), "six pieces");
            }
            finally
            {
                copied.Dispose(); read.Dispose(); pool.Dispose(); views.Dispose();
                Object.DestroyImmediate(mesh); Object.DestroyImmediate(two);
            }
        }

        [Test]
        public void TheGraphicsCardPlacesPiecesWhereTheProcessorWould()
        {
            var meshes = new[] { Shape(PrimitiveType.Cube), Shape(PrimitiveType.Sphere) };   // (the sphere takes many groups of threads)
            var pool = new MergedPool();
            var here = new MergedDraw(pool, false);
            var card = new MergedDraw(pool, true);
            try
            {
                if (!card.OnCard) Assert.Ignore("this machine has no compute shaders");
                Assert.That(here.OnCard, Is.False);
                var random = new System.Random(7);
                float R(float most) => ((float)random.NextDouble() - 0.5f) * 2f * most;
                var at = new List<Matrix4x4>();
                for (int i = 0; i < 40; i++)
                    at.Add(Matrix4x4.TRS(new Vector3(R(20f), R(20f), R(20f)), Quaternion.Euler(R(180f), R(180f), R(180f)), new Vector3(i % 5 == 0 ? -1f : 1f, 0.5f, 2f)));
                DrawBoth("all of them");
                foreach (int i in new[] { 3, 4, 17, 30 }) at[i] = Matrix4x4.Translate(new Vector3(0f, -3f, 1f)) * at[i];
                DrawBoth("a few moved");
                at.RemoveAt(9);
                DrawBoth("one fewer");
                at.Add(Matrix4x4.Translate(Vector3.up * 40f));
                DrawBoth("one more");

                void DrawBoth(string turn)
                {
                    foreach (var draw in new[] { here, card })
                    {
                        draw.Begin();
                        for (int i = 0; i < at.Count; i++) draw.Add(pool.Find(i % 2, meshes[i % 2], 0), 0, true, at[i]);
                        draw.End();
                    }
                    AssertSame(Read(here), Read(card), turn);
                }
            }
            finally
            {
                here.Dispose(); card.Dispose(); pool.Dispose();
                foreach (var mesh in meshes) Object.DestroyImmediate(mesh);
            }
        }
    }
}
