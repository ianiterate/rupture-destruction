using System.Collections;
using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What a saw does to a building: it goes through its pieces, and does not take them out.</summary>
    public class SawTests : BakingTests
    {
        static void Wall()
        {
            var root = new GameObject("Wall");
            TestScene.Part(root, "Wall", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 0.25f));
            Bake(root, "Brick");
        }

        static RuptureBlade Blade(float wide, float deep = 1f)
        {
            var saw = new GameObject("Saw");
            saw.transform.position = new Vector3(0f, 20f, 0f);
            var box = saw.AddComponent<BoxCollider>();
            (box.isTrigger, box.size) = (true, new Vector3(wide, 0.03f, deep));
            var blade = saw.AddComponent<RuptureBlade>();
            (blade.planeAxis, blade.kerfWidth) = (BladeAxis.Y, 0.05f);
            return blade;
        }

        static bool SeesThrough(float high, float x = 0f) => !Physics.Raycast(new Vector3(x, high, 2f), Vector3.back, 4f, ~0, QueryTriggerInteraction.Ignore);

        // Cuts at one height, now, and takes the saw away.
        static bool CutAt(RuptureBlade blade, BakedBuilding what, float high)
        {
            blade.transform.position = new Vector3(0f, high, 0f);
            Physics.SyncTransforms();
            bool cut = blade.Cut(what);
            blade.transform.position = new Vector3(0f, 20f, 0f);
            return cut;
        }

        /// <summary>A slot as wide as the kerf: nothing beside it goes, nothing falls, and restored the wall is whole.</summary>
        [UnityTest]
        public IEnumerator ABladeLeavesASlotInAWall()
        {
            TestScene.WithGround();
            Wall();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var wall = Object.FindAnyObjectByType<BakedBuilding>();
            var blade = Blade(1.5f);
            yield return null;
            Assert.That(SeesThrough(1.7f), Is.False, "the wall is there");
            int pieces = wall.StandingPieces;
            Assert.That(CutAt(blade, wall, 1.7f), "it cuts");
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(SeesThrough(1.7f), "there is a slot");
            foreach (float beside in new[] { 1.6f, 1.65f, 1.75f, 1.8f }) Assert.That(SeesThrough(beside), Is.False, $"and nothing but that, at {beside} m");
            Assert.That(SeesThrough(1.7f, 2.5f), Is.False, "and no farther than the blade goes");
            Assert.That(wall.StandingPieces, Is.EqualTo(pieces), "no piece is lost");
            Assert.That(wall.StandingShare, Is.GreaterThan(0.97f), "nor much of its weight");
            wall.Restore();
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(SeesThrough(1.7f), Is.False, "restored, it is whole");
            yield return new ExitPlayMode();
        }

        /// <summary>Asked to, a blade takes out every piece it touches, as wide as they are.</summary>
        [UnityTest]
        public IEnumerator ABladeTakesWholePiecesIfAsked()
        {
            TestScene.WithGround();
            Wall();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var wall = Object.FindAnyObjectByType<BakedBuilding>();
            var blade = Blade(1.5f);
            blade.wholePieces = true;
            yield return null;
            int pieces = wall.StandingPieces;
            Assert.That(CutAt(blade, wall, 1.7f), "it cuts");
            yield return null;
            Assert.That(wall.StandingPieces, Is.LessThan(pieces), "pieces are gone");
            Assert.That(wall.StandingShare, Is.LessThan(0.97f), "a real gap");
            yield return new ExitPlayMode();
        }

        /// <summary>Sawn right through its columns a floor comes down by the kerf, and lies on what is left of them.</summary>
        [UnityTest]
        public IEnumerator SawnRightThroughItComesDownByTheKerf()
        {
            TestScene.WithGround();
            var root = new GameObject("Frame");
            for (int c = 0; c < 4; c++) TestScene.Part(root, "Column", new Vector3(c % 2 * 4f - 2f, 1.5f, c / 2 * 4f - 2f), new Vector3(0.3f, 3f, 0.3f));
            TestScene.Part(root, "Slab", new Vector3(0f, 3.1f, 0f), new Vector3(4.6f, 0.2f, 4.6f));
            Bake(root);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var frame = Object.FindAnyObjectByType<BakedBuilding>();
            var blade = Blade(6f, 6f);
            yield return null;
            Assert.That(CutAt(blade, frame, 1.2f), "it cuts");
            for (int i = 0; i < 150; i++) yield return null;
            Assert.That(Physics.Raycast(new Vector3(0f, 9f, 0f), Vector3.down, out var hit, 20f, ~0, QueryTriggerInteraction.Ignore));
            Assert.That(hit.point.y, Is.InRange(3.05f, 3.19f), "its roof, 3.2 m high before");
            Assert.That(frame.StandingShare, Is.LessThan(0.5f), "what is above the cut does not stand on the ground");
            yield return new ExitPlayMode();
        }
    }
}
