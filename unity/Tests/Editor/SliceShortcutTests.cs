using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What a slice skips to be quick must not change what it makes.</summary>
    public class SliceShortcutTests
    {
        // A closed solid of unit cubes: only the faces between a filled cell and an empty one, corners shared.
        static MeshSlicer.Part Cubes(params (int x, int y, int z)[] cells)
        {
            var filled = new HashSet<(int, int, int)>(cells);
            var part = new MeshSlicer.Part();
            var steps = new[] { (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1) };
            foreach (var (x, y, z) in cells)
                foreach (var (dx, dy, dz) in steps)
                {
                    if (filled.Contains((x + dx, y + dy, z + dz))) continue;
                    var n = new Vector3(dx, dy, dz);
                    Vector3 u = Vector3.Cross(n, dy != 0 ? Vector3.right : Vector3.up), v = Vector3.Cross(n, u);
                    Vector3 c = new Vector3(x, y, z) + n * 0.5f;
                    Vector3 a = c - u * 0.5f - v * 0.5f, b = c + u * 0.5f - v * 0.5f, d = c + u * 0.5f + v * 0.5f, e = c - u * 0.5f + v * 0.5f;
                    if (Vector3.Dot(Vector3.Cross(b - a, d - a), n) < 0f) { (b, e) = (e, b); }
                    part.Outside.AddRange(new[] { a, b, d, a, d, e });
                }
            return part;
        }

        static MeshSlicer.Part Ring()
        {
            var cells = new List<(int, int, int)>();
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 4; y++)
                    if (x == 0 || x == 3 || y == 0 || y == 3) cells.Add((x, y, 0));
            return Cubes(cells.ToArray());
        }

        // Every part a run of random cuts makes: where the slicer says "one island" without looking, looking agrees.
        static (int known, int several) CutAtRandom(MeshSlicer.Part solid, int seed, int cuts)
        {
            var random = new System.Random(seed);
            int known = 0, several = 0;
            MeshSlicer.Islands(solid);
            var todo = new List<MeshSlicer.Part> { solid };
            for (int i = 0; i < cuts && todo.Count > 0; i++)
            {
                var part = todo[random.Next(todo.Count)];
                if (!MeshSlicer.Slice(part, AnyPlane(random, Fracture.BoundsOf(part), i), out var above, out var below)) continue;
                foreach (var half in new[] { above, below })
                {
                    int real = MeshSlicer.Separate(half).Count;
                    if (half.oneIsland) { known++; Assert.That(real, Is.EqualTo(1), $"cut {i}: said to be one island, is {real}"); }
                    if (real > 1) several++;
                    todo.AddRange(MeshSlicer.Islands(half).FindAll(island => MeshSlicer.Volume(island) > 0.05f));
                }
            }
            return (known, several);
        }

        // (Every third cut along an axis: the cuts that run along faces and through corners.)
        static Plane AnyPlane(System.Random random, Bounds within, int cut)
        {
            float Next(float lo, float hi) => lo + (float)random.NextDouble() * (hi - lo);
            var point = new Vector3(Next(within.min.x, within.max.x), Next(within.min.y, within.max.y), Next(within.min.z, within.max.z));
            var normal = new Vector3(Next(-1f, 1f), Next(-1f, 1f), Next(-1f, 1f)).normalized;
            var straight = cut % 2 == 0 ? Vector3.up : Vector3.right;
            return new Plane(cut % 3 == 0 ? straight : normal, point);
        }

        [Test]
        public void OneIslandIsOnlyAssumedWhereItIsTrue()
        {
            // A U: cut across its arms it falls into several. A ring: one cut leaves it one piece, with two cut faces.
            var u = Cubes((0, 0, 0), (1, 0, 0), (2, 0, 0), (0, 1, 0), (2, 1, 0), (0, 2, 0), (2, 2, 0));
            int known = 0, several = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var (k, s) = CutAtRandom(seed % 2 == 0 ? Ring() : u, seed, 60);
                known += k; several += s;
            }
            Assert.That(known, Is.GreaterThan(100), "the shortcut was taken");
            Assert.That(several, Is.GreaterThan(5), "and cuts that leave several islands were among them");
        }

        [Test]
        public void TwoSolidsInOneMeshAreStillToldApart()
        {
            var two = Cubes((0, 0, 0), (3, 0, 0));
            Assert.That(MeshSlicer.Islands(two).Count, Is.EqualTo(2));
            Assert.That(two.oneIsland, Is.False);
            // Through the first cube only: the side that holds the whole second cube is two islands.
            Assert.That(MeshSlicer.Slice(two, new Plane(Vector3.up, new Vector3(0f, 0.2f, 0f)), out var above, out var below));
            Assert.That(above.oneIsland || below.oneIsland, Is.False);
            Assert.That(MeshSlicer.Islands(above).Count, Is.EqualTo(2));
            Assert.That(MeshSlicer.Islands(below).Count, Is.EqualTo(2));
        }

        [Test]
        public void TheLightHullKeepsThePointsThatReachFurthest()
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var arrays = MeshSlicer.FromMesh(sphere.GetComponent<MeshFilter>().sharedMesh).ToArrays(Matrix4x4.identity);
            Object.DestroyImmediate(sphere);
            var hull = arrays.LightHull();
            Assert.That(hull.Length, Is.EqualTo(96));
            Assert.That(new HashSet<Vector3>(hull).Count, Is.EqualTo(96), "each point once");
            foreach (var axis in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                float all = float.NegativeInfinity, kept = float.NegativeInfinity;
                foreach (var p in arrays.hull) all = Mathf.Max(all, Vector3.Dot(p, axis));
                foreach (var p in hull) kept = Mathf.Max(kept, Vector3.Dot(p, axis));
                Assert.That(kept, Is.EqualTo(all).Within(0.02f), $"as far along {axis} as the whole");
            }
            Assert.That(arrays.LightHull(), Is.EqualTo(hull), "the same every time");
        }

        [UnityTest]
        public IEnumerator AMeshIsReadOnceForAllThatShareItAndAgainWhenItChanges()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var mesh = Object.Instantiate(Resources.GetBuiltinResource<Mesh>("Cube.fbx"));
            BreakableObject Block(Vector3 at)
            {
                var go = new GameObject("Block");
                go.SetActive(false);
                go.transform.position = at;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>();
                var b = go.AddComponent<BreakableObject>();
                b.cutAhead = false; b.holdTogether = false;
                go.SetActive(true);
                return b;
            }
            BreakableObject first = Block(Vector3.zero), second = Block(new Vector3(5f, 0f, 0f));
            Assert.That(second.Volume, Is.EqualTo(first.Volume).Within(1e-4f));
            foreach (var block in new[] { first, second })
            {
                var parts = block.Slice(new Plane(Vector3.up, block.transform.position + new Vector3(0f, 0.25f, 0f)));
                Assert.That(parts.Count, Is.EqualTo(2));
                Assert.That(parts[0].Volume + parts[1].Volume, Is.EqualTo(1f).Within(1e-3f));
                Assert.That(Mathf.Min(parts[0].Volume, parts[1].Volume), Is.EqualTo(0.25f).Within(1e-3f), "each cut where its own plane was");
            }
            // The mesh made twice as tall: what is made of it from now on is cut at its new size.
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++) v[i].y *= 2f;
            mesh.vertices = v;
            mesh.RecalculateBounds();
            var tall = Block(new Vector3(10f, 0f, 0f));
            Assert.That(tall.Volume, Is.EqualTo(2f).Within(1e-3f));
            var halves = tall.Slice(new Plane(Vector3.up, tall.transform.position));
            Assert.That(halves.Count, Is.EqualTo(2));
            Assert.That(halves[0].Volume, Is.EqualTo(1f).Within(1e-3f));
            yield return new ExitPlayMode();
        }

        /// <summary>What a foundation box holds stays when the object is sliced, whichever side of the cut it is on; the rest gets a body that falls.</summary>
        [UnityTest]
        public IEnumerator AFoundationBoxHoldsThePartItReachesInto()
        {
            yield return new EnterPlayMode();
            var fixedAt = new GameObject("Fixed").AddComponent<RuptureFoundation>();
            fixedAt.transform.position = new Vector3(0f, 0.5f, 0f);
            fixedAt.size = new Vector3(2f, 0.2f, 2f);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var block = go.AddComponent<BreakableObject>();
            var parts = block.Slice(new Plane(Vector3.up, Vector3.zero));
            Assert.That(parts.Count, Is.EqualTo(2));
            foreach (var part in parts)
            {
                bool above = part.GetComponent<Renderer>().bounds.center.y > 0f;
                Assert.That(part.GetComponent<Rigidbody>().isKinematic, Is.EqualTo(above), above ? "the held part stays" : "the other falls");
            }

            yield return new ExitPlayMode();
        }
    }
}
