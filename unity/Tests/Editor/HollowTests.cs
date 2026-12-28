using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Shapes that go round something: their pieces fill them once, and each piece is one bit.</summary>
    public class HollowTests
    {
        static readonly Vector2[] Letter = { new(0, 0), new(3, 0), new(3, 2), new(2, 2), new(2, 1), new(1, 1), new(1, 2), new(0, 2) };

        // A U of volume 5, one closed mesh: three wide, two high, one deep.
        static Mesh U()
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c) { t.AddRange(new[] { v.Count, v.Count + 1, v.Count + 2 }); v.AddRange(new[] { a, b, c }); }
            void Flat(int a, int b, int c, int d)
            {
                Vector3 A = Letter[a], B = Letter[b], C = Letter[c], D = Letter[d], far = Vector3.forward;
                Triangle(A, C, B); Triangle(A, D, C);
                Triangle(A + far, B + far, C + far); Triangle(A + far, C + far, D + far);
            }
            Flat(0, 5, 6, 7); Flat(0, 1, 4, 5); Flat(1, 2, 3, 4);
            for (int i = 0; i < Letter.Length; i++)
            {
                Vector3 a = Letter[i], b = Letter[(i + 1) % Letter.Length];
                Triangle(a, b, b + Vector3.forward); Triangle(a, b + Vector3.forward, a + Vector3.forward);
            }
            var mesh = new Mesh { name = "U" };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        [Test]
        public void ThePiecesOfAUAddUpToTheU()
        {
            var part = MeshSlicer.FromMesh(U());
            Assert.That(Fracture.SignedVolume(part), Is.EqualTo(5f).Within(1e-4f));
            Assert.That(MeshSlicer.IsOpen(part), Is.False);
            var given = Fracture.Voronoi(part, new List<Vector3> { new(2.3f, 0.8f, 0.5f), new(0.5f, 1.9f, 0.5f), new(0.4f, 0.6f, 0.5f) }, Vector3.one);
            Debug.Log("SHAPE given " + string.Join(", ", given.Select(p => MeshSlicer.Volume(p).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))));
            var random = new System.Random(5);
            var wrong = new SortedDictionary<int, int>();
            foreach (int seeds in new[] { 2, 3, 4, 7, 20 })
            {
                wrong[seeds] = 0;
                for (int round = 0; round < 300; round++)
                {
                    var points = new List<Vector3>();
                    for (int i = 0; i < seeds; i++) points.Add(new Vector3((float)random.NextDouble() * 3f, (float)random.NextDouble() * 2f, (float)random.NextDouble()));
                    float sum = Fracture.Voronoi(part, points, Vector3.one, minVolume: 0f).Sum(MeshSlicer.Volume);
                    if (Mathf.Abs(sum - 5f) > 0.005f) wrong[seeds]++;
                }
            }
            Debug.Log("SHAPE wrong of 300 " + string.Join(", ", wrong.Select(w => $"{w.Key} points: {w.Value}")));
            Assert.That(given.Sum(MeshSlicer.Volume), Is.EqualTo(5f).Within(0.002f));
            Assert.That(wrong.Values.Sum(), Is.Zero);
        }

        [Test]
        public void EveryPatternFillsAUOnce([Values] FracturePattern pattern)
        {
            var mesh = U();
            var part = MeshSlicer.FromMesh(mesh);
            int wrong = 0;
            float worst = 0f;
            for (int seed = 1; seed <= 40; seed++)
            {
                var settings = new FractureSettings
                {
                    pattern = pattern, pieces = 12, seed = seed, minVolume = 0f, focus = new Vector3(0.5f, 1f, 0.5f), rays = 7, rings = 4, axis = FractureAxis.Z,
                    points = new List<Vector3> { new(2.3f, 0.8f, 0.5f), new(0.5f, 1.9f, 0.5f), new(0.4f, 0.6f, 0.5f) },
                    slices = new List<Plane> { new(new Vector3(1f, 0.2f * seed, 0.1f).normalized, new Vector3(1.5f, 1f, 0.5f)), new(new Vector3(-0.3f, 1f, 0.2f).normalized, new Vector3(1.5f, 1.4f, 0.5f)) },
                };
                float off = Mathf.Abs(Fracture.Run(part, mesh.bounds, settings).Sum(MeshSlicer.Volume) - 5f);
                worst = Mathf.Max(worst, off);
                if (off > 0.005f) wrong++;
            }
            Debug.Log($"SHAPE {pattern}: {wrong} of 40 wrong, worst by {worst:0.0000}");
            Assert.That(wrong, Is.Zero);
        }

        // A ring lying flat (sides round it, sides of its tube), its surface pushed about.
        static MeshSlicer.Part Ring(int round, int sides, float rough, int seed)
        {
            var random = new System.Random(seed);
            var at = new Vector3[round, sides];
            for (int i = 0; i < round; i++)
                for (int k = 0; k < sides; k++)
                {
                    float a = i * 2f * Mathf.PI / round, c = k * 2f * Mathf.PI / sides, tube = 0.3f * (1f + rough * ((float)random.NextDouble() - 0.5f));
                    float r = 1f + tube * Mathf.Cos(c);
                    at[i, k] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(c) * tube, Mathf.Sin(a) * r);
                }
            var part = new MeshSlicer.Part();
            for (int i = 0; i < round; i++)
                for (int k = 0; k < sides; k++)
                {
                    Vector3 p = at[i, k], q = at[(i + 1) % round, k], s = at[(i + 1) % round, (k + 1) % sides], t = at[i, (k + 1) % sides];
                    part.Outside.AddRange(new[] { p, t, s, p, s, q });
                }
            return part;
        }

        [Test]
        public void RoughAndHollowShapesAreFilledOnceToo()
        {
            int before = Fracture.Failures;
            var shapes = new Dictionary<string, MeshSlicer.Part> { ["ring"] = Ring(24, 12, 0f, 1), ["rough ring"] = Ring(48, 16, 0.8f, 2), ["square ring"] = Ring(4, 4, 0f, 1) };
            int wrong = 0, cuts = 0;
            foreach (var (name, part) in shapes)
            {
                float volume = MeshSlicer.Volume(part), worst = 0f;
                for (int seed = 1; seed <= 25; seed++)
                    foreach (var pattern in new[] { FracturePattern.Voronoi, FracturePattern.Splinters, FracturePattern.Tets, FracturePattern.Radial, FracturePattern.Hexagon })
                    {
                        var settings = new FractureSettings { pattern = pattern, pieces = 5 + seed, seed = seed, minVolume = 0f, rays = 7, rings = 3, axis = FractureAxis.Y };
                        float off = Mathf.Abs(Fracture.Run(part, Fracture.BoundsOf(part), settings).Sum(MeshSlicer.Volume) - volume) / volume;
                        worst = Mathf.Max(worst, off);
                        cuts++;
                        if (off > 0.002f) wrong++;
                    }
                Debug.Log($"SHAPE {name}: worst by {worst:0.00000} of it, {Fracture.Failures - before} cuts failed so far, {wrong} of {cuts} wrong");
            }
            Assert.That(wrong, Is.Zero);
            Assert.That(Fracture.Failures, Is.EqualTo(before));
        }

        static float AreaInside(MeshSlicer.Part p)
        {
            float area = 0f;
            for (int k = 0; k < p.Inside.Count; k += 3) area += Vector3.Cross(p.Inside[k + 1] - p.Inside[k], p.Inside[k + 2] - p.Inside[k]).magnitude * 0.5f;
            return area;
        }

        [Test]
        public void ACellCutByWayOfTwoHalvesIsTheSame()
        {
            // (No shape above needs it, so it is asked for here.)
            var part = MeshSlicer.FromMesh(U());
            for (int i = 0; i < 40; i++)
            {
                var plane = new Plane(new Vector3(Mathf.Cos(i), Mathf.Sin(i), 0.3f).normalized, new Vector3(1.5f, 0.9f, 0.5f));
                Assert.That(MeshSlicer.Slice(part, plane, out _, out var below));
                Assert.That(Fracture.InHalves(part, plane, out var joined));
                Assert.That(MeshSlicer.Volume(joined), Is.EqualTo(MeshSlicer.Volume(below)).Within(1e-3f));
                Assert.That(AreaInside(joined), Is.EqualTo(AreaInside(below)).Within(1e-2f), "nothing is left of the face between the halves");
            }
        }

        [Test]
        public void AMeshThatCannotBeCutIsNamed()
        {
            // Two walls and no more: what a plane leaves of them has no outline.
            var part = new MeshSlicer.Part();
            for (int x = 0; x < 2; x++) part.Outside.AddRange(new Vector3[] { new(x, 0, 0), new(x, 1, 0), new(x, 1, 1), new(x, 0, 0), new(x, 1, 1), new(x, 0, 1) });
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("'Two walls'"));
            Fracture.Run(part, new Bounds(Vector3.one * 0.5f, Vector3.one), new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 8, minVolume = 0f, of = "Two walls" });
        }

        [Test]
        public void TheEndsOfTwoArmsAreTwoPieces()
        {
            var settings = new FractureSettings { pattern = FracturePattern.Slices, slices = new List<Plane> { new(Vector3.up, new Vector3(0f, 1.5f, 0f)) }, minVolume = 1e-5f };
            var mesh = U();
            Assert.That(Fracture.Run(MeshSlicer.FromMesh(mesh), mesh.bounds, settings).Count, Is.EqualTo(2), "left together when that is asked");
            settings.separateIslands = true;
            var pieces = Fracture.Run(MeshSlicer.FromMesh(mesh), mesh.bounds, settings);
            Assert.That(pieces.Count, Is.EqualTo(3));
            Assert.That(pieces.Sum(MeshSlicer.Volume), Is.EqualTo(5f).Within(0.002f));
        }

        // One closed mesh of 1 m cubes: every face between a filled place and an empty one.
        static MeshSlicer.Part Cubes(System.Func<int, int, int, bool> filled, int size)
        {
            var part = new MeshSlicer.Part();
            bool At(Vector3Int p) => p.x >= 0 && p.y >= 0 && p.z >= 0 && p.x < size && p.y < size && p.z < size && filled(p.x, p.y, p.z);
            for (int i = 0; i < size * size * size; i++)
            {
                var p = new Vector3Int(i % size, i / size % size, i / (size * size));
                if (!At(p)) continue;
                foreach (var n in new[] { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, Vector3Int.forward, Vector3Int.back })
                {
                    if (At(p + n)) continue;
                    Vector3 middle = p + Vector3.one * 0.5f + (Vector3)n * 0.5f, u = new Vector3(Mathf.Abs(n.y), Mathf.Abs(n.z), Mathf.Abs(n.x)) * 0.5f, v = Vector3.Cross(n, u);
                    part.Outside.AddRange(new[] { middle - u - v, middle + u - v, middle + u + v, middle - u - v, middle + u + v, middle - u + v });
                }
            }
            return part;
        }

        [Test]
        public void ABitInTheHollowOfAnotherIsAPiece()
        {
            // A cup with a post in the middle: above the floor the post stands free inside the wall.
            var cup = Cubes((x, y, z) => y == 0 || (y == 1 && (x == 0 || z == 0 || x == 4 || z == 4 || (x == 2 && z == 2))), 5);
            Assert.That(Fracture.SignedVolume(cup), Is.EqualTo(42f).Within(1e-3f));
            var settings = new FractureSettings { pattern = FracturePattern.Slices, slices = new List<Plane> { new(Vector3.up, new Vector3(0f, 1.5f, 0f)) }, separateIslands = true };
            var volumes = Fracture.Run(cup, Fracture.BoundsOf(cup), settings).Select(MeshSlicer.Volume).OrderBy(v => v).ToList();
            Assert.That(volumes.Count, Is.EqualTo(3));
            Assert.That(volumes[0], Is.EqualTo(0.5f).Within(1e-3f), "the post");
            Assert.That(volumes[1], Is.EqualTo(8f).Within(1e-3f), "the wall");
            Assert.That(volumes[2], Is.EqualTo(33.5f).Within(1e-3f), "the rest");
        }

        [Test]
        public void AHollowInsideAPieceStaysInIt()
        {
            // A block with a room in it, cut beside the room: the room's walls are no piece.
            var block = Cubes((x, y, z) => x != 1 || y != 1 || z != 1, 4);
            var settings = new FractureSettings { pattern = FracturePattern.Slices, slices = new List<Plane> { new(Vector3.right, new Vector3(3f, 0f, 0f)) }, separateIslands = true };
            var pieces = Fracture.Run(block, Fracture.BoundsOf(block), settings);
            Assert.That(pieces.Count, Is.EqualTo(2));
            Assert.That(pieces.Sum(MeshSlicer.Volume), Is.EqualTo(63f).Within(1e-2f));
        }

        [Test]
        public void EveryPieceIsOneBitAndTheyStillAddUp([Values] FracturePattern pattern)
        {
            var mesh = U();
            for (int seed = 1; seed <= 20; seed++)
            {
                var settings = new FractureSettings
                {
                    pattern = pattern, pieces = 9, seed = seed, minVolume = 0f, focus = new Vector3(1.5f, 0.5f, 0.5f), axis = FractureAxis.Y, separateIslands = true,
                    points = new List<Vector3> { new(2.3f, 0.8f, 0.5f), new(0.5f, 1.9f, 0.5f), new(0.4f, 0.6f, 0.5f) },
                    slices = new List<Plane> { new(new Vector3(0.02f * seed, 1f, 0.1f).normalized, new Vector3(1.5f, 1.4f, 0.5f)) },
                };
                var pieces = Fracture.Run(MeshSlicer.FromMesh(mesh), mesh.bounds, settings);
                Assert.That(pieces.TrueForAll(p => MeshSlicer.Separate(p).Count == 1), $"seed {seed}");
                Assert.That(pieces.Sum(MeshSlicer.Volume), Is.EqualTo(5f).Within(0.005f), $"seed {seed}");
            }
        }

        [Test]
        public void WhatWasSlicedAgainAndAgainStillBreaksCleanly()
        {
            var random = new System.Random(3);
            float R(float reach) => ((float)random.NextDouble() - 0.5f) * 2f * reach;
            int before = Fracture.Failures, wrong = 0, runs = 0;
            float worst = 0f;
            for (int round = 0; round < 400; round++)
            {
                // A blade's cuts, close together and nearly alike.
                var part = MeshSlicer.Box(Vector3.zero, new Vector3(3f, 2.7f, 0.3f));
                var normal = new Vector3(R(1f), R(1f), R(0.05f)).normalized;
                var at = new Vector3(R(1f), R(1f), 0f);
                for (int cut = 0; cut < 4; cut++)
                {
                    var plane = new Plane((normal + new Vector3(R(0.02f), R(0.02f), R(0.02f))).normalized, at + new Vector3(R(0.05f), R(0.05f), 0f));
                    if (!MeshSlicer.Slice(part, plane, out var above, out var below)) continue;
                    if (MeshSlicer.Volume(above) < 1e-4f || MeshSlicer.Volume(below) < 1e-4f) continue;
                    var mesh = (cut % 2 == 0 ? above : below).ToMesh("cut");
                    part = MeshSlicer.FromMesh(mesh);
                    Object.DestroyImmediate(mesh);
                }
                float volume = MeshSlicer.Volume(part);
                var settings = new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 12, seed = round, minVolume = 0f, separateIslands = true };
                // As a skin all over it, m: a blade a millimetre thin has little volume to compare with.
                float area = part.tris.Sum(t => Enumerable.Range(0, t.Count / 3).Sum(i => Vector3.Cross(t[i * 3 + 1] - t[i * 3], t[i * 3 + 2] - t[i * 3]).magnitude * 0.5f));
                float off = Mathf.Abs(Fracture.Run(part, Fracture.BoundsOf(part), settings).Sum(MeshSlicer.Volume) - volume) / area;
                worst = Mathf.Max(worst, off);
                runs++;
                if (off > 2e-5f) wrong++;
            }
            Debug.Log($"SHAPE sliced: {wrong} of {runs} wrong, worst by a skin of {worst * 1e6f:0.0} micrometres, {Fracture.Failures - before} cuts failed");
            Assert.That(wrong, Is.Zero);
            Assert.That(Fracture.Failures, Is.EqualTo(before));
        }

        [Test]
        public void ADrilledWallBreaksCleanly()
        {
            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var shape = cylinder.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cylinder);
            int before = Fracture.Failures, wrong = 0, runs = 0;
            float worst = 0f;
            for (int turn = 0; turn < 12; turn++)
            {
                var planes = MeshSlicer.HullPlanes(shape, Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, turn * 2.5f)));
                Assert.That(MeshSlicer.Carve(MeshSlicer.Box(Vector3.zero, new Vector3(4f, 3f, 0.4f)), planes, out _, out var wall, out _));
                Assert.That(MeshSlicer.Slice(wall, new Plane(Vector3.right, new Vector3(1.2f, 0f, 0f)), out _, out var rest));
                foreach (var part in new[] { wall, rest })
                    for (int seed = 1; seed <= 12; seed++)
                    {
                        float volume = MeshSlicer.Volume(part);
                        var settings = new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 20, seed = seed, minVolume = 0f, separateIslands = true };
                        float off = Mathf.Abs(Fracture.Run(part, Fracture.BoundsOf(part), settings).Sum(MeshSlicer.Volume) - volume) / volume;
                        worst = Mathf.Max(worst, off);
                        runs++;
                        if (off > 0.002f) wrong++;
                    }
            }
            Debug.Log($"SHAPE drilled: {wrong} of {runs} wrong, worst by {worst:0.00000}, {Fracture.Failures - before} cuts failed");
            Assert.That(wrong, Is.Zero);
            Assert.That(Fracture.Failures, Is.EqualTo(before));
        }

        [Test]
        public void AMeshWithATriangleMissingIsStillCutInPieces()
        {
            // The gap lies in the plane through the origin, so the volumes are those of the closed box.
            var box = MeshSlicer.Box(new Vector3(0.5f, 0.3f, 0.2f), Vector3.one);
            int gap = Enumerable.Range(0, 12).First(i => Enumerable.Range(0, 3).All(k => Mathf.Abs(box.Outside[i * 3 + k].x) < 1e-6f));
            box.Outside.RemoveRange(gap * 3, 3);
            Assert.That(MeshSlicer.IsOpen(box));
            int before = Fracture.Failures;
            float worst = 0f;
            for (int seed = 1; seed <= 60; seed++)
            {
                var settings = new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 2 + seed / 6, seed = seed, minVolume = 0f };
                worst = Mathf.Max(worst, Mathf.Abs(Fracture.Run(box, Fracture.BoundsOf(box), settings).Sum(MeshSlicer.Volume) - 1f));
            }
            Debug.Log($"SHAPE gap: worst by {worst:0.0000}, {Fracture.Failures - before} cuts failed");
            Assert.That(worst, Is.LessThan(0.02f));
        }
    }
}
