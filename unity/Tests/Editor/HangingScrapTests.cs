using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A storey that comes loose falls onto what is seen of it, and is not held up by a box that reaches down to the last scrap under it.</summary>
    public class HangingScrapTests : BakingTests
    {
        const float Storey = 3f, UnderFloor = 2.75f, Scrap = 1.75f;     // m

        // Two storeys of three by two bays of 4 m on columns, walls round the upper one, and under its corner a piece of wall that does not reach the ground.
        static void House()
        {
            TestScene.WithGround();
            var root = new GameObject("House");
            for (int s = 0; s < 2; s++)
            {
                float foot = s * Storey;
                for (int x = 0; x < 4; x++)
                    for (int z = 0; z < 3; z++) TestScene.Part(root, "Column", new Vector3(x * 4f - 6f, foot + UnderFloor * 0.5f, z * 4f - 4f), new Vector3(0.4f, UnderFloor, 0.4f));
                for (int x = 0; x < 3; x++)
                {
                    for (int z = 0; z < 2; z++) TestScene.Part(root, "Slab", new Vector3(x * 4f - 4f, foot + UnderFloor + 0.125f, z * 4f - 2f), new Vector3(4f, 0.25f, 4f));
                    if (s > 0) foreach (float z in new[] { -4f, 4f }) TestScene.Part(root, "Wall", new Vector3(x * 4f - 4f, foot + UnderFloor * 0.5f, z), new Vector3(3.6f, UnderFloor, 0.25f));
                }
            }
            foreach (float x in new[] { -4f, 4f }) TestScene.Part(root, "Scrap", new Vector3(x, (Scrap + UnderFloor) * 0.5f, x), new Vector3(2.4f, UnderFloor - Scrap, 0.25f));
            Bake(root);
        }

        // How low the boxes of a loose part reach under its middle, as it was built, m.
        static float LowestUnderTheMiddle(BakedBody body) => body.boxes.Take(body.boxesUsed)
            .Where(b => Mathf.Abs(b.center.x) < b.size.x * 0.5f && Mathf.Abs(b.center.z) < b.size.z * 0.5f)
            .Select(b => b.center.y - b.size.y * 0.5f).DefaultIfEmpty(float.MaxValue).Min();

        [UnityTest]
        public IEnumerator AScrapUnderAStoreyHoldsUpNothingBesideIt([Values(false, true)] bool broken)
        {
            House();
            yield return new EnterPlayMode();
            int usual = BakedBuilding.CoarseAbove;
            BakedBuilding.CoarseAbove = 0;      // (as in a part with many loose pieces: they share boxes)
            var house = Object.FindAnyObjectByType<BakedBuilding>();
            yield return TestScene.Steps(5);
            if (broken) foreach (float x in new[] { -5f, 5f }) house.RemoveBox(new Vector3(x, 2f, Mathf.Sign(x) * 4f), Quaternion.identity, new Vector3(0.6f, 0.4f, 0.6f));
            house.RemoveBox(new Vector3(0f, 0.8f, 0f), Quaternion.identity, new Vector3(16f, 1.6f, 12f));
            yield return TestScene.Steps(5);
            BakedBuilding.CoarseAbove = usual;
            var storey = Object.FindObjectsByType<BakedBody>().Where(b => b.active).OrderByDescending(b => b.rb.mass).First();
            Assert.That(storey.elements.Count, Is.GreaterThan(house.boxesApart), "a part that collides as a few boxes");
            float low = LowestUnderTheMiddle(storey), scraps = storey.boxes.Take(storey.boxesUsed).Min(b => b.center.y - b.size.y * 0.5f);
            Debug.Log($"SHAPE scrap: {storey.boxesUsed} boxes, under the middle down to {low:0.00} m, elsewhere to {scraps:0.00} m");
            Assert.That(low, Is.InRange(UnderFloor - 0.1f, UnderFloor + 0.3f), "nothing under the floor but where the scraps are");
            Assert.That(scraps, Is.LessThan(UnderFloor - 0.3f), "and the scraps are felt themselves");
            yield return new ExitPlayMode();
        }
    }
}
