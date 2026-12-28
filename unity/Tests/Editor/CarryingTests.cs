using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A big part that comes to rest is weighed against what lies under it: a few loose pieces, or a few stumps, do not carry a house.</summary>
    public class CarryingTests : BakingTests
    {
        const float Cube = 2f, Foot = 1.2f;
        const int Wide = 6, Deep = 3, High = 2;

        // A solid block of cubes, 691 t, on eighteen feet.
        static void Block(float footWide)
        {
            TestScene.WithGround(100f, 100f);
            var root = new GameObject("Block");
            for (int x = 0; x < Wide; x++)
                for (int z = 0; z < Deep; z++)
                {
                    var at = new Vector3((x + 0.5f - Wide / 2f) * Cube, 0f, (z + 0.5f - Deep / 2f) * Cube);
                    TestScene.Part(root, $"Foot {x} {z}", at + Vector3.up * (Foot / 2f), new Vector3(footWide, Foot, footWide)).AddComponent<BreakableElement>().cut = BreakableElement.CutMode.KeepWhole;
                    for (int y = 0; y < High; y++) TestScene.Part(root, $"Cube {x} {y} {z}", at + Vector3.up * (Foot + (y + 0.5f) * Cube), Vector3.one * Cube);
                }
            Bake(root);
        }

        static bool IsCorner(string foot) => foot is "Foot 0 0" or "Foot 0 2" or "Foot 5 0" or "Foot 5 2";

        // The block comes off its feet, which go but for those named: these stand where they stood, or lie there loose.
        static IEnumerator ComeLoose(BakedBuilding building, System.Func<string, bool> stays, bool loose)
        {
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 30; i++) yield return null;
            var s = building.structure;
            for (int i = 0; i < building.links.a.Length; i++)
            {
                int a = building.pieces.elementOf[building.links.a[i]], b = building.pieces.elementOf[building.links.b[i]];
                if (a != b && IsFoot(s.elements[a]) != IsFoot(s.elements[b])) building.links.broken[i] = true;
            }
            if (loose) for (int g = 0; g < building.pieces.grounded.Length; g++) building.pieces.grounded[g] = false;
            foreach (var foot in s.elements.Where(IsFoot).Where(e => !stays(e.name)).ToArray()) building.Remove(building.transform.TransformPoint(foot.bounds.center), 0.1f);
        }

        static bool IsFoot(BakedElement e) => e.name.StartsWith("Foot", System.StringComparison.Ordinal);

        static BakedBody Biggest() => Object.FindObjectsByType<BakedBody>().Where(b => b.active).OrderByDescending(b => b.Mass).First();

        static float Underside()
        {
            var big = Biggest();
            return big.boxes.Take(big.boxesUsed).Min(b => b.bounds.min.y);
        }

        /// <summary>On four feet of eighteen, standing or loose, it does not stay; on fourteen that stand it does. With Rubble Carries 0 anything carries it.</summary>
        /// <param name="corners">Only the four at its corners are left.</param>
        /// <param name="loose">They lie loose.</param>
        /// <param name="carries">The setting.</param>
        [UnityTest]
        public IEnumerator AFewFeetDoNotCarryTheHouse([Values(true, false)] bool corners, [Values(false, true)] bool loose, [Values(10f, 0f)] float carries)
        {
            if (!corners && loose) yield break;   // (fourteen loose ones are light too)
            Block(loose ? Foot : 0.6f);   // (a loose one that is high for its width only falls over)
            yield return new EnterPlayMode();
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            Assert.That(building.rubbleCarries, Is.EqualTo(10f), "as it comes");
            building.rubbleCarries = carries;
            building.breakSpeed = 100f;   // (what it does where it lands is not what is looked at here)
            yield return ComeLoose(building, corners ? IsCorner : name => IsCorner(name) || !name.EndsWith('1') || name is "Foot 0 1" or "Foot 5 1", loose);
            int fell = -1;
            float height = 0f;
            for (int step = 0; step < 300; step++)
            {
                yield return new WaitForFixedUpdate();
                height = Underside();
                if (fell < 0 && height < Foot - 0.1f) fell = step;
            }
            Debug.Log($"SHAPE carrying, corners {corners}, loose {loose}, carries {carries}: underside at {height:0.00} m, fell at step {fell}, biggest {Biggest().Mass / 1000f:0} t, frozen {Biggest().frozen}");
            if (corners && carries > 0f)
            {
                Assert.That(height, Is.LessThan(0.5f), "it came down to the ground");
                Assert.That(fell, Is.InRange(0, 100), "within two seconds");
            }
            else Assert.That(height, Is.GreaterThan(Foot - 0.2f), "it stays where it is");
            yield return new ExitPlayMode();
        }
    }
}
