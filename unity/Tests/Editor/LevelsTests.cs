using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>
    /// The storeys and rooms a bake finds, and how a part that lands breaks along them with <see cref="BakedBuilding.largeToSmall"/>.
    /// </summary>
    public class LevelsTests : BakingTests
    {
        const float Storey = 3f, Slab = 0.2f, Wall = 0.2f;

        // Rooms of 4 by 4 m in a row, with walls round each and a door between them; storey on storey, and a parapet on top.
        static GameObject Flats(int storeys, int rooms, float turned = 0f)
        {
            var root = new GameObject("Flats");
            for (int s = 0; s < storeys; s++)
            {
                float foot = s * Storey, high = Storey - Slab;
                for (int r = 0; r < rooms; r++)
                {
                    float x = r * 4f;
                    Put(root, "Slab", new Vector3(x + 2f, foot + high + Slab / 2f, 2f), new Vector3(4f, Slab, 4f), turned);
                    foreach (float z in new[] { 0f, 4f }) Put(root, "Long", new Vector3(x + 2f, foot + high / 2f, z), new Vector3(4f - Wall, high, Wall), turned);
                }

                for (int w = 0; w <= rooms; w++)
                {
                    bool door = w > 0 && w < rooms;
                    if (!door) { Put(root, "End", new Vector3(w * 4f, foot + high / 2f, 2f), new Vector3(Wall, high, 4f + Wall), turned); continue; }
                    Put(root, "BesideDoor", new Vector3(w * 4f, foot + high / 2f, 0.7f), new Vector3(Wall, high, 1.2f), turned);
                    Put(root, "BesideDoor", new Vector3(w * 4f, foot + high / 2f, 3.3f), new Vector3(Wall, high, 1.2f), turned);
                    Put(root, "AboveDoor", new Vector3(w * 4f, foot + high - 0.4f, 2f), new Vector3(Wall, 0.8f, 1.4f), turned);
                }
            }

            Put(root, "Parapet", new Vector3(rooms * 2f, storeys * Storey + 0.3f, 0f), new Vector3(rooms * 4f, 0.6f, Wall), turned);
            return root;
        }

        static void Put(GameObject root, string name, Vector3 centre, Vector3 size, float turned)
        {
            var turn = Quaternion.Euler(0f, turned, 0f);
            var part = TestScene.Part(root, name, turn * centre, size);
            part.transform.localRotation = turn;
            part.AddComponent<BreakableElement>().cut = BreakableElement.CutMode.KeepWhole;
        }

        // As a building that was baked before a bake found storeys.
        static void ForgetStoreys(BakedStructure baked)
        {
            for (int m = 0; m < baked.elements.Length; m++) baked.elements[m].storey = baked.elements[m].room = 0;
        }

        static int Count(IEnumerable<int> numbers) => numbers.Distinct().Count();

        [Test]
        public void TheBakeFindsStoreysAndTheRoomsInThem([Values(0f, 30f)] float turned)
        {
            TestScene.Empty();
            var baked = Bake(Flats(3, 2, turned)).structure;
            Assert.That(Count(baked.elements.Select(e => e.storey)), Is.EqualTo(3), "the parapet goes with the storey under it");
            foreach (var e in baked.elements)
                Assert.That(e.storey, Is.EqualTo(Mathf.Min(3, 1 + Mathf.FloorToInt(e.bounds.center.y / Storey))), $"{e.name} at {e.bounds.center.y:0.0} m");
            Assert.That(Count(baked.elements.Select(e => e.room)), Is.EqualTo(6), "two in each storey");
            Assert.That(baked.elements.Min(e => e.room), Is.EqualTo(1));
            Assert.That(baked.elements.Max(e => e.room), Is.EqualTo(6), "none left out");
            foreach (var room in baked.elements.GroupBy(e => e.room))
            {
                Assert.That(Count(room.Select(e => e.storey)), Is.EqualTo(1), "a room is in one storey");
                Assert.That(room.Count(e => e.name == "Slab"), Is.EqualTo(1), "each with its own ceiling");
                Assert.That(room.Count(e => e.name == "End"), Is.EqualTo(1), "and its own end wall");
            }
        }

        [Test]
        public void AStoreyWithoutWallsIsDividedIntoBaysAndABuildingWithoutFloorsByHeight()
        {
            TestScene.Empty();
            var hall = new GameObject("Hall");
            for (int i = 0; i <= 4; i++) for (int k = 0; k <= 2; k++) Put(hall, "Column", new Vector3(i * 5f, 1.5f, k * 5f), new Vector3(0.4f, 3f, 0.4f), 0f);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++) Put(hall, "Slab", new Vector3(i * 5f + 2.5f, 3.1f, k * 5f + 2.5f), new Vector3(5f, 0.2f, 5f), 0f);
            var open = Bake(hall).structure;
            Assert.That(Count(open.elements.Select(e => e.storey)), Is.EqualTo(1));
            Assert.That(Count(open.elements.Select(e => e.room)), Is.EqualTo(8), "a bay for each slab");
            Assert.That(open.elements.Where(e => e.name == "Slab").Select(e => e.room), Is.Unique);

            var chimney = new GameObject("Chimney");
            for (int i = 0; i < 12; i++) Put(chimney, "Ring", new Vector3(30f, i + 0.5f, 0f), new Vector3(1.5f, 1f, 1.5f), 0f);
            Assert.That(Count(Bake(chimney).structure.elements.Select(e => e.storey)), Is.EqualTo(4), "12 m, about 3 m each");
        }

        [Test]
        public void TheCheckAsksForANewBakeOnlyWhenThatIsNeeded()
        {
            TestScene.Empty();
            var flats = Bake(Flats(2, 1));
            bool Says() => RuptureChecker.Check().Exists(f => f.About == flats && f.Message.Contains("Large To Small"));
            flats.largeToSmall = true;
            Assert.That(Says(), Is.False, "it knows its storeys");
            ForgetStoreys(flats.structure);
            Assert.That(Says(), "it was baked before there were any");
            flats.largeToSmall = false;
            Assert.That(Says(), Is.False, "and does not need them");
            flats.largeToSmall = true;
            RuptureChecker.Check().Find(f => f.About == flats && f.Message.Contains("Large To Small")).Fix();
            Assert.That(Says(), Is.False, "its button bakes it again");
        }

        // Drops a block of three storeys of four rooms, and says how many storeys the loose parts of several elements span at most just after it landed.
        static IEnumerator Drop(BakedBuilding flats, List<int> storeys)
        {
            for (int i = 0; i < 10; i++) yield return null;
            var under = flats.structure.bounds;
            flats.RemoveBox(flats.transform.TransformPoint(new Vector3(under.center.x, 1.2f, under.center.z)), Quaternion.identity, new Vector3(20f, 2.2f, 8f));
            // (First all of it falls as one, and the walls that were left under it with it.)
            for (int i = 0; i < 20; i++) yield return null;
            int before = Loose(flats).Count(b => b.elements.Count > 1);
            for (int i = 0; i < 300 && Loose(flats).Count(b => b.elements.Count > 1) <= before; i++) yield return null;
            foreach (var part in Loose(flats)) if (part.elements.Count > 1) storeys.Add(Count(part.elements.Select(m => flats.structure.elements[m].storey)));
        }

        static List<BakedBody> Loose(BakedBuilding of) => Object.FindObjectsByType<BakedBody>().Where(b => b.active && b.building == of).ToList();

        [UnityTest]
        public IEnumerator ABlockThatLandsLosesWholeFloorsAndLengthsOfWallAndNoStoreyStaysStanding()
        {
            TestScene.WithGround();
            var made = Bake(Flats(4, 4));
            Assert.That(made.largeToSmall, Is.False, "only when asked for");
            made.largeToSmall = true;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var flats = Object.FindAnyObjectByType<BakedBuilding>();
            yield return Drop(flats, new List<int>());
            int StoreysOf(BakedBody b) => Count(b.elements.Select(m => flats.structure.elements[m].storey));
            int RoomsOf(BakedBody b) => Count(b.elements.Select(m => flats.structure.elements[m].room));
            int whole = 0, walls = 0;
            for (int i = 0; i < 500; i++)
            {
                var loose = Loose(flats);
                whole = Mathf.Max(whole, loose.Count(b => b.IsLoneElement));
                walls = Mathf.Max(walls, loose.Count(b => b.elements.Count > 1 && RoomsOf(b) == 1));
                yield return null;
            }
            Assert.That(whole, Is.GreaterThan(5), "single floors, walls and columns were loose whole");
            Assert.That(walls, Is.GreaterThan(1), "and lengths of wall with their columns");
            Assert.That(Loose(flats).Where(b => b.elements.Count > 1).All(b => StoreysOf(b) == 1), "no part is of two storeys any more");
            Assert.That(Loose(flats).Any(b => flats.proppedParts.StandsInStoreys(b) && flats.proppedParts.StandsTall(b)), Is.False, "and none of them still stands");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ATowerGoesOverTheSideItIsCutOnAndTurnsAboutWhatIsCrushedThereBitByBit()
        {
            TestScene.WithGround();
            Bake(Flats(9, 2)).largeToSmall = true;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var tower = Object.FindAnyObjectByType<BakedBuilding>();
            for (int i = 0; i < 10; i++) yield return null;
            var whole = tower.structure.bounds;
            tower.RemoveBox(tower.transform.TransformPoint(new Vector3(whole.min.x + whole.size.x * 0.175f - 0.5f, 1.5f, whole.center.z)), Quaternion.identity, new Vector3(whole.size.x * 0.35f + 1f, 2.4f, 8f));
            float leans = 0f;
            Vector3 way = Vector3.zero;
            int cameOut = 0;
            for (int i = 0; i < 300; i++)
            {
                yield return null;
                var loose = Loose(tower);
                if (loose.Exists(b => b.onFoot)) cameOut = Mathf.Max(cameOut, loose.Count(b => b.IsLoneElement && b.elements.All(m => tower.structure.elements[m].storey == 1)));
                var top = loose.Where(b => b.elements.Count > 10).OrderByDescending(b => b.rb.mass).FirstOrDefault();
                if (!top || Vector3.Angle(top.transform.up, Vector3.up) <= leans) continue;
                leans = Vector3.Angle(top.transform.up, Vector3.up);
                way = top.transform.up;
            }
            Assert.That(leans, Is.GreaterThan(45f), "it falls over, and does not drop straight down");
            Assert.That(way.x, Is.LessThan(-0.5f), "to the side that was taken out");
            Assert.That(cameOut, Is.Zero, "no wall came whole out of what it turns about");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABuildingBakedBeforeThereWereStoreysBreaksAsBefore()
        {
            TestScene.WithGround();
            var made = Bake(Flats(4, 4));
            ForgetStoreys(made.structure);
            EditorUtility.SetDirty(made.structure);
            made.largeToSmall = true;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var flats = Object.FindAnyObjectByType<BakedBuilding>();
            Assert.That(flats.groups.InOrder, Is.False);
            yield return Drop(flats, new List<int>());
            for (int i = 0; i < 100; i++) yield return null;
            Assert.That(flats.StandingShare, Is.LessThan(0.5f), "it comes down all the same");
            yield return new ExitPlayMode();
        }
    }
}
