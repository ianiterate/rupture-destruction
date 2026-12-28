using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>How far up a tall part cracks when it lands on its foot (<see cref="BakedBuilding.landingCrackReach"/>).</summary>
    public class TallLandingTests : BakingTests
    {
        const int Storeys = 9;
        const float Storey = 3f, Legs = 3f, Reach = 6f;

        // A shaft of two by two bays on nine legs, 3 m off the ground.
        static void Shaft(string name, float x, float reach)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(x, 0f, 0f);
            void Box(string part, Vector3 centre, Vector3 size) => TestScene.Part(root, part, centre, size).AddComponent<BreakableElement>().cut = BreakableElement.CutMode.KeepWhole;
            for (int s = -1; s < Storeys; s++)
                for (int i = -1; i <= 1; i++)
                    for (int k = -1; k <= 1; k++)
                    {
                        float foot = s < 0 ? 0f : Legs + s * Storey, high = (s < 0 ? Legs : Storey) - 0.3f;
                        Box(s < 0 ? "Leg" : "Column", new Vector3(i * 3f, foot + high / 2f, k * 3f), new Vector3(0.5f, high, 0.5f));
                        if (i < 1 && k < 1) Box("Floor", new Vector3(i * 3f + 1.5f, foot + high + 0.15f, k * 3f + 1.5f), new Vector3(3f, 0.3f, 3f));
                    }
            Bake(root);
            var shaft = root.GetComponent<BakedBuilding>();
            shaft.landingCrackReach = reach;
            shaft.strain = false;
        }

        static BakedBuilding Named(string name) => GameObject.Find(name).GetComponent<BakedBuilding>();

        // The bodies that hold elements of the upper half, and how many each holds.
        static List<int> Above(string name)
        {
            var shaft = Named(name);
            float half = Legs + Storeys * Storey * 0.5f;
            return Object.FindObjectsByType<BakedBody>().Where(b => b.active && b.building == shaft)
                .Select(b => b.elements.Count(m => shaft.structure.elements[m].bounds.center.y > half)).Where(n => n > 0).OrderByDescending(n => n).ToList();
        }

        [UnityTest]
        public IEnumerator ATallPartCracksOnlyNearItsFootWhenAskedTo()
        {
            TestScene.WithGround();
            Shaft("Whole height", 0f, 0f);
            Shaft("Near the foot", 40f, Reach);
            string[] both = { "Whole height", "Near the foot" };
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 20; i++) yield return null;
            foreach (string name in both) Named(name).RemoveBox(Named(name).transform.TransformPoint(new Vector3(0f, Legs * 0.5f - 0.2f, 0f)), Quaternion.identity, new Vector3(4f, 1f, 4f));
            var most = new Dictionary<string, int> { [both[0]] = 0, [both[1]] = 0 };
            var pieces = new Dictionary<string, int>();
            for (int i = 0; i < 70; i++)
            {
                yield return null;
                foreach (string name in both)
                {
                    var now = Above(name);
                    most[name] = Mathf.Max(most[name], now.Count);
                    pieces[name] = Named(name).StandingPieces;
                }
            }
            foreach (string name in both) Debug.Log($"SHAPE {name}: the upper half in {most[name]} bodies, {pieces[name]} pieces still stand; now {string.Join(" ", Above(name))}");
            Assert.That(most[both[0]], Is.GreaterThan(1), "as it was: cracked over its whole height");
            Assert.That(most[both[1]], Is.EqualTo(1), "its upper half stays one part");
            yield return new ExitPlayMode();
        }
    }
}
