using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>The scene's manager: one counts at a time, and what it changes of the project is put back.</summary>
    public class ManagerTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator OfTwoOneCountsAndTheOtherTakesOver()
        {
            TestScene.WithGround();
            yield return new EnterPlayMode();
            float project = Time.maximumDeltaTime;
            static RuptureManager Make(string name, int steps)
            {
                var made = new GameObject(name).AddComponent<RuptureManager>();
                made.maxStepsPerFrame = steps;
                return made;
            }
            var first = Make("First", 2);
            var second = Make("Second", 3);
            yield return TestScene.Frames(2);
            Assert.That(RuptureManager.Instance, Is.SameAs(first));
            Assert.That(Time.maximumDeltaTime, Is.EqualTo(Time.fixedDeltaTime * 2f).Within(1e-3f));
            Object.Destroy(first.gameObject);
            yield return TestScene.Frames(2);
            Assert.That(RuptureManager.Instance, Is.SameAs(second));
            Assert.That(Time.maximumDeltaTime, Is.EqualTo(Time.fixedDeltaTime * 3f).Within(1e-3f));
            Object.Destroy(second.gameObject);
            yield return TestScene.Frames(2);
            Assert.That(Time.maximumDeltaTime, Is.EqualTo(project), "the project's own setting is back");
            yield return new ExitPlayMode();
        }
    }
}
