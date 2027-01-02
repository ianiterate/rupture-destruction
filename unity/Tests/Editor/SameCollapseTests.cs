using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Walls in layers, struck all at once: hundreds of tiles and bricks that slide over each other, so that the least difference in what was there before them shows.</summary>
    public class SameCollapseTests
    {
        // Each level gets ready at a pace of its own. The pieces that wait are in the physics already, which keeps what it holds in the order it came: that may not hang on the frames.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator WallsInLayersComeDownTheSameHoweverTheyGotReady([Values(true, false)] bool standBy)
        {
            const int Steps = 150;
            const float Same = 0.001f;      // m
            List<List<(string name, Vector3 at)>> first = null;
            var paces = new[] { 0.5f, 0.1f, 2f, 0.5f, 0.3f, 8f };
            for (int round = 0; round < paces.Length; round++)
            {
                TestScene.Empty();
                yield return new EnterPlayMode();
                float step = Time.fixedDeltaTime;
                TestScene.Cube("Ground", Vector3.down * 0.5f, new Vector3(100f, 1f, 100f));
                var manager = new GameObject("Manager").AddComponent<RuptureManager>();
                manager.readyForFirstBlow = standBy;
                manager.piecesAheadTime = paces[round];
                var walls = new List<BreakableLayers>();
                for (int i = 0; i < 4; i++) walls.Add(Wall(new Vector3(i % 2 * 6f, 1.5f, i / 2 * 6f)));
                var parts = walls.SelectMany(wall => wall.Parts).ToList();

                // (Until nothing more is made: there is no room for the pieces of all.)
                int still = 0, before = -1, frame = 0;
                for (float since = Time.realtimeSinceStartup; (still < 200 || !parts.TrueForAll(part => part.IsReady)) && Time.realtimeSinceStartup - since < 60f;)
                {
                    Time.captureDeltaTime = step * (0.3f + (frame++ % 3 * round * 0.4f));
                    yield return null;
                    int now = parts.Sum(part => part.Ahead.Count);
                    still = now == before ? still + 1 : 0;
                    before = now;
                }

                Assert.That(parts.Count(part => part.PiecesWait), Is.InRange(1, parts.Count - 1), "some wait, and some have theirs made in the blow");
                // From here on a step in every frame, halfway through it.
                Time.captureDeltaTime = step + (step * 0.5f) - (Time.time - Time.fixedTime);
                yield return null;
                Time.captureDeltaTime = step;
                yield return null;
                foreach (var part in parts) part.Strike(part.GetComponent<Renderer>().bounds.center, new Vector3(0f, 0f, 6f), part.BreakEnergy * 0.3f);
                var told = new List<List<(string name, Vector3 at)>>();
                for (int i = 0; i < Steps; i++)
                {
                    yield return null;
                    told.Add(parts.SelectMany((part, k) => part.Pieces.Where(piece => piece).Select(piece => ($"{k} {piece.name}", piece.position))).ToList());
                }

                Time.captureDeltaTime = 0f;
                Assert.That(told[^1].Count, Is.GreaterThan(400), "much came down");
                first ??= told;
                for (int i = 0; i < Steps; i++)
                {
                    Assert.That(told[i].Select(one => one.name), Is.EqualTo(first[i].Select(one => one.name)), $"round {round}, step {i}: the same came loose");
                    for (int k = 0; k < told[i].Count; k++) Assert.That(Vector3.Distance(told[i][k].at, first[i][k].at), Is.LessThan(Same), $"round {round}, step {i}: {told[i][k].name} is where it was in the first");
                }

                yield return new ExitPlayMode();
            }
        }

        // The same for objects that burst, whose pieces wait as sleeping bodies. Some stand close enough for their rubble to meet.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator WhatBurstsComesDownTheSameHoweverItGotReady([Values(true, false)] bool readyToBurst)
        {
            const int Steps = 150;
            const float Same = 0.001f;      // m
            List<List<Vector3>> first = null;
            var paces = new[] { 0.5f, 0.1f, 2f, 0.5f, 0.3f, 8f };
            for (int round = 0; round < paces.Length; round++)
            {
                TestScene.Empty();
                yield return new EnterPlayMode();
                float step = Time.fixedDeltaTime;
                TestScene.Cube("Ground", Vector3.down * 0.5f, new Vector3(100f, 1f, 100f));
                var manager = new GameObject("Manager").AddComponent<RuptureManager>();
                manager.readyToBurst = readyToBurst;
                manager.piecesAheadTime = paces[round];
                var walls = new List<BreakableObject>();
                for (int i = 0; i < 5; i++) walls.Add(Bursting(new Vector3(i % 3 * 3.2f, 1.5f, i / 3 * 1.5f)));
                int frame = 0;
                for (float since = Time.realtimeSinceStartup; !walls.TrueForAll(wall => wall.PiecesWait) && Time.realtimeSinceStartup - since < 60f;)
                {
                    Time.captureDeltaTime = step * (0.3f + (frame++ % 3 * round * 0.4f));
                    yield return null;
                }

                Assert.That(walls.TrueForAll(wall => wall.PiecesWait), "all wait");
                // (A while longer in some: what waits may not stir.)
                for (int i = 0; i < 5 + (round * 7); i++) yield return null;
                Time.captureDeltaTime = step + (step * 0.5f) - (Time.time - Time.fixedTime);
                yield return null;
                Time.captureDeltaTime = step;
                yield return null;
                foreach (var wall in walls) wall.Strike(wall.transform.position, new Vector3(1f, 0f, 6f), wall.BreakEnergy * 2f);
                var told = new List<List<Vector3>>();
                for (int i = 0; i < Steps; i++)
                {
                    yield return null;
                    told.Add(walls.SelectMany(wall => wall.Pieces.Select(piece => piece.position)).ToList());
                }

                Time.captureDeltaTime = 0f;
                Assert.That(told[^1].Count, Is.GreaterThan(400), "all burst");
                first ??= told;
                for (int i = 0; i < Steps; i++)
                    for (int k = 0; k < told[i].Count; k++) Assert.That(Vector3.Distance(told[i][k], first[i][k]), Is.LessThan(Same), $"round {round}, step {i}: piece {k} is where it was in the first");
                yield return new ExitPlayMode();
            }
        }

        static BreakableObject Bursting(Vector3 at)
        {
            var go = TestScene.Cube("Wall", at, new Vector3(3f, 3f, 0.25f));
            go.SetActive(false);
            var wall = go.AddComponent<BreakableObject>();
            wall.holdTogether = false;
            wall.pieces = 100;
            wall.seed = 7;
            go.SetActive(true);
            return wall;
        }

        static BreakableLayers Wall(Vector3 at)
        {
            var go = TestScene.Cube("Wall", at, new Vector3(4f, 3f, 0.25f));
            go.SetActive(false);
            var wall = go.AddComponent<BreakableLayers>();
            wall.layers[^1].material = Rupture.Editor.BreakableBuildingBaker.Preset("Brick");
            go.SetActive(true);
            return wall;
        }
    }
}
