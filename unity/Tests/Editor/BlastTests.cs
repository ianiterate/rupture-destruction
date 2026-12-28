using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Explosions reach every kind of target through one interface.</summary>
    public class BlastTests
    {
        // A game's own breakable: it only records the blasts it is asked about.
        sealed class Recorder : IRuptureBlastTarget
        {
            public Bounds WorldBounds { get; set; }
            public readonly List<float> radii = new();

            public float Blasted(Vector3 point, float energy, float radius, List<Rigidbody> thrown)
            {
                radii.Add(radius);
                return 10f;
            }
        }

        [Test]
        public void AGamesOwnTargetIsAskedOnlyWhenTheBlastReachesIt()
        {
            var near = new Recorder { WorldBounds = new Bounds(new Vector3(1f, 0f, 0f), Vector3.one) };
            var far = new Recorder { WorldBounds = new Bounds(new Vector3(500f, 0f, 0f), Vector3.one) };
            RuptureBlast.Register(near);
            RuptureBlast.Register(far);
            RuptureBlast.Register(near);   // twice does nothing
            try
            {
                float freed = RuptureBlast.At(Vector3.zero, 2e6f);
                Assert.That(near.radii, Is.EqualTo(new[] { RuptureBlast.RadiusFor(2e6f) }));
                Assert.That(far.radii, Is.Empty);
                Assert.That(freed, Is.EqualTo(10f));
            }
            finally
            {
                RuptureBlast.Unregister(near);
                RuptureBlast.Unregister(far);
            }
            RuptureBlast.At(Vector3.zero, 2e6f);
            Assert.That(near.radii.Count, Is.EqualTo(1), "an unregistered target is not asked again");
        }

        [UnityTest]
        public IEnumerator ABlastBreaksAnObjectInReachButNotOneBeyondIt()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var close = GameObject.CreatePrimitive(PrimitiveType.Cube).AddComponent<BreakableObject>();
            close.transform.position = new Vector3(1.5f, 0f, 0f);
            close.cutAhead = false;
            close.holdTogether = false;
            var away = GameObject.CreatePrimitive(PrimitiveType.Cube).AddComponent<BreakableObject>();
            away.transform.position = new Vector3(40f, 0f, 0f);
            away.cutAhead = false;
            yield return null;
            float freed = RuptureBlast.At(Vector3.zero, 2e7f);
            Assert.That(close.IsBroken, "the cube beside the blast breaks");
            Assert.That(away.IsBroken, Is.False, "the cube 40 m off does not");
            Assert.That(freed, Is.EqualTo(close.Mass).Within(1e-3f));
            yield return new ExitPlayMode();
        }
    }
}
