using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>With a Rupture World in the level, a building put back whole and hit the same way comes down the same way, to the last bit.</summary>
    public class RuptureWorldTests : BakingTests
    {
        [UnityTest]
        public IEnumerator EveryRoundIsTheSameWhateverWasPlayedInBetween()
        {
            TestScene.WithGround();
            var tower = SampleTower.Create(Vector3.zero, 5);
            var player = tower.GetComponent<BakedBuilding>();
            player.strain = true;
            player.safety = 1.5f;
            Bake(tower);
            new GameObject("World").AddComponent<RuptureWorld>();

            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(80);
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            Assert.That(building.gameObject.scene.name, Does.StartWith("Rupture World"), "the building lives in the new world");
            Assert.That(RuptureWorld.Physics.Raycast(Vector3.up * 50f, Vector3.down, out var below, 100f) && below.collider, "and rays meet it there");
            uint first = 0;
            for (int round = 0; round < 3; round++)
            {
                if (round == 1)
                {
                    // Something else first, as a player would.
                    building.Break(new Vector3(3f, 6f, 0f), 3f, Vector3.right * 6f);
                    yield return TestScene.Frames(173);
                    BakedBuilding.RestoreAll();
                    yield return TestScene.Frames(31);
                }
                yield return new WaitForFixedUpdate();
                building.Break(new Vector3(-3f, 1.5f, 0f), 3.5f, Vector3.right * 4f);
                for (int i = 0; i < 400; i++) yield return new WaitForFixedUpdate();
                uint sum = Checksum(out int bodies);
                Debug.Log($"SHAPE world round {round + 1}: {bodies} bodies, standing {building.StandingShare:0.0000}, checksum {sum:x8}");
                Assert.That(bodies, Is.GreaterThan(5), "something came loose");
                if (round == 0) first = sum;
                Assert.That(sum, Is.EqualTo(first), $"round {round + 1} ends where the first did");
                BakedBuilding.RestoreAll();
                yield return TestScene.Frames(20 + 7 * round);
                Assert.That(building.StandingShare, Is.EqualTo(1f).Within(1e-4f));
            }
            yield return new ExitPlayMode();
        }

        /// <summary>Where all loose parts of baked buildings are, as one number.</summary>
        /// <param name="count">How many there are.</param>
        /// <returns>The number.</returns>
        internal static uint Checksum(out int count)
        {
            var bodies = new List<BakedBody>(Object.FindObjectsByType<BakedBody>());
            // (Each building counts its own parts.)
            bodies.Sort((a, b) => a.building == b.building ? a.id.CompareTo(b.id) : string.CompareOrdinal(a.building.name, b.building.name));
            count = bodies.Count;
            uint sum = 2166136261;
            foreach (var body in bodies)
                foreach (float f in new[] { body.rb.position.x, body.rb.position.y, body.rb.position.z, body.rb.rotation.x, body.rb.rotation.y, body.rb.rotation.z, body.rb.rotation.w })
                    sum = (sum ^ (uint)System.BitConverter.SingleToInt32Bits(f)) * 16777619;
            return sum;
        }
    }
}
