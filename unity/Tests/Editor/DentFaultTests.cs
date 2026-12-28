using System.Collections;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What dents and bends metal when there is little to go by: no mesh left, a mesh without normals, a blow too light, a look that is switched off.</summary>
    public class DentFaultTests : BakingTests
    {
        static BakedBuilding Posts(string name, Vector3 at)
        {
            var root = new GameObject(name);
            root.transform.position = at;
            for (int c = 0; c < 2; c++)
                TestScene.Part(root, "Post" + c, new Vector3(c * 3f, 1.5f, 0f), new Vector3(0.12f, 3f, 0.12f)).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset("Steel");
            return Bake(root);
        }

        static BakedBuilding Find(string name) => GameObject.Find(name).GetComponent<BakedBuilding>();

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ABlowOnWhatLostItsMeshLeavesNothing()
        {
            var tank = new GameObject("Tank").AddComponent<DentableObject>();
            var plate = TestScene.Cube("Plate", new Vector3(0f, 1f, 0f), Vector3.one);
            plate.transform.SetParent(tank.transform);
            yield return new EnterPlayMode();
            tank = GameObject.Find("Tank").GetComponent<DentableObject>();
            var struck = new Vector3(0f, 1f, -0.5f);
            Assert.That(tank.Dent(struck, Vector3.forward, 20000f));
            Object.DestroyImmediate(GameObject.Find("Plate"));
            Assert.That(tank.Dent(struck, Vector3.forward, 20000f), Is.False, "there is nothing left to dent");
            yield return new ExitPlayMode();
        }

        [Test]
        public void AMeshWithoutNormalsBendsToo()
        {
            var source = new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.up, Vector3.right },
                triangles = new[] { 0, 1, 2 },
            };
            var cut = new BentCut(source, Vector3.one, true);
            var made = cut.Make();
            cut.Into(made);
            Assert.That(cut.Faced, Has.Length.EqualTo(3));
            Assert.That(cut.Faced[0], Is.EqualTo(Vector3.back).Using(UnityEngine.TestTools.Utils.Vector3EqualityComparer.Instance));
            Object.DestroyImmediate(made);
            Object.DestroyImmediate(source);
        }

        [Test]
        public void WhatAPieceTakesAfterItCameLooseIsNeverMoreThanAllOfIt()
        {
            Assert.That(PieceDamage.Late(0f, 1f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(PieceDamage.Late(0.6f, 0.9f), Is.Zero);
            Assert.That(PieceDamage.Late(1.5f, 2f), Is.EqualTo(1f), "it had taken all it can before");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ALightBlowTakesNoPlaceAmongWhatIsBent()
        {
            TestScene.WithGround();
            Posts("Posts", Vector3.zero);
            yield return new EnterPlayMode();
            yield return TestScene.Frames(3);
            var posts = Find("Posts");
            var struck = new Vector3(0f, 1.5f, -0.06f);
            posts.bends.Struck(struck, Vector3.forward, 0.01f, 0.2f);
            Assert.That(posts.bends.All, Is.Empty);
            posts.bends.Struck(struck, Vector3.forward, 20000f, 0.2f);
            Assert.That(posts.bends.All, Is.Not.Empty);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator HotSteelStaysStraightWithDentsOff()
        {
            TestScene.WithGround();
            Posts("Bends", Vector3.zero);
            Posts("Stays", new Vector3(30f, 0f, 0f)).showDents = false;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            foreach (string name in new[] { "Bends", "Stays" }) Find(name).Heated(Find(name).transform.position + new Vector3(0f, 1.5f, 0f), 3f, 700f, 60f);
            yield return TestScene.Seconds(0.5f);
            Assert.That(Find("Bends").bends.All, Is.Not.Empty);
            Assert.That(Find("Stays").Hottest, Is.GreaterThan(HeatLimits.Cold), "it is hot as well");
            Assert.That(Find("Stays").bends.All, Is.Empty);
            yield return new ExitPlayMode();
        }
    }
}
