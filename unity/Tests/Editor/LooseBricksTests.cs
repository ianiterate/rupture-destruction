using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A brick stands because it rests on something, not because it touches one that stands.</summary>
    public class LooseBricksTests
    {
        static readonly Vector3 Size = new(4f, 3f, 0.25f);
        static readonly Rect Frame = new(-1.2f, 0.4f, 2.4f, 1.5f), Hanging = new(-0.4f, 1f, 0.8f, 0.9f), Under = new(-0.8f, 0f, 2.8f, 1.5f);

        // A wall of brick 4 m long and 3 m high, its foot at height 0.
        static BreakableObject Wall(string material, bool rests, MeshSlicer.Part shape = null)
        {
            TestScene.WithGround();
            var go = TestScene.Cube("Wall", new Vector3(0f, 1.5f, 0f), shape != null ? Vector3.one : Size);
            if (shape != null) go.GetComponent<MeshFilter>().sharedMesh = shape.ToMesh("Doorway");
            var wall = go.AddComponent<BreakableObject>();
            wall.material = BreakableBuildingBaker.Preset(material);
            wall.pieces = 300; wall.blowsBreakSteel = true; wall.looseBricksFall = rests;
            return wall;
        }

        static BreakableObject InPlay() => Object.FindAnyObjectByType<BreakableObject>();

        static Vector2 At(BreakableObject wall, int i)
        {
            Vector3 middle = wall.Cutting.arrays[i].Centre;
            return new Vector2(middle.x, middle.y + 1.5f);
        }

        static bool Stands(BreakableObject wall, int i) => wall.Held.Holds(i) && !wall.Held.objects[i].GetComponentInParent<Rigidbody>();

        static int StandingIn(BreakableObject wall, Rect place) => Enumerable.Range(0, wall.Held.objects.Length).Count(i => place.Contains(At(wall, i)) && Stands(wall, i));

        // The pieces in a place are gone, and what is left is judged.
        static void Take(BreakableObject wall, System.Func<Vector2, bool> which)
        {
            if (!wall.IsBroken) wall.Break(new Vector3(-2f, 3f, 0f), Vector3.zero, 1e-3f);
            for (int i = 0; i < wall.Held.objects.Length; i++)
            {
                if (!wall.Held.Holds(i) || !which(At(wall, i))) continue;
                wall.Held.Loosen(i, Vector3.zero, Vector3.zero, 1f);
            }

            wall.Held.Split(0);
        }

        [Test]
        public void OnForOneAddedInTheEditorAndOffForOneMadeInCode()
        {
            TestScene.Empty();
            Assert.That(TestScene.Cube("Wall", Vector3.zero, Vector3.one).AddComponent<BreakableObject>().looseBricksFall, "added in the Editor");
            Assert.That(ScriptedDefault(), Is.False, "a scene that was saved without the setting reads it as the field has it");
        }

        // (What a scene saved before there was a setting is given: the field as the class sets it, without Reset.)
        static bool ScriptedDefault()
        {
            var go = new GameObject("Saved");
            var one = go.AddComponent<BreakableObject>();
            var fresh = (BreakableObject)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(BreakableObject));
            Object.DestroyImmediate(one);
            return fresh.looseBricksFall;
        }

        [UnityTest]
        public IEnumerator NoneHangsFromThoseAbove([Values("Brick", "Concrete", "Timber", "Steel")] string of, [Values(true, false)] bool rests)
        {
            Wall(of, rests);
            yield return new EnterPlayMode();
            var wall = InPlay();
            while (!wall.IsReady) yield return null;
            Take(wall, at => Frame.Contains(at) && !Hanging.Contains(at));
            bool falls = of == "Brick" && rests;
            int hang = StandingIn(wall, Hanging), feet = StandingIn(wall, new Rect(-2f, 0f, 0.7f, 3f)) + StandingIn(wall, new Rect(1.3f, 0f, 0.7f, 3f));
            Debug.Log($"SHAPE bricks rest, {of}, {rests}: {hang} hang, {feet} stand beside");
            Assert.That(hang, falls ? Is.Zero : Is.GreaterThan(8));
            Assert.That(feet, Is.GreaterThan(60), "what stands beside the hole stays");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABlowMakesOneHoleAndTakesNoBricksFromElsewhere()
        {
            Wall("Brick", true);
            yield return new EnterPlayMode();
            var wall = InPlay();
            while (!wall.IsReady) yield return null;
            wall.Strike(new Vector3(0f, 1.5f, -0.12f), Vector3.zero, 12000f);
            var gone = Enumerable.Range(0, wall.Held.objects.Length).Where(i => !Stands(wall, i)).ToArray();
            float furthest = gone.Max(i => (At(wall, i) - new Vector2(0f, 1.5f)).magnitude), area = gone.Sum(i => wall.Cutting.arrays[i].volume) / Size.z, round = Mathf.Sqrt(area / Mathf.PI);
            Debug.Log($"SHAPE one hole: {gone.Length} bricks, {area:0.00} m2, the furthest {furthest:0.00} m off, a round hole of that size {round:0.00} m");
            Assert.That(gone.Length, Is.GreaterThan(10));
            Assert.That(furthest, Is.LessThan((round * 1.6f) + 0.2f));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BricksThatNothingHoldsFallInClumpsAndLeaveTheHoleOpen()
        {
            Wall("Brick", true);
            yield return new EnterPlayMode();
            var wall = InPlay();
            while (!wall.IsReady) yield return null;
            wall.Strike(new Vector3(0f, 1.2f, -0.12f), Vector3.zero, 40000f);
            var loose = Enumerable.Range(0, wall.Held.objects.Length).Where(i => wall.Held.groupOf[i] >= 0 && !Stands(wall, i)).ToArray();
            float Height(int i) => wall.Held.objects[i].GetComponent<Renderer>().bounds.center.y;
            var from = loose.ToDictionary(i => i, Height);
            int largest = loose.GroupBy(i => wall.Held.groupOf[i]).Max(clump => clump.Count());
            yield return TestScene.Seconds(2.5f);
            var touched = new Collider[64];
            // (One may come to lie on a brick that stands. None hangs with nothing under it.)
            bool Lies(int i)
            {
                var box = wall.Held.objects[i].GetComponent<Renderer>().bounds;
                int near = Physics.OverlapBoxNonAlloc(box.center + (Vector3.down * 0.03f), box.extents * 0.95f, touched);
                return touched.Take(near).Any(other => other.gameObject != wall.Held.objects[i] && other.bounds.center.y < box.center.y - 0.02f);
            }

            int stuck = loose.Count(i => wall.Held.objects[i] && Height(i) > from[i] - 0.2f && from[i] > 1f && !Lies(i));
            Debug.Log($"SHAPE clumps: {loose.Length} bricks fell in clumps of up to {largest}, {stuck} still hang there");
            Assert.That(loose.Length, Is.GreaterThan(10));
            Assert.That(largest, Is.LessThanOrEqualTo(10));
            Assert.That(stuck, Is.Zero);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BricksLeanOutNoFurtherThanAsked([Values(0.25f, 1f)] float reach)
        {
            Wall("Brick", true).bricksStickOut = reach;
            yield return new EnterPlayMode();
            var wall = InPlay();
            while (!wall.IsReady) yield return null;
            Take(wall, Under.Contains);
            float bottom = 0f, top = 0f;
            for (int i = 0; i < wall.Held.objects.Length; i++)
            {
                if (!Stands(wall, i)) continue;
                Vector2 at = At(wall, i);
                if (at.y is > 1.5f and < 1.65f) bottom = Mathf.Max(bottom, at.x + 0.8f);
                if (at.y > 2.85f) top = Mathf.Max(top, at.x + 0.8f);
            }

            Debug.Log($"SHAPE bricks lean out, reach {reach}: {bottom:0.00} m at the bottom, {top:0.00} m a metre and a half up");
            Assert.That(bottom, Is.InRange(0f, reach + 0.35f));
            Assert.That(top, Is.GreaterThan(bottom + 0.5f), "each course may step out over the one below it");
            Assert.That(top, Is.LessThan(reach + 2f));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatWasBuiltOverAnOpeningStaysUntilItsSideIsGone()
        {
            // A doorway 1.6 m wide and 1.5 m high.
            Assert.That(MeshSlicer.Carve(MeshSlicer.Box(Vector3.zero, Size), MeshSlicer.HullPlanes(CubeMesh(), Matrix4x4.TRS(new Vector3(0f, -0.76f, 0f), Quaternion.identity, new Vector3(1.6f, 1.5f, 1f))), out _, out var left, out _));
            Wall("Brick", true, left);
            yield return new EnterPlayMode();
            var wall = InPlay();
            while (!wall.IsReady) yield return null;
            var over = new Rect(-0.8f, 1.5f, 1.6f, 1.5f);
            Take(wall, at => at.x > 1.7f && at.y > 2.8f);
            int before = StandingIn(wall, over);
            Assert.That(before, Is.EqualTo(Enumerable.Range(0, wall.Held.objects.Length).Count(i => over.Contains(At(wall, i)))), "all over the door stand while its sides do");
            Take(wall, at => at.x > 0.75f && at.y < 1.5f);
            int after = StandingIn(wall, over), right = StandingIn(wall, new Rect(1.2f, 1.5f, 0.8f, 1.2f));
            Debug.Log($"SHAPE over a doorway: {before} stood, {after} without its right side, {right} over that");
            Assert.That(after, Is.InRange(1, before - 10));
            Assert.That(right, Is.Zero, "nothing holds up what stood on that side");
            yield return new ExitPlayMode();
        }

        static Mesh CubeMesh()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        // Boxes in a row or a ring: those that touch are neighbours.
        static MasonrySupport Of(Bounds[] box, System.Func<int, bool> grounded, System.Func<int, bool> brick)
        {
            var near = box.Select((b, i) => Enumerable.Range(0, box.Length).Where(j => j != i && Grown(b).Intersects(box[j])).ToList()).ToArray();
            return new MasonrySupport(box, near, box.Select((_, i) => grounded(i)).ToArray(), box.Select((_, i) => brick(i)).ToArray(), 0.25f);
        }

        static Bounds Grown(Bounds b) => new(b.center, b.size + Vector3.one * 0.01f);

        static bool[] Without(int n, params int[] gone) => Enumerable.Range(0, n).Select(i => !gone.Contains(i)).ToArray();

        // Thirteen stones in half a ring of 2 m, from one foot to the other.
        static Bounds[] Arch() => Enumerable.Range(0, 13).Select(i =>
        {
            float turn = Mathf.PI * i / 12f;
            return new Bounds(new Vector3(-Mathf.Cos(turn) * 2f, Mathf.Sin(turn) * 2f, 0f), Vector3.one * 0.52f);
        }).ToArray();

        [Test]
        public void AnArchStandsWholeAndFallsWithoutItsKeystone()
        {
            var arch = Of(Arch(), i => i is 0 or 12, _ => true);
            Assert.That(arch.Standing(Without(13)), Has.All.True, "as it was built");
            var stands = arch.Standing(Without(13, 6));
            Assert.That(stands[5] || stands[7], Is.False, "the stones beside the key fall");
            Assert.That(stands[0] && stands[12], "its feet stay");
        }

        [Test]
        public void ALintelNeedsBothItsEnds()
        {
            // Two posts of three stones and a stone 2 m long over them, with two bricks on its middle.
            var box = new[]
            {
                new Bounds(new Vector3(-0.9f, 0.25f, 0f), new Vector3(0.2f, 0.5f, 0.2f)), new Bounds(new Vector3(-0.9f, 0.75f, 0f), new Vector3(0.2f, 0.5f, 0.2f)),
                new Bounds(new Vector3(0.9f, 0.25f, 0f), new Vector3(0.2f, 0.5f, 0.2f)), new Bounds(new Vector3(0.9f, 0.75f, 0f), new Vector3(0.2f, 0.5f, 0.2f)),
                new Bounds(new Vector3(0f, 1.1f, 0f), new Vector3(2f, 0.2f, 0.2f)), new Bounds(new Vector3(0f, 1.25f, 0f), new Vector3(0.2f, 0.1f, 0.2f)),
            };
            var all = Of(box, i => i is 0 or 2, _ => true);
            Assert.That(all.Standing(Without(6)), Has.All.True);
            var stands = all.Standing(Without(6, 3));
            Assert.That(stands[4] || stands[5], Is.False, "it falls off its one post, and what lies on it too");
            Assert.That(stands[0] && stands[1] && stands[2], "the posts stay");
            // Of steel it stays, held at one end, and carries the bricks on it.
            stands = Of(box, i => i is 0 or 2, i => i != 4).Standing(Without(6, 3));
            Assert.That(stands[4] && stands[5], "a steel beam holds on");
        }

        [Test]
        public void ALedgeLosesOnlyWhatIsStruckOffIt()
        {
            // Six stones out from a wall, further than bricks lean.
            var box = Enumerable.Range(0, 6).Select(i => new Bounds(new Vector3(i * 0.3f, 1f, 0f), new Vector3(0.3f, 0.2f, 0.3f))).ToArray();
            var ledge = Of(box, i => i == 0, _ => true);
            Assert.That(ledge.Standing(Without(6)), Has.All.True, "as it was built");
            Assert.That(ledge.Standing(Without(6, 5)), Is.EqualTo(Without(6, 5)), "its end is gone and no more");
            Assert.That(ledge.Standing(Without(6, 2, 5)), Is.EqualTo(Without(6, 2, 3, 4, 5)), "nothing holds what lies beyond");
        }
    }
}
