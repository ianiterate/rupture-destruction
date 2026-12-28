using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Fields that are smaller than what they work on: on a part of a window, or on one part of a wall.</summary>
    public class FieldSmallTests : FieldBuildingTests
    {
        static BakedBuilding Panel(string name, Vector3 at, Vector3 size, string material, int glassPieces = 0)
        {
            var root = new GameObject(name);
            Part(root, "Panel", at, size, material);
            Part(root, "Post", at + new Vector3(size.x * 0.5f + 0.1f, 0f, 0f), new Vector3(0.2f, size.y, 0.2f), "Steel");
            var building = root.AddComponent<BreakableBuilding>();
            building.glassPieces = glassPieces;
            Bake(building);
            return root.GetComponent<BakedBuilding>();
        }

        static List<int> Gone(BakedBuilding building, string element)
        {
            var (first, end) = building.structure.PiecesOf(System.Array.FindIndex(building.structure.elements, e => e.name == element));
            return Enumerable.Range(first, end - first).Where(g => !building.pieces.StandsYet(g)).ToList();
        }

        // The box round a piece in the world.
        static Bounds BoxOf(BakedBuilding building, int g) =>
            Geometry.Across(building.pieces.BoundsOf(g), building.transform.localToWorldMatrix * building.structure.elements[building.pieces.elementOf[g]].toStructure);

        /// <summary>Wherever on a wall it is put, a small one breaks what it touches there, and the rest of the wall stands.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator OnOnePartOfAWallItBreaksThatPart()
        {
            TestScene.WithGround();
            Panel("Wall", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 0.3f), "Brick");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Wall");
            yield return TestScene.Steps(10);
            foreach (var at in new[] { new Vector3(-1.9f, 2.1f, 0f), new Vector3(0.7f, 1.2f, 0.1f), new Vector3(1.6f, 1.9f, -0.12f), new Vector3(0.05f, 2.4f, 0f), new Vector3(-0.4f, 1.6f, 0.2f) })
            {
                var field = Field(at, 0.15f, f => (f.damage, f.lasts) = (100f, 0.1f));
                yield return TestScene.Steps(8);
                var gone = Gone(building, "Panel");
                Debug.Log($"SHAPE small field at {at}: {gone.Count} of {building.PieceCount} pieces");
                Assert.That(gone.Count, Is.InRange(1, 6), $"at {at}");
                foreach (int g in gone) Assert.That(Mathf.Sqrt(BoxOf(building, g).SqrDistance(at)), Is.LessThan(1f), $"at {at}, piece {g}");
                Object.Destroy(field.gameObject);
                building.Restore();
                yield return TestScene.Steps(5);
                Assert.That(building.StandingShare, Is.EqualTo(1f).Within(1e-4f), "as it was");
            }

            yield return new ExitPlayMode();
        }

        /// <summary>A part of a pane that is baked in pieces goes, and the rest stays. A pane that is one piece goes whole, touched at a corner.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator OnAPartOfAWindowItBreaksThatPart()
        {
            TestScene.WithGround();
            Vector3 corner = new(-0.8f, 1.8f, 0f);
            Panel("Pieces", new Vector3(0f, 1f, 0f), new Vector3(2f, 2f, 0.03f), "Glass", 24);
            Panel("Whole", new Vector3(9.6f, 1.4f, 0f), new Vector3(1f, 1f, 0.03f), "Glass");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            BakedBuilding pieces = Find("Pieces"), whole = Find("Whole");
            yield return TestScene.Steps(10);
            Field(corner, 0.12f, f => (f.damage, f.lasts) = (15f, 0.1f));
            Field(corner + Vector3.right * 10f, 0.12f, f => (f.damage, f.lasts) = (15f, 0.1f));
            yield return TestScene.Steps(10);
            var gone = Gone(pieces, "Panel");
            int all = pieces.structure.PieceCountOf(0);
            Debug.Log($"SHAPE small field on a pane: {gone.Count} of {all} pieces");
            Assert.That(gone.Count, Is.InRange(1, all / 3));
            foreach (int g in gone) Assert.That(Mathf.Sqrt(BoxOf(pieces, g).SqrDistance(corner)), Is.LessThan(0.8f));
            Assert.That(Stands(whole, "Panel"), Is.Zero);
            yield return new ExitPlayMode();
        }

        /// <summary>A thin one of any shape goes through a wall like a blade: what it touches goes, and nothing else is hurt.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AThinOneOfAnyShapeBreaksWhatItTouches()
        {
            TestScene.WithGround();
            var wall = Panel("Wall", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 0.3f), "Brick").transform;
            (wall.position, wall.rotation) = (new Vector3(3f, 0f, 1f), Quaternion.Euler(0f, 25f, 0f));
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Wall");
            var (first, end) = building.structure.PiecesOf(System.Array.FindIndex(building.structure.elements, e => e.name == "Panel"));
            yield return TestScene.Steps(10);
            foreach (var shape in new[] { FieldShape.Box, FieldShape.Column, FieldShape.Plane, FieldShape.Path })
            {
                var field = Thin(shape, building.transform);
                var zone = new FieldZone();
                zone.Take(field);
                var touched = Enumerable.Range(first, end - first).Where(g => zone.Find(building.fieldReach.PlaceOf(field, g, true), out _)).ToList();
                yield return TestScene.Steps(8);
                Debug.Log($"SHAPE thin {shape}: touches {touched.Count} of {end - first} pieces");
                Assert.That(touched.Count, Is.InRange(3, (end - first) / 2), shape.ToString());
                foreach (int g in touched) Assert.That(building.pieces.StandsYet(g), Is.False, $"{shape}: piece {g} is touched");
                foreach (int g in Enumerable.Range(first, end - first).Except(touched)) Assert.That(building.damage.ShareOf(g), Is.Zero, $"{shape}: piece {g} is not");
                Object.Destroy(field.gameObject);
                building.Restore();
                yield return TestScene.Steps(5);
            }

            yield return new ExitPlayMode();
        }

        // Through a wall of 6 by 3 m, 8 cm thick.
        static RuptureField Thin(FieldShape shape, Transform wall) => Field(wall.TransformPoint(new Vector3(0.3f, shape == FieldShape.Column ? 0.2f : 1.4f, 0.02f)), 0.04f, field =>
        {
            (field.shape, field.damage, field.lasts, field.height, field.size) = (shape, 100f, 0.1f, 2.4f, new Vector3(5f, 0.08f, 1f));
            field.transform.rotation = wall.rotation;
            if (shape == FieldShape.Plane) (field.radius, field.transform.rotation) = (0.08f, wall.rotation * Quaternion.Euler(-90f, 0f, 0f));
            for (int i = -1; i < 2 && shape == FieldShape.Path; i++)
            {
                var point = new GameObject("Point").transform;
                point.SetParent(field.transform, false);
                point.localPosition = new Vector3(i * 2f, i * 0.5f, 0f);
            }
        });

        /// <summary>The Editor shows it before the game plays: the pane breaks, and the one beside it has nothing.</summary>
        [Test]
        public void ThePreviewShowsWhatItBreaks()
        {
            TestScene.WithGround();
            Panels("Glass", "Brick", "Concrete");
            var field = Field(new Vector3(1.4f, 1.9f, 0.05f), 0.1f, f => (f.damage, f.lasts, f.fromStart) = (15f, 0.5f, false));
            Rupture.Editor.FieldPreview.Show(field, 0.6f);
            var building = Find("Panels");
            var trial = Rupture.Editor.FieldPreview.Of(building);
            Assert.That(trial, Is.Not.Null);
            float Share(string name) => trial.ShareOf(System.Array.FindIndex(building.structure.elements, e => e.name == name));
            Assert.That(Share("Glass"), Is.GreaterThanOrEqualTo(1f));
            Assert.That(Share("Brick"), Is.LessThan(0.9f));
            Assert.That(trial.Broken, Is.EqualTo(1));
            field.transform.position = new Vector3(4f, 1.9f, 0.05f);
            Rupture.Editor.FieldPreview.Show(field, 0.6f);
            Assert.That(Share("Glass"), Is.LessThan(0.9f), "moved to the brick, it leaves the glass alone");
            Assert.That(trial.Copy.damage.ShareOf(building.structure.PiecesOf(0).first), Is.Zero);
            Rupture.Editor.FieldPreview.Drop();
        }

        /// <summary>The nearest point of a solid is found from its corners: none of them lies further the way the point is.</summary>
        [Test]
        public void TheNearestPointOfASolidIsFoundFromItsCorners()
        {
            var dice = new System.Random(3);
            Vector3 Any(float size) => new Vector3((float)dice.NextDouble() - 0.5f, (float)dice.NextDouble() - 0.5f, (float)dice.NextDouble() - 0.5f) * size;
            int inside = 0;
            for (int turn = 0; turn < 2000; turn++)
            {
                var corners = new Vector3[2 + dice.Next(4, 24)];
                var flat = new Vector3(1f, 1f, turn % 3 == 0 ? 0.02f : 1f);
                for (int i = 0; i < corners.Length; i++) corners[i] = Vector3.Scale(Any(1f), flat) + Vector3.right;
                Vector3 scale = turn % 2 == 0 ? Vector3.one : new Vector3(2f, 1f, 0.5f), p = Vector3.Scale(Vector3.right, scale) + Any(turn % 5 == 0 ? 0.1f : 3f);
                Vector3 at = Geometry.ClosestOfHull(p, corners, 1, corners.Length - 2, scale), to = p - at;
                if (to.sqrMagnitude == 0f) inside++;
                for (int i = 1; i < corners.Length - 1; i++)
                    Assert.That(Vector3.Dot(to, Vector3.Scale(corners[i], scale) - at), Is.LessThan(2e-3f * (0.01f + to.magnitude)), $"turn {turn}: {corners.Length - 2} corners");
            }

            Assert.That(inside, Is.InRange(100, 1000));
        }

        /// <summary>One that is beside a part, however near, does nothing to it.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator BesideAPartItDoesNothing()
        {
            TestScene.WithGround();
            Panel("Wall", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 0.3f), "Brick");
            var block = TestScene.Breakable(new Vector3(0f, 1.5f, -6f), 14, true);
            block.transform.localScale = new Vector3(4f, 3f, 0.3f);
            block.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Wall");
            var one = Object.FindAnyObjectByType<BreakableObject>();
            yield return new WaitUntil(() => one.IsReady);
            yield return TestScene.Steps(10);
            Field(new Vector3(0.7f, 1.3f, 0.36f), 0.2f, f => (f.damage, f.weaken, f.load, f.temperature) = (1e5f, 0.9f, 5f, 900f));
            Field(new Vector3(1f, 1.5f, -5f), 0.2f, f => (f.damage, f.weaken) = (1e5f, 0.9f));       // in the box round the block, and not in the block
            yield return TestScene.Steps(20);
            Assert.That(building.StandingShare, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(building.damage.IsNone);
            Assert.That(building.strength.Of(0), Is.EqualTo(1f));
            Assert.That(one.IsBroken, Is.False);
            yield return new ExitPlayMode();
        }

        /// <summary>It weakens, heats and loads what it touches as a large one does.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ItWeakensHeatsAndLoadsWhatItTouches()
        {
            TestScene.WithGround();
            Frame("Parts", Vector3.zero, true);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Parts");
            yield return TestScene.Steps(30);
            Vector3 column = new(2f, 1.5f, 2f), other = new(-2f, 1.5f, -2f);
            float before = building.StrainAt(column);
            var field = Field(new Vector3(1.9f, 0.7f, 1.95f), 0.05f, f => (f.weaken, f.temperature) = (0.2f, 300f));
            yield return TestScene.Steps(40);
            Assert.That(building.StrainAt(column), Is.EqualTo(before / 0.8f).Within(before * 0.08f), "weaker");
            Assert.That(building.TemperatureAt(column), Is.GreaterThan(building.TemperatureAt(other) + 5f), "warmer");
            field.Stop();
            building.Restore();
            yield return TestScene.Steps(30);
            before = building.StrainAt(column);
            float beforeOther = building.StrainAt(other);
            Field(new Vector3(2f, 3.1f, 2f), 0.08f, f => f.load = 4f);
            yield return TestScene.Steps(20);
            Assert.That(building.StrainAt(column), Is.GreaterThan(before * 1.05f), "what lies on it weighs more there");
            Debug.Log($"SHAPE small load {before:0.000} to {building.StrainAt(column):0.000}, across {beforeOther:0.000} to {building.StrainAt(other):0.000}");
            Assert.That(building.StrainAt(other), Is.LessThan(beforeOther * 1.05f));
            yield return new ExitPlayMode();
        }

        /// <summary>A single object that holds together loses the part that it is put on, and no more.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator OnASingleObjectItBreaksThePartThatItIsOn()
        {
            TestScene.WithGround();
            var made = TestScene.Breakable(new Vector3(0f, 1.5f, 0f), 60, true);
            made.holdTogether = true;
            made.transform.localScale = new Vector3(5f, 3f, 0.3f);
            made.transform.rotation = Quaternion.Euler(0f, 30f, 0f);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var one = Object.FindAnyObjectByType<BreakableObject>();
            yield return new WaitUntil(() => one.IsReady);
            yield return TestScene.Steps(10);
            Vector3 at = one.transform.TransformPoint(new Vector3(0.33f, 0.21f, 0f));
            float each = one.BreakEnergy / one.Volume * 3f / 1000f;
            Field(at, 0.35f, f => (f.damage, f.lasts) = (each, 0.1f));
            yield return TestScene.Steps(12);
            Assert.That(one.IsBroken);
            var held = one.Held;
            var gone = Enumerable.Range(0, one.Cutting.arrays.Count).Where(i => !held.Holds(i)).ToList();
            Debug.Log($"SHAPE small field on an object: {gone.Count} of {one.Cutting.arrays.Count} pieces");
            Assert.That(gone.Count, Is.InRange(1, 20));
            foreach (int i in gone) Assert.That((one.transform.position + one.transform.rotation * one.Cutting.arrays[i].Centre - at).magnitude, Is.LessThan(1.3f));
            yield return new ExitPlayMode();
        }
    }
}
