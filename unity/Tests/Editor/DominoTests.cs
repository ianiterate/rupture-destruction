using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>One building that falls against the next pushes it over, the way it fell itself.</summary>
    public class DominoTests : BakingTests
    {
        const float Side = 4.8f, Column = 0.7f, Ground = 3f, Floor = 0.3f, Apart = 8.6f;

        static void Stage()
        {
            TestScene.WithGround(600f, 600f);
            new GameObject("World").AddComponent<RuptureWorld>();
        }

        // A narrow house on four columns: five storeys of four walls and a floor.
        static BakedBuilding House(string name, float x, float storey = 3f, float deep = Side, float walls = 0.3f)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(x, 0f, 0f);
            for (int c = 0; c < 4; c++)
                TestScene.Part(root, $"Column {c}", new Vector3((c % 2 == 0 ? -1f : 1f) * (deep - Column) * 0.5f, Ground * 0.5f, (c < 2 ? -1f : 1f) * (Side - Column) * 0.5f), new Vector3(Column, Ground, Column));
            const int storeys = 5;
            for (int s = 0; s <= storeys; s++)
            {
                float y = Ground + s * storey;
                TestScene.Part(root, $"Floor {s}", new Vector3(0f, y + Floor * 0.5f, 0f), new Vector3(deep, Floor, Side));
                if (s == storeys) break;
                float high = storey - Floor, middle = y + Floor + high * 0.5f;
                for (int d = -1; d <= 1; d += 2)
                {
                    TestScene.Part(root, $"Wall {s} x{d}", new Vector3(d * (deep - walls) * 0.5f, middle, 0f), new Vector3(walls, high, Side));
                    TestScene.Part(root, $"Wall {s} z{d}", new Vector3(0f, middle, d * (Side - walls) * 0.5f), new Vector3(deep - 2f * walls, high, walls));
                }
            }
            var player = Bake(root);
            player.strain = true; player.safety = 2.6f; player.tippingMargin = 0.4f;
            return player;
        }

        // A heavy slab on four thin posts that stand clear of the house under it.
        static void SlabOver(string name, float x, float bottom, float thick)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(x, 0f, 0f);
            for (int c = 0; c < 4; c++)
                TestScene.Part(root, $"Post {c}", new Vector3((c % 2 == 0 ? -1f : 1f) * 3.3f, bottom * 0.5f, (c < 2 ? -1f : 1f) * 3.3f), new Vector3(0.6f, bottom, 0.6f));
            TestScene.Part(root, "Slab", new Vector3(0f, bottom + thick * 0.5f, 0f), new Vector3(7.2f, thick, 7.2f));
            Bake(root).strain = false;
        }

        // Takes the posts away from top to bottom, so that the slab comes down by itself.
        static void DropSlab(BakedBuilding slab)
        {
            for (int c = 0; c < 4; c++)
            {
                var post = slab.structure.elements.First(e => e.name == $"Post {c}").bounds;
                for (float y = 0.4f; y < post.max.y; y += 0.8f) slab.Remove(slab.transform.TransformPoint(new Vector3(post.center.x, y, post.center.z)), 0.9f);
            }
        }

        static BakedBuilding Named(string name) => BakedBuilding.All.First(b => b.name == name);

        static Vector3 PlaceOf(BakedBuilding building, string element) => building.transform.TransformPoint(building.structure.elements.First(e => e.name == element).bounds.center);

        static void Take(BakedBuilding building, params string[] elements)
        {
            foreach (string e in elements) building.Remove(PlaceOf(building, e), 1.3f);
        }

        static IEnumerator Settle()
        {
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 60; i++) yield return null;
        }

        static bool Down(BakedBuilding building) => building.StandingShare < 0.5f;

        // How far the middle of what has fallen of a building lies from where it stood, to the right.
        static float Went(BakedBuilding building)
        {
            float loose = 0f, mass = 0f;
            foreach (var b in Object.FindObjectsByType<BakedBody>().Where(b => b.active && b.building == building)) { loose += b.rb.worldCenterOfMass.x * b.Mass; mass += b.Mass; }
            return mass > 0f ? loose / mass - building.WorldBounds.center.x : 0f;
        }

        // Fells the first of a row to the right, and tells after how many steps each came down (-1: it still stands).
        static IEnumerator Fell(BakedBuilding[] row, int[] downAt, float seconds)
        {
            for (int i = 0; i < row.Length; i++) downAt[i] = -1;
            Take(row[0], "Column 1", "Column 3");
            for (int step = 0; step < seconds * 50f; step++)
            {
                yield return null;
                for (int i = 0; i < row.Length; i++) if (downAt[i] < 0 && Down(row[i])) downAt[i] = step;
            }
        }

        static BakedBuilding[] Row() => Enumerable.Range(1, 4).Select(i => Named($"House {i}")).ToArray();

        [UnityTest]
        public IEnumerator ARowOfFourGoesDownOneAfterAnotherTheWayTheFirstOneFell()
        {
            Stage();
            float[] storey = { 3f, 3f, 2.7f, 3.3f };
            for (int i = 0; i < 4; i++) House($"House {i + 1}", i * Apart, storey[i]);
            yield return new EnterPlayMode();
            yield return Settle();
            var row = Row(); var downAt = new int[4];
            foreach (var h in row) Assert.That(h.structure.totalMass, Is.InRange(260000f, 340000f), h.name);
            yield return Fell(row, downAt, 8f);
            Assert.That(downAt, Is.All.GreaterThanOrEqualTo(0), "all of them came down: " + string.Join(", ", downAt));
            Assert.That(downAt, Is.Ordered.Ascending, "one after another");
            Assert.That(downAt[3] - downAt[1], Is.GreaterThan(25), "not all at once: each has to fall against the next");
            for (int i = 1; i < 4; i++) Assert.That(Went(row[i]), Is.GreaterThan(3f), $"{row[i].name} went over to the right");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WithNoneOfThePushCountedTheThirdIsNeverReached()
        {
            Stage();
            for (int i = 0; i < 4; i++) House($"House {i + 1}", i * Apart).pushShare = 0f;
            yield return new EnterPlayMode();
            yield return Settle();
            var row = Row(); var downAt = new int[4];
            yield return Fell(row, downAt, 8f);
            // (One that goes over lies more than 3 m further on. What is still loose of one that sat down lies up to 1.5 m to either side.)
            Assert.That(Went(row[1]), Is.LessThan(2f), "the second does not go over to the right");
            Assert.That(downAt[2], Is.EqualTo(-1), "the third stands");
            Assert.That(downAt[3], Is.EqualTo(-1), "and so does the fourth");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ALastOneTwiceAsHeavyAndAsDeepStaysUp()
        {
            Stage();
            for (int i = 0; i < 3; i++) House($"House {i + 1}", i * Apart);
            House("House 4", 3 * Apart + Side * 0.5f, 3f, Side * 2f, 0.45f);
            yield return new EnterPlayMode();
            yield return Settle();
            var row = Row(); var downAt = new int[4];
            Assert.That(row[3].structure.totalMass, Is.GreaterThan(1.9f * row[0].structure.totalMass), "twice as heavy");
            yield return Fell(row, downAt, 12f);
            Assert.That(downAt.Take(3), Is.All.GreaterThanOrEqualTo(0), "the three before it came down: " + string.Join(", ", downAt));
            Assert.That(row[3].StandingShare, Is.GreaterThan(0.95f), "it is chipped, no more");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatFallsStraightDownOnARoofWeighsOnItAsBefore()
        {
            Stage();
            string[] houses = { "Counted", "Not counted" };
            for (int i = 0; i < 2; i++)
            {
                House(houses[i], i * 40f).pushShare = 1f - i;
                SlabOver($"Slab {i}", i * 40f, 18.8f, 0.15f);
            }
            yield return new EnterPlayMode();
            yield return Settle();
            var weight = new float[2]; var downAt = new[] { -1, -1 };
            float went = 0f;
            Named(houses[0]).LoadedBy += (_, kg) => weight[0] += kg;
            Named(houses[1]).LoadedBy += (_, kg) => weight[1] += kg;
            for (int i = 0; i < 2; i++) DropSlab(Named($"Slab {i}"));
            for (int step = 0; step < 300; step++)
            {
                yield return null;
                for (int i = 0; i < 2; i++) if (downAt[i] < 0 && Down(Named(houses[i]))) downAt[i] = step;
                // (Just after it came down. Later the mean of what is still loose says more of which rubble was cleared first.)
                if (step == downAt[0] + 50 && downAt[0] >= 0) went = Went(Named(houses[0]));
            }
            Assert.That(weight[1], Is.GreaterThan(20000f), "it came down on the roof");
            Assert.That(weight[0], Is.EqualTo(weight[1]).Within(0.06f * weight[1]), "all of its weight bears down");
            Assert.That(downAt[1], Is.GreaterThan(0), "it is too much for the house");
            Assert.That(downAt[0], Is.EqualTo(downAt[1]).Within(10), "and just as soon with pushes counted");
            Assert.That(Mathf.Abs(went), Is.LessThan(0.5f), "straight down");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator APushTopplesTheWayItGoesAndOnlyIfItIsHardAndHighEnough()
        {
            Stage();
            string[] names = { "High", "Low", "Light", "Not counted", "Without strain", "Other way" };
            for (int i = 0; i < names.Length; i++)
            {
                var house = House(names[i], i * 40f);
                house.pushShare = names[i] == "Not counted" ? 0f : 1f;
                house.strain = names[i] != "Without strain";
            }
            yield return new EnterPlayMode();
            yield return Settle();
            const float high = 15f, low = 5f, hard = 5e5f;   // N
            static void Push(string name, float height, float push) => Named(name).Loaded(Named(name).transform.position + new Vector3(-Mathf.Sign(push) * Side * 0.5f, height, 0f), 0f, new Vector3(push, 0f, 0f));
            Push("High", high, hard); Push("Low", low, hard); Push("Light", high, hard * 0.3f);
            Push("Not counted", high, hard); Push("Without strain", high, hard); Push("Other way", high, -hard);
            for (int i = 0; i < 200; i++) yield return null;
            foreach (string name in new[] { "Low", "Light", "Not counted" }) Assert.That(Named(name).StandingShare, Is.GreaterThan(0.999f), name);
            foreach (string name in new[] { "High", "Without strain" })
            {
                Assert.That(Down(Named(name)), name);
                Assert.That(Went(Named(name)), Is.GreaterThan(3f), $"{name}: over to the right");
            }
            Assert.That(Went(Named("Other way")), Is.LessThan(-3f), "pushed from the right it goes to the left");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator APushLoadsTheColumnsOnTheFarSideAndEasesThoseOnTheNearSide()
        {
            Stage();
            House("House", 0f).uneven = 0f;
            yield return new EnterPlayMode();
            yield return Settle();
            var house = Named("House");
            float At(int column) => house.StrainAt(PlaceOf(house, $"Column {column}"));
            float near = At(0), far = At(1);
            Assert.That(near, Is.EqualTo(far).Within(0.06f * far), "about alike before");
            house.Loaded(house.transform.position + new Vector3(-Side * 0.5f, 15f, 0f), 0f, new Vector3(2e5f, 0f, 0f));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.That(At(1), Is.GreaterThan(1.3f * far), "the far side carries more");
            Assert.That(At(0), Is.LessThan(0.7f * near), "the near side less");
            Assert.That(At(0) + At(1), Is.EqualTo(near + far).Within(0.05f * (near + far)), "it is the same weight");
            Assert.That(At(3), Is.EqualTo(At(1)).Within(0.05f * At(1)), "both columns of the far side alike");
            for (int i = 0; i < 120; i++) yield return null;
            Assert.That(At(1), Is.EqualTo(far).Within(0.03f * far), "and when the push is over all is as it was");
            Assert.That(house.StandingShare, Is.GreaterThan(0.999f));
            yield return new ExitPlayMode();
        }
    }
}
