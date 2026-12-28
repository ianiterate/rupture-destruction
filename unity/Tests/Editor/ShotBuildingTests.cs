using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What a bullet does to a building: it breaks what it hits, as far as its energy goes, and nothing else.</summary>
    public class ShotBuildingTests : BakingTests
    {
        const int Standing = -1;
        const float Rifle = 0.012f, Cannon = 0.035f;    // m

        static void Part(GameObject root, string name, Vector3 at, Vector3 size, string material) =>
            TestScene.Part(root, name, at, size).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset(material);

        // A brick wall of 5 x 3 m with a window of 1.5 m in it, a pane of glass 3 m behind it, and a second wall where a round of 420 m/s is one step later.
        static void House()
        {
            TestScene.WithGround();
            var root = new GameObject("House");
            Part(root, "Below", new Vector3(0f, 0.4f, 0f), new Vector3(5f, 0.8f, 0.22f), "Brick");
            Part(root, "Left", new Vector3(-1.625f, 1.55f, 0f), new Vector3(1.75f, 1.5f, 0.22f), "Brick");
            Part(root, "Right", new Vector3(1.625f, 1.55f, 0f), new Vector3(1.75f, 1.5f, 0.22f), "Brick");
            Part(root, "Above", new Vector3(0f, 2.65f, 0f), new Vector3(5f, 0.7f, 0.22f), "Brick");
            Part(root, "Pane", new Vector3(0f, 1.55f, 0f), new Vector3(1.5f, 1.5f, 0.012f), "Glass");
            Part(root, "Far pane", new Vector3(0f, 1.2f, 3f), new Vector3(1.5f, 2.4f, 0.012f), "Glass");
            Part(root, "Behind", new Vector3(0f, 1.5f, 8.3f), new Vector3(5f, 3f, 0.22f), "Brick");
            var building = root.AddComponent<BreakableBuilding>();
            building.material = BreakableBuildingBaker.Preset("Brick");
            building.glassPieces = 20;
            Bake(building);
        }

        static BakedBuilding Find() => Object.FindAnyObjectByType<BakedBuilding>();

        // How many pieces of a part do not stand any more.
        static int GoneOf(string part)
        {
            var house = Find();
            var (first, end) = house.structure.PiecesOf(System.Array.FindIndex(house.structure.elements, e => e.name == part));
            return Enumerable.Range(first, end - first).Count(g => house.pieces.state[g] != Standing);
        }

        static int GoneOf(params string[] parts) => parts.Sum(GoneOf);

        static Rigidbody Shoot(Vector3 at, float calibre, float speed)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = at + Vector3.back * 4f;
            go.transform.localScale = Vector3.one * calibre;
            var body = go.AddComponent<Rigidbody>();
            body.mass = calibre < Cannon ? 0.02f : 0.6f;
            body.useGravity = false;
            body.linearVelocity = Vector3.forward * speed;
            go.AddComponent<RuptureProjectile>();
            return body;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AShotThroughAWindowLeavesTheWallRoundIt([Values(Rifle, Cannon)] float calibre)
        {
            House();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            // 10 cm from the wall.
            var round = Shoot(new Vector3(0.65f, 1.5f, 0f), calibre, 420f);
            yield return TestScene.Seconds(1f);
            Assert.That(GoneOf("Pane"), Is.GreaterThan(0), "the pane is shot through");
            Assert.That(GoneOf("Below", "Left", "Right", "Above"), Is.Zero, "and nothing else goes with it");
            Assert.That(GoneOf("Far pane"), Is.GreaterThan(0), "the round goes on through what stands behind it");
            Assert.That(round.position.z, Is.GreaterThan(4f), "and on");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ARoundBreaksTheWallItHitsIfItHasTheEnergy()
        {
            House();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            Shoot(new Vector3(-1.5f, 1.5f, 0f), Rifle, 400f);
            yield return TestScene.Seconds(1f);
            Assert.That(Find().StandingShare, Is.EqualTo(1f).Within(1e-5f), "a rifle's round has a third of what a piece of brick takes");
            // (Beside where the first one came to rest.)
            Shoot(new Vector3(-1.2f, 1.5f, 0f), Cannon, 420f);
            yield return TestScene.Seconds(1f);
            Assert.That(GoneOf("Left"), Is.GreaterThan(0), "a cannon's breaks out what it hits");
            Assert.That(GoneOf("Behind"), Is.Zero, "and not what stands where it would be one step later");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ASpentRoundBreaksNothing([Values(5f, 20f)] float speed)
        {
            House();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            Shoot(new Vector3(-1.5f, 1.5f, 0f), Cannon, speed);
            yield return TestScene.Seconds(1.5f);
            Assert.That(Find().StandingShare, Is.EqualTo(1f).Within(1e-5f));
            yield return new ExitPlayMode();
        }
    }
}
