using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>With Loose Bricks Fall, what is made of brick in a baked building does not hang from what is above a hole.</summary>
    public class BrickBuildingTests : BakingTests
    {
        static readonly Vector3 Size = new(6f, 3f, 0.25f);

        // A wall on the ground, in many pieces, with a slab on it.
        static BakedBuilding Wall(string material, bool rests)
        {
            TestScene.WithGround();
            var root = new GameObject("House");
            TestScene.Part(root, "Wall", new Vector3(0f, Size.y * 0.5f, 0f), Size).AddComponent<BreakableElement>().pieces = 160;
            var house = Bake(root, material);
            house.looseBricksFall = rests;
            return house;
        }

        // What still stands of the wall over the hole, m2, and in all.
        static (float over, float all) Left(BakedBuilding house, float half, float top)
        {
            float over = 0f, all = 0f;
            for (int g = 0; g < house.structure.pieceCount; g++)
            {
                if (house.pieces.state[g] != PieceState.Standing) continue;
                float area = house.pieces.Baked(g).volume / Size.z;
                var at = house.pieces.centre[g];
                all += area;
                if (at.y > top && Mathf.Abs(at.x) < half - (at.y - top)) over += area;
            }

            return (over, all);
        }

        [UnityTest]
        public IEnumerator BrickOverAHoleFallsAndAnythingElseStays([Values("Brick", "Concrete")] string material, [Values] bool rests)
        {
            Wall(material, rests);
            yield return new EnterPlayMode();
            var house = Object.FindAnyObjectByType<BakedBuilding>();
            yield return TestScene.Steps(3);
            Assert.That(house.StandingShare, Is.EqualTo(1f), "it stands as it was built");
            house.RemoveBox(new Vector3(0f, 1f, 0f), Quaternion.identity, new Vector3(1.2f, 0.6f, 1f));
            yield return TestScene.Steps(20);
            var (over, all) = Left(house, 1.2f, 1.6f);
            Debug.Log($"SHAPE brick building: {material}, rests {rests}: {over:0.00} m2 hangs over the hole, {all:0.0} m2 stands in all");
            if (material == "Brick" && rests) Assert.That(over, Is.LessThan(0.25f));
            else Assert.That(over, Is.GreaterThan(0.7f));
            Assert.That(all, Is.GreaterThan(9f), "the rest of the wall stands");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator OfHousesHitInTheSameStepEachLosesItsBrick()
        {
            var first = Wall("Brick", true);
            for (int i = 1; i < 7; i++) Object.Instantiate(first.gameObject, Vector3.forward * (6f * i), Quaternion.identity);
            yield return new EnterPlayMode();
            var houses = Object.FindObjectsByType<BakedBuilding>();
            yield return TestScene.Steps(3);
            foreach (var house in houses) house.RemoveBox(house.transform.position + Vector3.up, Quaternion.identity, new Vector3(1.2f, 0.6f, 1f));
            yield return TestScene.Steps(20);
            Assert.That(houses, Has.Length.EqualTo(7));
            foreach (var house in houses) Assert.That(Left(house, 1.2f, 1.6f).over, Is.LessThan(0.25f));
            yield return new ExitPlayMode();
        }

        /// <summary>With a Rupture World several brick buildings that are struck together come down the same way in every round, however quick the frames are.</summary>
        /// <returns>The steps of the test.</returns>
        [UnityTest]
        public IEnumerator EveryRoundOfManyBrickHousesIsTheSame([Values] bool rests)
        {
            var first = Wall("Brick", rests);
            for (int i = 1; i < 4; i++) Object.Instantiate(first.gameObject, Vector3.forward * (6f * i), Quaternion.identity).name = $"House {i}";
            new GameObject("World").AddComponent<RuptureWorld>();
            yield return new EnterPlayMode();
            var houses = BakedBuilding.All.OrderBy(house => house.name, System.StringComparer.Ordinal).ToArray();
            uint sum = 0;
            for (int round = 0; round < 4; round++)
            {
                Time.captureDeltaTime = Time.fixedDeltaTime * (round == 0 ? 1f : 0.3f * round);
                yield return TestScene.Steps(40);
                foreach (var house in houses) house.RemoveBox(house.transform.position + Vector3.up, Quaternion.identity, new Vector3(2.2f, 0.6f, 1f));
                yield return TestScene.Steps(300);
                uint now = RuptureWorldTests.Checksum(out int bodies);
                Debug.Log($"SHAPE brick rests {rests} round {round + 1}: {bodies} bodies, checksum {now:x8}");
                Assert.That(bodies, Is.GreaterThan(1), "brick came loose");
                if (round == 0) sum = now;
                Assert.That(now, Is.EqualTo(sum), $"round {round + 1} ends where the first did");
                BakedBuilding.RestoreAll();
            }

            yield return new ExitPlayMode();
        }

        // Two brick walls with a floor and a lintel on them, all said to be of brick.
        static BakedBuilding Hall()
        {
            TestScene.WithGround();
            var root = new GameObject("Hall");
            foreach (float x in new[] { -2f, 2f }) TestScene.Part(root, $"Wall {x}", new Vector3(x, 1.5f, 0f), new Vector3(0.25f, 3f, 4f));
            TestScene.Part(root, "Floor", new Vector3(0f, 3.1f, 0f), new Vector3(4.25f, 0.2f, 4f));
            TestScene.Part(root, "Lintel", new Vector3(0f, 2.8f, 0f), new Vector3(3.75f, 0.3f, 0.25f));
            var hall = Bake(root, "Brick");
            hall.looseBricksFall = true;
            return hall;
        }

        [UnityTest]
        public IEnumerator AFloorOfBrickStaysWithAHoleInItAndTheCheckNamesIt()
        {
            Hall();
            var said = Editor.RuptureChecker.Check().ConvertAll(f => f.Message);
            string spans = said.Find(m => m.Contains("Loose Bricks Fall is on"));
            Assert.That(spans, Does.Contain("Floor").And.Contain("Lintel").And.Not.Contain("Wall"));
            yield return new EnterPlayMode();
            var hall = Object.FindAnyObjectByType<BakedBuilding>();
            yield return TestScene.Steps(3);
            hall.RemoveBox(new Vector3(0f, 3f, 1f), Quaternion.identity, new Vector3(0.4f, 1f, 0.4f));
            yield return TestScene.Steps(20);
            Assert.That(hall.StandingShare, Is.GreaterThan(0.85f), "only what was taken out is gone");
            yield return new ExitPlayMode();
        }

        [Test]
        public void WhatSpansIsAFloorOrALintelAndNoWallOrColumn()
        {
            static bool Spans(float x, float y, float z) => BrickRest.Spans(new Bounds(Vector3.zero, new Vector3(x, y, z)));
            Assert.That(Spans(4f, 0.2f, 4f) && Spans(1.2f, 0.2f, 0.12f) && Spans(3f, 0.3f, 0.3f), "floor, lintel, beam");
            Assert.That(Spans(4f, 3f, 0.25f) || Spans(5f, 0.7f, 0.22f) || Spans(0.4f, 3f, 0.4f), Is.False, "wall, the brick over a window, column");
        }

        [Test]
        public void OnlyANewBuildingThatAPersonBakesHasItOn()
        {
            TestScene.WithGround();
            static BakedBuilding One(string name, bool byHand, bool isNew)
            {
                var root = new GameObject(name);
                TestScene.Part(root, "Wall", new Vector3(0f, 1.5f, 0f), new Vector3(2f, 3f, 0.25f));
                if (!isNew) root.AddComponent<BakedBuilding>();
                if (!byHand) return Bake(root, "Brick");
                var building = root.AddComponent<BreakableBuilding>();
                UnityEditor.AssetDatabase.DeleteAsset(UnityEditor.AssetDatabase.GetAssetPath(Editor.AddedByHand.Bake(building)));
                return root.GetComponent<BakedBuilding>();
            }

            Assert.That(One("Baked by a person", true, true).looseBricksFall, Is.True);
            Assert.That(One("Baked by a script", false, true).looseBricksFall, Is.False, "a game's own scripts make what they made");
            Assert.That(One("Baked before", true, false).looseBricksFall, Is.False, "a building that is there already falls as it did");
        }

        [Test]
        public void ItSaysHowMuchBrickCanFallTogether()
        {
            TestScene.WithGround();
            var root = new GameObject("Two walls");
            foreach (float x in new[] { -3f, 3f }) TestScene.Part(root, $"Wall {x}", new Vector3(x, 1.5f, 0f), new Vector3(0.25f, 3f, 4f));
            var count = Editor.BrickCount.Of(Bake(root, "Brick").structure);
            Assert.That(count.Pieces, Is.EqualTo(2 * count.Together).And.GreaterThan(10), "two walls alike that do not touch");
            Assert.That(count.Describe(), Does.EndWith("So few do not make a slow frame."));
            var hall = Editor.BrickCount.Of(Hall().structure);
            Assert.That(hall.Together, Is.LessThan(hall.Pieces), "the floor and the lintel are no brick to it, so they join nothing");
        }
    }
}
