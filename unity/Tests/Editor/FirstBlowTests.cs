using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>
    /// The frame in which something that stands gets its first blow: its pieces were put up before, so that there is nothing left to make,
    /// and nothing to read back or to work out either. Counted and not timed, so that it says the same on every computer.
    /// </summary>
    public class FirstBlowTests
    {
        const int Pieces = 60, Many = 600;

        static BreakableObject Wall(Vector3 at, int pieces = Pieces)
        {
            var go = TestScene.Cube("Wall", at, new Vector3(4f, 3f, 0.25f));
            go.SetActive(false);
            var wall = go.AddComponent<BreakableObject>();
            wall.pieces = pieces;
            go.SetActive(true);
            return wall;
        }

        // (As long as it takes, and a little longer: what is not ready by then never will be.)
        static IEnumerator Stood(BreakableObject wall)
        {
            for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 30f && !(wall.IsReady && wall.Ahead.Count >= wall.Cutting.arrays.Count);) yield return null;
            Assert.That(wall.IsReady, "it is cut");
            for (int i = 0; i < 5; i++) yield return null;
        }

        static HashSet<MeshCollider> Solid() => new(Object.FindObjectsByType<MeshCollider>().Where(c => c.enabled && c.gameObject.activeInHierarchy));

        [UnityTest]
        public IEnumerator TheFirstBlowPutsNoPieceUp([Values(Pieces, Many)] int pieces)
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var wall = Wall(Vector3.up * 1.5f, pieces);
            yield return Stood(wall);
            var before = Solid();
            Assert.That(wall.Strike(wall.transform.position, Vector3.forward * 5f, wall.BreakEnergy * 0.1f), "it breaks");
            var added = Solid();
            added.ExceptWith(before);
            Assert.That(added.Count, Is.Zero, $"of its {wall.Held.objects.Length} pieces so many were put up in the frame of the first blow");
            Assert.That(wall.Pieces.Count, Is.GreaterThan(0));
            yield return new ExitPlayMode();
        }

        // Several walls hit by the same blow, a lorry or a blast: each of them was ready, as far as there was room. What did not fit breaks the same.
        [UnityTest]
        public IEnumerator WallsStruckInOneFrameAreAllReady([Values(true, false)] bool roomForAll)
        {
            const int Walls = 4, Ready = 2;
            TestScene.Empty();
            yield return new EnterPlayMode();
            var manager = new GameObject("Manager").AddComponent<RuptureManager>();
            var walls = new List<BreakableObject>();
            for (int i = 0; i < Walls; i++) walls.Add(Wall(new Vector3(i * 6f, 1.5f, 0f), 200));
            foreach (var wall in walls) while (!wall.IsReady) yield return null;
            int each = walls.Max(w => w.Cutting.arrays.Count), fit = roomForAll ? Walls : Ready;
            manager.piecesAhead = 0;
            foreach (var wall in walls) wall.Ahead.Drop();
            manager.piecesAhead = (each * fit) + (roomForAll ? 0 : each / 2);
            for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 30f && walls.Count(w => w.PiecesWait) < fit;) yield return null;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(walls.Count(w => w.PiecesWait), Is.EqualTo(fit), "so many are ready");
            var ready = walls.Where(w => w.PiecesWait).ToList();
            var before = Solid();
            foreach (var wall in walls) Assert.That(wall.Strike(wall.transform.position, Vector3.forward * 5f, wall.BreakEnergy * 0.1f), "it breaks");
            var added = Solid();
            added.ExceptWith(before);
            Assert.That(added.Count, Is.EqualTo(walls.Except(ready).Sum(w => w.Held.objects.Length)), "only those without room had their pieces put up in that frame");
            Assert.That(walls.All(w => w.Pieces.Count > 0));
            Assert.That(ReadyPieces.Waiting, Is.Zero, "and there is room again");
            yield return new ExitPlayMode();
        }

        // What stands by is in the physics, where the order of coming in counts: it is that of the objects, however long a frame works on it and whichever is cut first.
        [UnityTest]
        public IEnumerator PiecesAreMadeOneObjectAfterAnother()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            new GameObject("Manager").AddComponent<RuptureManager>().piecesAheadTime = 0.05f;
            // (The first takes longest to cut.)
            var walls = new List<BreakableObject> { Wall(Vector3.up * 1.5f, Many), Wall(new Vector3(6f, 1.5f, 0f), 200), Wall(new Vector3(12f, 1.5f, 0f), Pieces) };
            for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 60f && !walls.TrueForAll(w => w.PiecesWait);)
            {
                for (int i = 1; i < walls.Count; i++) if (walls[i].Ahead.Count > 0) Assert.That(walls[i - 1].PiecesWait, $"wall {i} had to wait for the one before it");
                yield return null;
            }

            Assert.That(walls.TrueForAll(w => w.PiecesWait), "and all had their turn");
            yield return new ExitPlayMode();
        }

        // A level never starts twice alike: a frame has more time for the pieces or less, and the physics takes no step in one frame and five in the
        // next. The same blows still bring the same collapse, whether the pieces stood by in the physics or not.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TheSameBlowsBringTheSameCollapse([Values(true, false)] bool standBy)
        {
            const int Walls = 4, Steps = 120, Ready = 3;
            const float Same = 0.001f;      // m. (Nearly always it is the last bit; now and then the physics engine has one brick a thousandth of a millimetre aside.)
            var starts = new[] { (time: 0.5f, frames: new[] { 1f }), (time: 0.05f, frames: new[] { 0.3f, 2.6f, 0.2f, 1.1f }), (time: 5f, frames: new[] { 4.7f }), (time: 0.2f, frames: new[] { 0.15f, 5.2f, 0.4f }) };
            List<(string name, Vector3 position)> first = null;
            for (int round = 0; round < starts.Length; round++)
            {
                var (time, frames) = starts[round];
                TestScene.Empty();
                yield return new EnterPlayMode();
                float step = Time.fixedDeltaTime;
                TestScene.Cube("Ground", Vector3.down * 0.5f, new Vector3(100f, 1f, 100f));
                var manager = new GameObject("Manager").AddComponent<RuptureManager>();
                manager.piecesAheadTime = time;
                manager.readyForFirstBlow = standBy;
                // (Each is cut in a time of its own, and there is no room for the last: its pieces are made in the blow.)
                var walls = new List<BreakableObject>();
                for (int i = 0; i < Walls; i++)
                {
                    // (Concrete and brick by turns: brick falls by a rule of its own.)
                    bool brick = i % 2 == 1;
                    var wall = Wall(new Vector3(i * 4.5f, 1.5f, 0f), Many - (i * 100));
                    wall.material = Rupture.Editor.BreakableBuildingBaker.Preset(brick ? "Brick" : "Concrete");
                    wall.looseBricksFall = brick;
                    walls.Add(wall);
                }

                manager.piecesAhead = 0;
                while (!walls.TrueForAll(w => w.IsReady)) yield return null;
                manager.piecesAhead = walls.Take(Ready).Sum(w => w.Cutting.arrays.Count) + 10;
                int frame = 0;
                for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 60f && walls.Count(w => w.PiecesWait) < Ready;)
                {
                    Time.captureDeltaTime = frames[frame++ % frames.Length] * step;
                    yield return null;
                }

                Assert.That(walls.Count(w => w.PiecesWait), Is.EqualTo(Ready), "so many were ready");
                // From here on a step in every frame, halfway through it: what differs comes from before.
                Time.captureDeltaTime = step + (step * 0.5f) - (Time.time - Time.fixedTime);
                yield return null;
                Time.captureDeltaTime = step;
                yield return null;
                float began = Time.fixedTime;
                foreach (var wall in walls) wall.Strike(wall.transform.position, Vector3.forward * 8f, wall.BreakEnergy * 0.3f);
                for (int i = 0; i < Steps; i++) yield return null;
                Assert.That(Time.fixedTime - began, Is.EqualTo(Steps * step).Within(step * 0.5f), "every round had as many steps");
                Time.captureDeltaTime = 0f;
                Assert.That(walls.Sum(w => w.Pieces.Count), Is.GreaterThan(Walls * 10), "much came down");
                var ends = walls.SelectMany((w, k) => w.Pieces.Where(p => p).Select(p => (name: $"wall {k} {p.name}", p.position))).ToList();
                first ??= ends;
                Assert.That(ends.Select(e => e.name), Is.EqualTo(first.Select(e => e.name)), $"round {round}: the same pieces came loose ({frame} frames to get ready)");
                for (int i = 0; i < ends.Count; i++) Assert.That(Vector3.Distance(ends[i].position, first[i].position), Is.LessThan(Same), $"round {round}: {ends[i].name} ends where it did in the first");
                yield return new ExitPlayMode();
            }
        }

        // The cracks round the hole need the shapes of all pieces, and to read those back takes longer than the blow itself.
        [UnityTest]
        public IEnumerator TheFirstBlowDoesNotReadAllPiecesForItsCracks()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var wall = Wall(Vector3.up * 1.5f, Many);
            yield return Stood(wall);
            wall.Strike(wall.transform.position, Vector3.forward * 5f, wall.BreakEnergy * 0.1f);
            wall.Cracks.Draw();
            Assert.That(wall.Cracks.Read, Is.InRange(1, wall.Held.objects.Length * 3 / 4), $"of {wall.Held.objects.Length} pieces so many were read in the frame of the first blow");
            for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 10f && wall.Cracks.Open == 0;) yield return null;
            Assert.That(wall.Cracks.Open, Is.GreaterThan(0), "and the cracks come a moment later");
            yield return new ExitPlayMode();
        }

        // Where rubble meets a wall there are hundreds of blows in a step that free nothing. They are told from the others without weighing every piece.
        [UnityTest]
        public IEnumerator ABlowThatFreesNothingIsKnownAsOneAndNoOther()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            foreach (bool brick in new[] { false, true })
            {
                var wall = Wall(Vector3.up * 1.5f, 200);
                wall.material = Rupture.Editor.BreakableBuildingBaker.Preset(brick ? "Brick" : "Concrete");
                wall.looseBricksFall = brick;
                yield return Stood(wall);
                wall.Strike(wall.transform.position, Vector3.forward * 5f, wall.BreakEnergy * 0.05f);
                var random = new System.Random(7);
                float Any(float least, float most) => Mathf.Lerp(least, most, (float)random.NextDouble());
                int none = 0, known = 0, some = 0;
                float piece = wall.BreakEnergy / wall.Cutting.arrays.Count;
                for (int i = 0; i < 2000; i++)
                {
                    var at = new Vector3(Any(-2.3f, 2.3f), Any(0f, 3.3f), Any(-0.6f, 0.6f));
                    float energy = piece * Mathf.Pow(10f, Any(-3f, 1.5f));
                    bool frees = wall.Costs.Weighed(at, energy).Count > 0, may = wall.Costs.MayFree(at, energy);
                    Assert.That(may || !frees, $"{energy} J at {at} frees something");
                    Assert.That(wall.Costs.FreedBy(at, energy).Count > 0, Is.EqualTo(frees));
                    if (frees) some++;
                    else { none++; if (!may) known++; }
                }

                Assert.That(some, Is.GreaterThan(100));
                Assert.That(known, Is.GreaterThan(none / 2), $"of {none} that free nothing");
                Object.DestroyImmediate(wall.gameObject);
                yield return null;
            }

            yield return new ExitPlayMode();
        }

        // Everything that can be seen of a wall that was struck.
        static List<string> Told(BreakableObject wall)
        {
            var told = new List<string>();
            foreach (var (piece, i) in wall.Held.objects.Select((piece, i) => (piece, i)))
            {
                var body = piece.GetComponentInParent<Rigidbody>();
                told.Add($"{piece.name} {wall.Held.Holds(i)} {wall.Held.Stands(i)} {piece.transform.position - wall.transform.position:F3} {piece.transform.lossyScale:F3} {piece.activeInHierarchy} {piece.layer} "
                    + $"{piece.GetComponent<MeshRenderer>().enabled} {piece.GetComponent<MeshCollider>().enabled} {(body ? $"{body.mass:F3} {body.linearVelocity:F3}" : "stands")} {(piece.transform.parent ? piece.transform.parent.name : "none")} {piece.GetComponents<RupturePiece>().Length}");
            }

            return told;
        }

        static List<Collider> Near(Vector3 at, float reach)
        {
            var met = new Collider[4000];
            return met.Take(Physics.OverlapSphereNonAlloc(at, reach, met)).ToList();
        }

        enum Waiting { None, SwitchedOff, StandingBy, Half }

        [UnityTest]
        public IEnumerator ItBreaksTheSameHoweverFarItsPiecesAre()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var manager = new GameObject("Manager").AddComponent<RuptureManager>();
            yield return null;
            List<string> first = null;
            foreach (Waiting how in System.Enum.GetValues(typeof(Waiting)))
            {
                manager.piecesAhead = how == Waiting.None ? 0 : 3000;
                manager.readyForFirstBlow = how is Waiting.StandingBy or Waiting.Half;
                var wall = Wall(Vector3.up * 1.5f, Many);
                int told = 0;
                wall.Broken += (_, _) => told++;
                if (how == Waiting.Half)
                {
                    for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 30f && wall.Ahead.Count == 0;) yield return null;
                    Assert.That(wall.Ahead.Count, Is.InRange(1, wall.Cutting.arrays.Count - 1), "struck before all its pieces were there");
                }
                else if (how == Waiting.None) while (!wall.IsReady) yield return null;
                else yield return Stood(wall);

                wall.Strike(wall.transform.position, Vector3.forward * 5f, wall.BreakEnergy * 0.1f);
                var seen = Told(wall);
                first ??= seen;
                Assert.That(told, Is.EqualTo(1), $"{how}: it broke once");
                Assert.That(seen, Is.EqualTo(first), $"{how}: and the same");
                // None twice, and none left over somewhere else.
                Assert.That(Solid().Count, Is.EqualTo(wall.Held.objects.Length), $"{how}: each piece is there once");
                // (What was thrown away goes at the end of the frame.)
                yield return null;
                Assert.That(Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include).Count(f => f.gameObject != wall.gameObject), Is.EqualTo(wall.Held.objects.Length), $"{how}: and nothing else");
                Assert.That(ReadyPieces.Waiting, Is.Zero);
                // A piece is where it is drawn for what looks for it at once, and not only after the next step.
                int held = System.Array.FindIndex(wall.Held.objects, piece => piece.GetComponent<RupturePiece>());
                var box = wall.Held.objects[held].GetComponent<Renderer>().bounds;
                Assert.That(Near(box.center, 0.05f).Exists(c => c.GetComponentInParent<RupturePiece>()), $"{how}: it is met where it stands");
                wall.Restore();
                Assert.That(wall.GetComponent<Renderer>().enabled && !wall.IsBroken, "and it can be put back");
                Object.DestroyImmediate(wall.gameObject);
                yield return null;
                Assert.That(Solid(), Is.Empty);
            }

            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatStandsByIsMetByNothing()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            new GameObject("Manager").AddComponent<RuptureManager>().readyForFirstBlow = true;
            var wall = Wall(Vector3.up * 1.5f);
            var box = wall.GetComponent<Collider>();
            yield return Stood(wall);
            Assert.That(wall.PiecesWait);
            Assert.That(Near(Vector3.zero, 1000f), Is.EqualTo(new[] { box }), "only the wall itself is there");
            Assert.That(Physics.Raycast(new Vector3(0f, 1.5f, -5f), Vector3.forward, out var hit, 100f) && hit.collider == box, "a ray meets the wall");
            Assert.That(Object.FindObjectsByType<RupturePiece>().All(p => !p.GetComponent<MeshRenderer>().enabled), "and nothing of them is drawn");
            Assert.That(wall.IsBroken, Is.False);
            // It goes, and they with it.
            wall.gameObject.SetActive(false);
            yield return null;
            Assert.That(Object.FindObjectsByType<RupturePiece>(FindObjectsInactive.Include), Is.Empty);
            yield return new ExitPlayMode();
        }

        // A heavy ball that arrives by itself, through the same door as in a game: one blow, counted once.
        [UnityTest]
        public IEnumerator ABallCountsOnce()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var manager = new GameObject("Manager").AddComponent<RuptureManager>();
            var freed = new List<int>();
            foreach (bool standBy in new[] { false, true })
            {
                manager.readyForFirstBlow = standBy;
                var wall = Wall(Vector3.up * 1.5f, Many);
                yield return Stood(wall);
                int broke = 0;
                wall.Broken += (_, _) => { broke++; freed.Add(wall.Pieces.Count); };
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ball.transform.position = new Vector3(0f, 1.5f, -2f);
                ball.transform.localScale = Vector3.one * 0.4f;
                var body = ball.AddComponent<Rigidbody>();
                body.mass = 60f;
                body.useGravity = false;
                body.linearVelocity = Vector3.forward * 20f;
                ball.AddComponent<RuptureProjectile>();
                yield return TestScene.Seconds(0.6f);
                Assert.That(broke, Is.EqualTo(1));
                Object.DestroyImmediate(ball);
                wall.Restore();
                Object.DestroyImmediate(wall.gameObject);
                yield return null;
            }

            Assert.That(freed[0], Is.GreaterThan(0));
            Assert.That(freed[1], Is.EqualTo(freed[0]), "the first blow frees as much as it did");
            yield return new ExitPlayMode();
        }
    }
}
