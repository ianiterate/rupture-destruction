using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A wall that is drilled and sliced over and over keeps a closed surface, and all of its volume.</summary>
    public class DrilledWallTests
    {
        static readonly Vector3 WallSize = new(4f, 3f, 0.4f);
        // A twenty-sided hole 1 m across through 0.4 m.
        static readonly float Hole = 0.5f * 20f * 0.25f * Mathf.Sin(Mathf.PI / 10f) * 0.4f;

        static Mesh Primitive(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        static List<Plane> Drill(Mesh shape, Vector3 at, Quaternion turn, float width) =>
            MeshSlicer.HullPlanes(shape, Matrix4x4.TRS(at, turn, new Vector3(width, 1f, width)));

        static MeshSlicer.Part Drilled(MeshSlicer.Part wall, float x, float turned = 0f)
        {
            Assert.That(MeshSlicer.Carve(wall, Drill(Primitive(PrimitiveType.Cylinder), new Vector3(x, 0f, 0f), Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, turned, 0f), 1f), out _, out var left, out _));
            return left;
        }

        [Test]
        public void AHoleIsAsLargeAsTheDrill()
        {
            // (A side of the drill that failed to cut used to be left out: the hole came out too large.)
            for (int turn = 0; turn < 18; turn++)
            {
                var left = Drilled(MeshSlicer.Box(Vector3.zero, WallSize), 0.3f, turn);
                Assert.That(MeshSlicer.Volume(left), Is.EqualTo(4.8f - Hole).Within(1e-4f), $"turned {turn} degrees");
                Assert.That(MeshSlicer.HasHoles(left), Is.False, $"turned {turn} degrees");
            }
        }

        [Test]
        public void TwoHolesAtOneHeightLeaveNoGap()
        {
            // The top and bottom of the second hole lie in the planes of those of the first.
            var left = Drilled(Drilled(MeshSlicer.Box(Vector3.zero, WallSize), 0.7f), -0.7f);
            Assert.That(MeshSlicer.Volume(left), Is.EqualTo(4.8f - 2f * Hole).Within(1e-4f));
            Assert.That(MeshSlicer.HasHoles(left), Is.False);
        }

        [Test]
        public void AStepIsCutAtItsOwnHeight()
        {
            // An L on its back: the cut runs in the plane of the lower part's top.
            Assert.That(MeshSlicer.Carve(MeshSlicer.Box(Vector3.zero, Vector3.one * 2f), Drill(Primitive(PrimitiveType.Cube), new Vector3(1f, 0.5f, 0f), Quaternion.identity, 2f + 1e-3f), out _, out var step, out _));
            Assert.That(MeshSlicer.Volume(step), Is.LessThan(7f));
            Assert.That(MeshSlicer.Slice(step, new Plane(Vector3.up, Vector3.zero), out var above, out var below));
            Assert.That(MeshSlicer.Volume(above) + MeshSlicer.Volume(below), Is.EqualTo(MeshSlicer.Volume(step)).Within(1e-4f));
            Assert.That(MeshSlicer.HasHoles(above) || MeshSlicer.HasHoles(below), Is.False);
        }

        [Test]
        public void AFaceThatIsMissingIsStillFilledAfterACut()
        {
            var left = Drilled(MeshSlicer.Box(Vector3.zero, WallSize), 0.7f);
            var outer = left.Outside;
            for (int i = outer.Count - 3; i >= 0; i -= 3)
                if (Enumerable.Range(i, 3).All(k => outer[k].x < -1.999f)) outer.RemoveRange(i, 3);
            Assert.That(MeshSlicer.HasHoles(left), "the wall's end is gone");
            var filled = MeshSlicer.Closed(left, 0.02f);
            Assert.That(MeshSlicer.Volume(filled), Is.EqualTo(4.8f - Hole).Within(1e-3f));
            Assert.That(MeshSlicer.HasHoles(filled), Is.False);
        }

        [TestCase(false, false, TestName = "HolesAndSlicesOnAGridLeaveNoGap")]
        [TestCase(true, false, TestName = "HolesAtOneHeightAndSlicesLeaveNoGap")]
        [TestCase(false, true, TestName = "HolesAndSlicesAnywhereLeaveNoGap")]
        public void HolesAndSlices(bool oneHeight, bool anywhere)
        {
            var wrong = new List<string>();
            int steps = 0;
            for (int seed = 0; seed < 60; seed++) steps += CutOver(new RandomCuts(seed, oneHeight, anywhere), $"seed {seed}", wrong);
            Debug.Log($"SHAPE drilled and sliced: {wrong.Count} wrong of {steps}");
            Assert.That(steps, Is.GreaterThan(150));
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        // One wall, cut five times over, or until a cut goes wrong. Returns how many went through it.
        static int CutOver(RandomCuts cuts, string name, List<string> wrong)
        {
            var part = MeshSlicer.Box(Vector3.zero, WallSize);
            int steps = 0;
            for (int step = 0; step < 5; step++)
            {
                if (!cuts.TryNext(part, out var next, out float expected)) continue;
                steps++;
                float volume = MeshSlicer.Volume(next), filled = MeshSlicer.Volume(MeshSlicer.Closed(next, 0.02f));
                // (Filled: what breaking it does first. There is no hole, so there is nothing to fill.)
                if (MeshSlicer.HasHoles(next) || Mathf.Abs(volume - expected) > 1e-4f || Mathf.Abs(filled - volume) > 1e-4f)
                {
                    wrong.Add($"{name} step {step}: {volume:0.00000} m3 of {expected:0.00000}, {filled:0.00000} once filled");
                    break;
                }
                // As a sliced object is: a mesh again, and read from that.
                var mesh = next.ToMesh("Wall");
                part = MeshSlicer.FromMesh(mesh);
                Object.DestroyImmediate(mesh);
            }
            return steps;
        }

        // Holes and slices one after another: on a grid of 0.25 m, all holes at one height if asked, or anywhere and at any angle.
        sealed class RandomCuts
        {
            readonly Mesh round = Primitive(PrimitiveType.Cylinder), square = Primitive(PrimitiveType.Cube);
            readonly System.Random random;
            readonly bool oneHeight, anywhere;

            public RandomCuts(int seed, bool oneHeight, bool anywhere)
            {
                random = new System.Random(seed);
                this.oneHeight = oneHeight;
                this.anywhere = anywhere;
            }

            // What is left of a part after the next cut, and how much that should be. False: it missed.
            public bool TryNext(MeshSlicer.Part part, out MeshSlicer.Part left, out float expected) =>
                random.NextDouble() < 0.6 ? TryHole(part, out left, out expected) : TrySlice(part, out left, out expected);

            bool TryHole(MeshSlicer.Part part, out MeshSlicer.Part left, out float expected)
            {
                var shape = random.NextDouble() < 0.3 ? square : round;
                var at = new Vector3(Place(1.8f), oneHeight ? 0f : Place(1.3f), 0f);
                var turn = anywhere ? Quaternion.Euler(90f + Any(10f), Any(10f), Any(90f)) : Quaternion.Euler(90f, 0f, 0f);
                bool cut = MeshSlicer.Carve(part, Drill(shape, at, turn, 0.6f), out var core, out left, out _);
                expected = cut ? MeshSlicer.Volume(part) - MeshSlicer.Volume(core) : 0f;
                return cut;
            }

            // (The larger side goes on.)
            bool TrySlice(MeshSlicer.Part part, out MeshSlicer.Part left, out float expected)
            {
                var onGrid = anywhere || random.NextDouble() < 0.5 ? Vector3.right : Vector3.up;
                var normal = anywhere ? new Vector3(Any(1f), Any(1f), Any(0.3f)).normalized : onGrid;
                left = null;
                expected = 0f;
                if (!MeshSlicer.Slice(part, new Plane(normal, new Vector3(Place(1.8f), Place(1.3f), 0f)), out var above, out var below)) return false;
                bool more = MeshSlicer.Volume(above) > MeshSlicer.Volume(below);
                left = more ? above : below;
                expected = MeshSlicer.Volume(part) - MeshSlicer.Volume(more ? below : above);
                return true;
            }

            float Any(float reach) => ((float)random.NextDouble() - 0.5f) * 2f * reach;
            float Place(float reach) => anywhere ? Any(reach) : Mathf.Round(Any(reach) * 4f) / 4f;
        }

        [UnityTest]
        public IEnumerator ADrilledWallSlicedAndDrilledAgainBreaksIntoAllOfItself()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.transform.localScale = WallSize;
            wall.SetActive(false);
            var breakable = wall.AddComponent<BreakableObject>();
            breakable.pieces = 20; breakable.holdTogether = false; breakable.cutAhead = false;
            wall.SetActive(true);
            yield return null;
            float density = breakable.Mass / 4.8f;
            var round = Primitive(PrimitiveType.Cylinder);
            static List<BreakableObject> Standing() => Object.FindObjectsByType<BreakableObject>(FindObjectsInactive.Exclude).Where(b => !b.IsBroken).ToList();
            void DrillAll(float x)
            {
                var place = Matrix4x4.TRS(new Vector3(x, 0f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                foreach (var b in Standing()) b.Cut(round, place, ShapeCut.Carve);
            }
            DrillAll(0f);
            foreach (var b in Standing()) b.Slice(new Plane(Vector3.right, new Vector3(1.2f, 0f, 0f)));
            DrillAll(-1.2f);
            foreach (var b in Standing()) b.Slice(new Plane(new Vector3(0.1f, 1f, 0f).normalized, new Vector3(0f, 0.2f, 0f)));
            var left = Standing();
            Assert.That(left.Count, Is.GreaterThan(3));
            Assert.That(left.Sum(b => b.Mass), Is.EqualTo((4.8f - 2f * Hole) * density).Within(density * 0.001f), "what the drill took is all that is gone");
            foreach (var b in left)
            {
                float mass = b.Mass;
                b.Break(b.transform.position, Vector3.zero);
                Assert.That(b.Pieces.Sum(p => p.mass), Is.EqualTo(mass).Within(mass * 0.01f), $"the pieces of {b.name} are all of it");
            }
            yield return new ExitPlayMode();
        }
    }
}
