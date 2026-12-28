using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>One push goes on through a whole row of houses, every time, whatever a few millimetres at the start do; a far heavier one stops it.</summary>
    public class RowOfHousesTests : BakingTests
    {
        const float Side = 5f, Column = 0.6f, Floor = 0.3f, Apart = 11.5f;
        const int Rounds = 12, Storeys = 5;

        [TearDown]
        public void LeaveTheLimitToTheManager() => BakedBuilding.MaxBodies = -1;

        static void Stage()
        {
            TestScene.WithGround(600f, 1400f);
            new GameObject("World").AddComponent<RuptureWorld>();
        }

        // Five storeys of four walls and a floor on eight columns, three on every side.
        static GameObject House(string name, float ground, float storey, float walls, float deep = Side)
        {
            var root = new GameObject(name);
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    if (i != 0 || j != 0) TestScene.Part(root, $"Column {i} {j}", new Vector3(i * (deep - Column) * 0.5f, ground * 0.5f, j * (Side - Column) * 0.5f), new Vector3(Column, ground, Column));
            for (int s = 0; s <= Storeys; s++)
            {
                float y = ground + s * storey;
                TestScene.Part(root, $"Floor {s}", new Vector3(0f, y + Floor * 0.5f, 0f), new Vector3(deep, Floor, Side));
                if (s == Storeys) break;
                float high = storey - Floor, middle = y + Floor + high * 0.5f;
                for (int d = -1; d <= 1; d += 2)
                {
                    TestScene.Part(root, $"Wall {s} x{d}", new Vector3(d * (deep - walls) * 0.5f, middle, 0f), new Vector3(walls, high, Side));
                    TestScene.Part(root, $"Wall {s} z{d}", new Vector3(0f, middle, d * (Side - walls) * 0.5f), new Vector3(deep - 2f * walls, high, walls));
                }
            }
            var player = Bake(root);
            player.strain = true; player.safety = 2.5f; player.tippingMargin = 0.4f;
            player.giveWayTime = 0.4f; player.breakSpeed = 5f; player.crushAbove = 3f;
            return root;
        }

        // The same row again and again, side by side, with the first house 1 to 5 mm out of place.
        static void Rows(params (GameObject house, float x)[] row)
        {
            for (int r = 0; r < Rounds; r++)
                for (int h = 0; h < row.Length; h++)
                {
                    var go = r == 0 ? row[h].house : Object.Instantiate(row[h].house);
                    float off = h == 0 ? (1f + 4f * r / (Rounds - 1f)) * 0.001f * (r % 2 == 0 ? 1f : -1f) : 0f;
                    go.name = $"Round {r} house {h}";
                    go.transform.position = new Vector3(row[h].x + off, 0f, r * 45f);
                }
        }

        static BakedBuilding[][] Find(int houses) => Enumerable.Range(0, Rounds)
            .Select(r => Enumerable.Range(0, houses).Select(h => BakedBuilding.All.First(b => b.name == $"Round {r} house {h}")).ToArray()).ToArray();

        // Takes away the three columns on the right of the first house of every row.
        static IEnumerator Fell(BakedBuilding[][] rows, float seconds)
        {
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 60; i++) yield return null;
            foreach (var row in rows)
                foreach (var e in row[0].structure.elements.Where(e => e.name.StartsWith("Column 1 ", System.StringComparison.Ordinal)).ToArray())
                    row[0].Remove(row[0].transform.TransformPoint(e.bounds.center), 1.6f);
            for (int step = 0; step < seconds * 50f; step++) yield return null;
        }

        static string Standing(BakedBuilding[][] rows) => string.Join(" | ", rows.Select(row => string.Join(" ", row.Select(b => b.StandingShare.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)))));

        [UnityTest, Timeout(600000)]
        public IEnumerator OnePushFellsTheWholeRowEveryTime([Values(false, true)] bool heavierSecond)
        {
            Stage();
            if (heavierSecond) Rows((House("A", 3f, 2.6f, 0.35f), 0f), (House("B", 3f, 3.2f, 0.45f), Apart), (House("C", 3.2f, 2.6f, 0.35f), 2f * Apart), (House("D", 3f, 3.2f, 0.45f), 3f * Apart));
            else Rows((House("A", 3f, 3f, 0.35f), 0f), (House("B", 3f, 2.7f, 0.3f), Apart), (House("C", 3.4f, 3.2f, 0.4f), 2f * Apart), (House("D", 3f, 3f, 0.35f), 3f * Apart));
            yield return new EnterPlayMode();
            var rows = Find(4);
            BakedBuilding.MaxBodies = 100000;
            foreach (var b in rows[0]) Assert.That(b.structure.totalMass, Is.InRange(280000f, 450000f), b.name);
            yield return Fell(rows, 14f);
            Assert.That(rows.Count(row => row.All(b => b.StandingShare < 0.5f)), Is.EqualTo(Rounds), "rounds in which all four came down: " + Standing(rows));
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AThirdHouseTwiceAsDeepAndHeavyStopsItEveryTime()
        {
            Stage();
            Rows((House("A", 3f, 3f, 0.35f), 0f), (House("B", 3f, 2.7f, 0.3f), Apart), (House("C", 3f, 3f, 0.6f, 2f * Side), 2f * Apart + Side * 0.5f), (House("D", 3f, 3f, 0.35f), 3f * Apart + Side));
            yield return new EnterPlayMode();
            var rows = Find(4);
            BakedBuilding.MaxBodies = 100000;
            Assert.That(rows[0][2].structure.totalMass, Is.GreaterThan(1.9f * rows[0][0].structure.totalMass), "twice as heavy");
            yield return Fell(rows, 14f);
            Assert.That(rows.Count(row => row[1].StandingShare < 0.5f), Is.EqualTo(Rounds), "rounds in which the second came down: " + Standing(rows));
            Assert.That(rows.Count(row => row[2].StandingShare > 0.95f && row[3].StandingShare > 0.999f), Is.EqualTo(Rounds), "rounds in which the third stopped it: " + Standing(rows));
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WhatStandsOnTheSecondOfAPairComesDownInNearlyTheSamePlaceEveryTime()
        {
            Stage();
            Rows((House("A", 3f, 3f, 0.35f), 0f), (House("B", 3f, 2.7f, 0.3f), Apart));
            for (int r = 0; r < Rounds; r++)
            {
                var chest = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chest.name = $"Chest {r}";
                chest.transform.position = new Vector3(Apart, 17.35f, r * 45f);
                var rb = chest.AddComponent<Rigidbody>();
                rb.mass = 300f; rb.angularDamping = 2f;
            }
            yield return new EnterPlayMode();
            var rows = Find(2);
            BakedBuilding.MaxBodies = 100000;
            var fall = Fell(rows, 14f);
            var touched = new Vector3[Rounds];
            while (fall.MoveNext())
            {
                yield return fall.Current;
                for (int r = 0; r < Rounds; r++)
                {
                    var at = GameObject.Find($"Chest {r}").transform.position;
                    if (touched[r] == Vector3.zero && at.y < 1.2f) touched[r] = at - new Vector3(Apart, 0f, r * 45f);
                }
            }
            Assert.That(rows.Count(row => row[1].StandingShare < 0.5f), Is.EqualTo(Rounds), Standing(rows));
            Assert.That(touched, Has.None.EqualTo(Vector3.zero), "every chest came down");
            // (Before a push went on through a row they came down 18.7 to 19.9 m further on.)
            Assert.That(touched.Min(p => p.x), Is.GreaterThan(18.5f));
            Assert.That(touched.Max(p => p.x), Is.LessThan(21.5f));
            Assert.That(touched.Max(p => p.x) - touched.Min(p => p.x), Is.LessThan(2f), "within a metre of their middle");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AHouseThatLeansOnAStrongOneGoesOnPushingIt()
        {
            Stage();
            House("Leans", 3f, 3f, 0.35f);
            House("Strong", 3f, 3f, 0.6f, 2f * Side).transform.position = Vector3.right * (Apart + Side * 0.5f);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 60; i++) yield return null;
            var first = BakedBuilding.All.First(b => b.name == "Leans"); var second = BakedBuilding.All.First(b => b.name == "Strong");
            Vector3 far = second.transform.TransformPoint(second.structure.elements.First(e => e.name == "Column 1 0").bounds.center);
            float before = second.StrainAt(far);
            foreach (var e in first.structure.elements.Where(e => e.name.StartsWith("Column 1 ", System.StringComparison.Ordinal)).ToArray()) first.Remove(first.transform.TransformPoint(e.bounds.center), 1.6f);
            int joints = first.links.broken.Count(b => !b), left = joints, most = 0;
            int struck = -1, whole = 0, letGo = -1; float leans = float.MaxValue;
            for (int step = 0; step < 900 && letGo < 0; step++)
            {
                yield return null;
                int now = first.links.broken.Count(b => !b);
                if (struck >= 0) most = Mathf.Max(most, left - now);
                left = now;
                float carries = second.StrainAt(far) / before;
                if (struck < 0)
                {
                    if (carries > 1.1f) struck = step;
                    continue;
                }
                float biggest = Object.FindObjectsByType<BakedBody>().Where(x => x.active && x.building == first).Select(x => x.Mass).DefaultIfEmpty(0f).Max();
                if (biggest < 200000f) letGo = step;
                else if (step - struck > 10) { whole++; leans = Mathf.Min(leans, carries); }
            }
            Assert.That(struck, Is.GreaterThan(0), "it fell against the strong one");
            Assert.That(whole, Is.GreaterThan(75), "it goes on leaning after the blow is over, for a second and a half at least");
            Assert.That(leans, Is.GreaterThan(1.08f), "and all that time the far columns carry more than their own share");
            Assert.That(letGo, Is.GreaterThan(0), "then, with nothing giving way, it comes down: nothing is left propped");
            Assert.That(most, Is.LessThan(joints / 3), "in parts: never more than a third of its joints in one step");
            Assert.That(second.StandingShare, Is.GreaterThan(0.99f), "the strong one stands");
            yield return new ExitPlayMode();
        }
    }
}
