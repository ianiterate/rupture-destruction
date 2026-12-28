using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>What a beam's sweep passes through and what it misses.</summary>
    public class SliceBeamTests
    {
        static Fan Sweep(float from, float to) => new(Vector3.zero,
            Quaternion.Euler(0, from, 0) * Vector3.forward, Quaternion.Euler(0, to, 0) * Vector3.forward, 50f, 0.05f);
        static Bounds Box(float x, float y, float z) => new(new Vector3(x, y, z), Vector3.one);

        [Test]
        public void ASweepCutsAllItPassesOverAndNothingElse()
        {
            var fan = Sweep(-20f, 20f);
            Assert.IsTrue(fan.Touches(Box(0, 0, 30)), "between the two directions");
            Assert.IsTrue(fan.Touches(Box(0, 0.5f, 49)), "at its far end, by its lower half");
            Assert.IsTrue(fan.Touches(Box(10.9f, 0, 30)), "on the edge of the sweep");
            Assert.IsFalse(fan.Touches(Box(0, 0.7f, 30)), "above the plane");
            Assert.IsFalse(fan.Touches(Box(14, 0, 30)), "beside the sweep");
            Assert.IsFalse(fan.Touches(Box(0, 0, 52)), "past its reach");
            Assert.IsFalse(fan.Touches(Box(0, 0, -5)), "behind it");
        }

        [Test]
        public void AStillBeamCutsAlongItself()
        {
            var fan = Sweep(0f, 0f);
            Assert.IsTrue(fan.Touches(Box(0, 0, 30)));
            Assert.IsTrue(fan.Touches(Box(0.5f, 0.5f, 10)));
            Assert.IsFalse(fan.Touches(Box(1, 0, 30)));
            Assert.IsFalse(fan.Touches(Box(0, 1, 30)));
        }

        [Test]
        public void ABeamThatHardlyMovesCutsNoMoreThanAStillOne()
        {
            foreach (float moved in new[] { 1e-7f, 1e-6f, 3e-6f, 8e-6f, 2e-5f, 9e-5f, 2e-4f })   // radians
            {
                var a = Quaternion.Euler(-8f, 20f, 0f) * Vector3.forward;
                var fan = new Fan(Vector3.zero, a, (a + Vector3.up * moved).normalized, 150f, 0.05f);
                Assert.IsTrue(fan.Touches(new Bounds(a * 40f, Vector3.one)), $"on the beam, moved {moved}");
                Assert.IsFalse(fan.Touches(new Bounds(a * 40f + Vector3.right * 5f, Vector3.one)), $"beside it, moved {moved}");
                Assert.IsFalse(fan.Touches(new Bounds(a * 40f + Vector3.up * 5f, Vector3.one)), $"over it, moved {moved}");
            }
        }
    }
}
