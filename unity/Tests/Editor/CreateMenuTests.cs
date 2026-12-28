using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>What GameObject > Rupture makes works at once, stands under what was clicked and goes with one undo.</summary>
    public class CreateMenuTests
    {
        [TestCase("Projectile", typeof(RuptureProjectile))]
        [TestCase("Manager", typeof(RuptureManager))]
        [TestCase("Cutter", typeof(RuptureCutter))]
        [TestCase("Bomb", typeof(RuptureBomb))]
        [TestCase("Heater", typeof(RuptureHeater))]
        [TestCase("Marks", typeof(RuptureMarks))]
        public void AnEntryMakesItsComponent(string entry, System.Type kind)
        {
            TestScene.Empty();
            Assert.That(EditorApplication.ExecuteMenuItem("GameObject/Rupture/" + entry), Is.True);
            var made = Selection.activeGameObject;
            Assert.That(made.GetComponent(kind), Is.Not.Null);
            Undo.PerformUndo();
            Assert.That(Object.FindAnyObjectByType(kind), Is.Null, "one undo takes it away");
        }

        [Test]
        public void AProjectileIsASolidBallHeavyEnoughForAWall()
        {
            TestScene.Empty();
            EditorApplication.ExecuteMenuItem("GameObject/Rupture/Projectile");
            var ball = Selection.activeGameObject;
            Assert.That(Colliders.IsSolid(ball.GetComponent<Collider>()), Is.True);
            Assert.That(ball.GetComponent<Rigidbody>().mass, Is.GreaterThanOrEqualTo(500f));
        }
    }
}
