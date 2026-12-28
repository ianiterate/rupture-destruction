using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A recording shows the fall from the standing building on, dust and all, and leaves the game as it was.</summary>
    public class ReplayTests : BakingTests
    {
        static BreakableObject Cube(Vector3 at, int pieces)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Cube";
            go.SetActive(false);
            go.transform.position = at;
            var cube = go.AddComponent<BreakableObject>();
            cube.pieces = pieces;
            go.SetActive(true);
            return cube;
        }

        static void Ground() => TestScene.Cube("Ground", Vector3.down * 0.5f, new Vector3(100f, 1f, 100f));

        static RuptureRecorder Recorder()
        {
            Time.captureDeltaTime = Time.fixedDeltaTime;
            return new GameObject("Recorder").AddComponent<RuptureRecorder>();
        }

        [SetUp]
        public void EmptyScene() { if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single); }

        [TearDown]
        public void GoOn() => Time.timeScale = 1f;

        [UnityTest]
        public IEnumerator PlayStartsWithTheObjectWhole([Values(false, true)] bool held)
        {
            yield return new EnterPlayMode();
            Ground();
            var cube = Cube(new Vector3(0f, 2f, 0f), 12);
            cube.holdTogether = held;
            var recorder = Recorder();
            recorder.Record();
            yield return TestScene.Frames(20);
            cube.Break(cube.transform.position + (Vector3.up * 0.5f), Vector3.down * 2f);
            yield return TestScene.Frames(80);
            recorder.Stop();
            var pieces = cube.Pieces.Where(p => p).ToArray();
            Assert.That(pieces, Is.Not.Empty);
            var landed = pieces.Select(p => p.transform.position).ToArray();
            var shown = cube.GetComponent<MeshRenderer>();
            Assert.That(shown.enabled, Is.False);

            recorder.Play(0.5f);
            Assert.That(shown.enabled, "it stands whole at the start");
            Assert.That(pieces.All(p => !p.gameObject.activeInHierarchy), "and has no pieces yet");
            yield return TestScene.Frames(10);
            Assert.That(recorder.Time, Is.EqualTo(5f * Time.fixedDeltaTime).Within(0.011f), "half speed");
            Assert.That(shown.enabled);
            recorder.Seek(0.7f);
            Assert.That(shown.enabled, Is.False, "broken from the moment it broke");
            Assert.That(pieces.All(p => p.gameObject.activeInHierarchy));
            recorder.Speed = 1f;
            bool over = false;
            recorder.Finished += (_, _) => over = true;
            for (int i = 0; i < 120 && !over; i++) yield return null;
            Assert.That(over);
            Assert.That(shown.enabled, Is.False);
            for (int i = 0; i < pieces.Length; i++) Assert.That((pieces[i].transform.position - landed[i]).magnitude, Is.LessThan(0.1f), "and all is where it was");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator PiecesThatWereTakenAwayAreShownAgain()
        {
            yield return new EnterPlayMode();
            Ground();
            var cube = Cube(new Vector3(0f, 1f, 0f), 10);
            cube.pieceLife = 0.3f; cube.pieceEnd = PieceEnd.Shrink; cube.endTime = 0.2f;
            var recorder = Recorder();
            recorder.Record();
            yield return TestScene.Frames(5);
            cube.Break(cube.transform.position, Vector3.zero);
            var pieces = cube.Pieces.ToArray();
            yield return TestScene.Frames(150);
            recorder.Stop();
            Assert.That(pieces.All(p => p && !p.gameObject.activeSelf), "out of sight, but kept");
            recorder.Play();
            recorder.Seek(0.3f);
            Assert.That(pieces.All(p => p.gameObject.activeInHierarchy), "there again while it is played");
            recorder.Stop();
            Assert.That(pieces.All(p => !p.gameObject.activeSelf));
            recorder.Forget();
            yield return null; yield return null;
            Assert.That(pieces.All(p => !p), "and gone for good with the recording");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator OnlyTheLastSecondsAreKept()
        {
            yield return new EnterPlayMode();
            Ground();
            var early = Cube(new Vector3(-3f, 1f, 0f), 8);
            var late = Cube(new Vector3(3f, 1f, 0f), 8);
            var recorder = Recorder();
            recorder.longest = 1f; recorder.keepLast = true;
            recorder.Record();
            yield return TestScene.Frames(5);
            early.Break(early.transform.position, Vector3.zero);
            yield return TestScene.Frames(120);
            late.Break(late.transform.position, Vector3.zero);
            yield return TestScene.Frames(20);
            Assert.That(recorder.IsRecording, "it goes on");
            recorder.Stop();
            Assert.That(recorder.Duration, Is.EqualTo(1f).Within(0.05f));
            recorder.Play();
            Assert.That(early.GetComponent<MeshRenderer>().enabled, Is.False, "what broke before that is broken from the start");
            Assert.That(early.Pieces.All(p => p.gameObject.activeInHierarchy));
            Assert.That(late.GetComponent<MeshRenderer>().enabled, "what broke within it is whole first");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator DustAndDebrisAreThrownAgain()
        {
            yield return new EnterPlayMode();
            Ground();
            var dust = new GameObject("Dust").AddComponent<RuptureDust>();
            var cube = Cube(new Vector3(0f, 1f, 0f), 10);
            var stuff = cube.GetComponent<MeshRenderer>().sharedMaterial;
            RuptureDebris.Burst(new Vector3(5f, 1f, 0f), Vector3.zero, 7, stuff);
            yield return TestScene.Frames(5);
            var recorder = Recorder();
            recorder.Record();
            yield return TestScene.Frames(20);
            cube.Break(cube.transform.position, Vector3.up);
            RuptureDebris.Burst(new Vector3(0f, 1f, 0f), Vector3.up * 3f, 25, stuff);
            int emitted = dust.Emitted, chips = dust.ChipsThrown;
            Assert.That(emitted, Is.GreaterThan(0));
            yield return TestScene.Frames(60);
            recorder.Stop();
            Assert.That(RuptureDebris.Active, Is.EqualTo(32));
            recorder.Play();
            yield return TestScene.Frames(5);
            Assert.That(dust.Emitted, Is.EqualTo(emitted), "nothing is thrown before the break");
            yield return TestScene.Frames(20);
            Assert.That(dust.Emitted, Is.EqualTo(emitted * 2), "the same dust again");
            Assert.That(dust.ChipsThrown, Is.EqualTo(chips * 2), "and the same chips");
            Assert.That(dust.particles.particleCount, Is.EqualTo(emitted));
            recorder.Stop();
            yield return null;
            Assert.That(RuptureDebris.Active, Is.EqualTo(32), "after it all lies as it did");
            yield return new ExitPlayMode();
        }

        static IEnumerable<Vector3> Places(BakedBuilding b) => b.LooseParts.Where(p => p.active).Select(p => p.transform.position);

        [UnityTest]
        public IEnumerator ABuildingFallsAgainFromStanding([Values(true, false)] bool merged)
        {
            Ground();
            var tower = SampleTower.Create(Vector3.zero, 3);
            var structure = Bake(tower);
            var player = tower.GetComponent<BakedBuilding>();
            player.mergeDraws = merged; player.mergeSettledAfter = 0.4f;
            yield return new EnterPlayMode();
            var recorder = Recorder();
            yield return TestScene.Frames(40);
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            recorder.Record();
            yield return TestScene.Frames(20);
            building.Break(new Vector3(-3f, 1.5f, 0f), 3.5f, Vector3.right * 4f);
            // What was drawn in each frame, and how often that changed.
            var live = new List<int>();
            for (int i = 0; i < 40; i++) { yield return null; if (live.Count == 0 || live[^1] != building.drawing.DrawnNow) live.Add(building.drawing.DrawnNow); }
            int loose = Places(building).Count();
            float then = recorder.Time;
            yield return TestScene.Frames(400);
            recorder.Stop();
            Assert.That(then, Is.Zero);
            yield return TestScene.Merged(building);
            var before = Places(building).ToArray();
            int merges = building.bodies.MergedUses;
            float share = building.StandingShare;
            Debug.Log($"SHAPE replay merged {merged}: {loose} loose after 0.8 s, {before.Length} at the end, {merges} merged, {recorder.Bodies} followed, standing {share:0.00}, {live.Count} different frames in 0.8 s");
            Assert.That(loose, Is.GreaterThan(0));

            recorder.Play();
            yield return null;
            Assert.That(building.sections.Shown, Is.EqualTo(structure.sections.Length), "it stands whole");
            Assert.That(building.drawing.DrawnNow, Is.Zero, "with nothing loose");
            var again = new List<int>();
            for (int i = 0; i < 55; i++) { yield return null; int n = building.drawing.DrawnNow; if (n > 0 && (again.Count == 0 || again[^1] != n)) again.Add(n); }
            Assert.That(again.Count, Is.GreaterThan(live.Count / 3));
            Assert.That(again.All(live.Contains), "and then shows just what was seen the first time, frame by frame");
            for (int i = 0; i < 30; i++) yield return null;
            recorder.Stop();
            Assert.That(building.StandingShare, Is.EqualTo(share), "the building itself has not changed");
            var after = Places(building).ToArray();
            Assert.That(after.Length, Is.EqualTo(before.Length));
            for (int i = 0; i < after.Length; i++) Assert.That((after[i] - before[i]).magnitude, Is.LessThan(0.05f));

            // Backwards, to the start, and it is put back.
            bool? back = null;
            recorder.Finished += (_, b) => back = b;
            recorder.Rewind(8f);
            for (int i = 0; i < 200 && back == null; i++) yield return null;
            yield return null;
            Assert.That(back, Is.True);
            Assert.That(building.StandingShare, Is.EqualTo(1f).Within(1e-4f));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator DustAndDebrisGoWithTheWind([Values(true, false)] bool moves)
        {
            yield return new EnterPlayMode();
            Ground();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var wind = new GameObject("Wind").AddComponent<RuptureWind>();
            wind.transform.SetPositionAndRotation(new Vector3(0f, 5f, 0f), Quaternion.LookRotation(Vector3.right));
            wind.size = new Vector3(40f, 20f, 40f); wind.strength = 12f; wind.movesDust = moves;
            var dust = new GameObject("Dust").AddComponent<RuptureDust>();
            var cube = Cube(new Vector3(0f, 1f, 0f), 6);
            RuptureDebris.Burst(new Vector3(0f, 2f, 0f), Vector3.zero, 40, cube.GetComponent<MeshRenderer>().sharedMaterial, spread: 0.2f);
            cube.Break(cube.transform.position, Vector3.zero);
            yield return TestScene.Frames(50);
            var list = new ParticleSystem.Particle[512];
            float Middle(ParticleSystem ps) { int n = ps.GetParticles(list); return list.Take(n).Average(p => p.position.x); }
            float puffs = Middle(dust.particles), chips = Middle(dust.transform.Find("Rupture chips").GetComponent<ParticleSystem>()), debris = RuptureDebris.Middle.x;
            Debug.Log($"SHAPE wind {moves}: after 1 s dust {puffs:0.00} m, chips {chips:0.00} m, debris {debris:0.00} m along it");
            Assert.That(puffs > 0.8f, Is.EqualTo(moves));
            Assert.That(chips > 0.8f, Is.EqualTo(moves));
            Assert.That(debris > 0.8f, Is.EqualTo(moves));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AVortexLiftsDebrisFromTheGround()
        {
            yield return new EnterPlayMode();
            Ground();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var stuff = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<MeshRenderer>().sharedMaterial;
            yield return TestScene.Frames(3);   // (until physics knows the ground)
            RuptureDebris.Burst(new Vector3(20f, 0.5f, 0f), Vector3.zero, 30, stuff, spread: 0.5f);
            yield return TestScene.Frames(100);
            Assert.That(RuptureDebris.Middle.y, Is.InRange(0f, 0.3f), "it lies");
            var vortex = new GameObject("Vortex").AddComponent<RuptureVortex>();
            vortex.transform.position = new Vector3(20f, 0f, 0f);
            yield return TestScene.Frames(75);
            Assert.That(RuptureDebris.Middle.y, Is.GreaterThan(1f), "and is taken up");
            yield return new ExitPlayMode();
        }
    }
}
