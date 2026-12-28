using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What gets hot loses strength: buildings give way, breakable objects break more easily, meltable ones sag and melt. What stays cold does not notice.</summary>
    public class HeatTests : BakingTests
    {
        [TearDown]
        public void PutPreviewAway() => HeatPreview.Drop();

        // Two storeys of steel columns under concrete floors.
        static void Frame(string name, Vector3 at, bool strain)
        {
            var root = new GameObject(name);
            root.transform.position = at;
            void Box(string part, Vector3 centre, Vector3 size, string material) =>
                TestScene.Part(root, part, centre, size).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset(material);
            for (int floor = 0; floor < 2; floor++)
            {
                for (int i = 0; i < 4; i++) Box($"Column {floor} {i}", new Vector3((i % 2 - 0.5f) * 4f, floor * 3.2f + 1.5f, (i / 2 - 0.5f) * 4f), new Vector3(0.25f, 3f, 0.25f), "Steel");
                Box($"Floor {floor}", new Vector3(0f, floor * 3.2f + 3.1f, 0f), new Vector3(4.5f, 0.2f, 4.5f), "Concrete");
            }
            Bake(root.AddComponent<BreakableBuilding>());
            var player = root.GetComponent<BakedBuilding>();
            player.strain = player.bending = strain;
            player.safety = 2f;
        }

        static RuptureHeater Heater(string name, Vector3 at, float radius, float temperature)
        {
            var heater = new GameObject(name).AddComponent<RuptureHeater>();
            heater.transform.position = at;
            heater.radius = radius;
            heater.temperature = temperature;
            return heater;
        }

        // A steel beam between two posts.
        static MeltableObject Beam(string name, Vector3 at)
        {
            TestScene.Cube(name + " left", at + new Vector3(-2.4f, 1f, 0f), new Vector3(0.4f, 2f, 0.4f));
            TestScene.Cube(name + " right", at + new Vector3(2.4f, 1f, 0f), new Vector3(0.4f, 2f, 0.4f));
            return TestScene.Cube(name, at + Vector3.up * 2.1f, new Vector3(5f, 0.2f, 0.3f)).AddComponent<MeltableObject>();
        }

        [Test]
        public void StrengthGoesFromAllToNoneBetweenItsTwoTemperatures()
        {
            var steel = BreakableBuildingBaker.Preset("Steel");
            Assert.That(steel.StrengthAt(20f), Is.EqualTo(1f));
            Assert.That(steel.StrengthAt(400f), Is.EqualTo(1f));
            Assert.That(steel.StrengthAt(650f), Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(steel.StrengthAt(900f), Is.EqualTo(0f));
            var own = Object.Instantiate(steel);
            own.softensAt = 600f; own.failsAt = 700f;
            Assert.That(own.StrengthAt(590f), Is.EqualTo(1f), "a material's own numbers count");
            Assert.That(own.Heat.melts, Is.EqualTo(1400f), "and what it does not say is as usual");
            Object.DestroyImmediate(own);
        }

        [Test]
        public void TheTimeItTakesIsTheTimeTheStepsTake()
        {
            var limits = HeatLimits.UsualFor(BreakBehaviour.Ductile);
            foreach (float cools in new[] { float.PositiveInfinity, 25f })
            {
                float now = HeatLimits.Cold;
                int steps = 0;
                while (now < limits.softens && steps++ < 10000) now = HeatLimits.Cold + (limits.Warmed(now, 1000f, 0.02f) - HeatLimits.Cold) * Mathf.Exp(-0.02f / cools);
                Assert.That(limits.TimeTo(limits.softens, 1000f, cools), Is.EqualTo(steps * 0.02f).Within(0.06f));
                Assert.That(limits.After(1000f, steps * 0.02f, cools), Is.EqualTo(limits.softens).Within(5f));
            }
            Assert.That(limits.TimeTo(limits.fails, 850f), Is.EqualTo(float.PositiveInfinity), "a heat below it never gets it there");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator HeatBringsABuildingDownAndRestorePutsItBack()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            TestScene.Cube("Ground", Vector3.down * 0.5f, new Vector3(200f, 1f, 200f));
            Frame("Parts", Vector3.zero, true);
            Frame("Storeys", Vector3.right * 20f, false);
            Frame("Cold", Vector3.right * 40f, true);
            foreach (float x in new[] { 0f, 20f }) Heater($"Fire {x}", new Vector3(x, 1.5f, 0f), 8f, 1100f);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var hot = new List<BakedBuilding> { GameObject.Find("Parts").GetComponent<BakedBuilding>(), GameObject.Find("Storeys").GetComponent<BakedBuilding>() };
            var cold = GameObject.Find("Cold").GetComponent<BakedBuilding>();
            for (int i = 0; i < 60; i++) yield return new WaitForFixedUpdate();
            foreach (var b in hot)
            {
                Assert.That(b.TemperatureAt(b.transform.position + new Vector3(2f, 1.5f, 2f)), Is.InRange(150f, 500f), b.name + " gets hot");
                Assert.That(b.StandingShare, Is.GreaterThan(0.999f), b.name + " still stands");
            }
            for (int i = 0; i < 700; i++) yield return new WaitForFixedUpdate();
            foreach (var b in hot) Assert.That(b.StandingShare, Is.LessThan(0.5f), b.name + " has come down");
            Assert.That(cold.StandingShare, Is.GreaterThan(0.999f), "what nothing heats stands");
            Assert.That(cold.Hottest, Is.EqualTo(HeatLimits.Cold));
            Assert.That(cold.Restore(), Is.False, "and has nothing to put back");
            foreach (var heater in Object.FindObjectsByType<RuptureHeater>()) heater.enabled = false;
            foreach (var b in hot)
            {
                Assert.That(b.Restore(), Is.True);
                Assert.That(b.Hottest, Is.EqualTo(HeatLimits.Cold), b.name + " is cold again");
            }
            for (int i = 0; i < 100; i++) yield return new WaitForFixedUpdate();
            foreach (var b in hot) Assert.That(b.StandingShare, Is.GreaterThan(0.999f), b.name + " stands again, as strong as before");
            // One that is only warm is not broken, and is put back too.
            hot[0].Heated(hot[0].transform.position + Vector3.up * 1.5f, 8f, 800f, 4f);
            Assert.That(hot[0].Hottest, Is.EqualTo(HeatLimits.Cold), "(it is looked at in its turn)");
            yield return new WaitForFixedUpdate();
            Assert.That(hot[0].Hottest, Is.GreaterThan(400f));
            Assert.That(hot[0].Restore(), Is.True);
            Assert.That(hot[0].TemperatureAt(hot[0].transform.position), Is.EqualTo(HeatLimits.Cold));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator AHotBeamSagsAndABallMelts()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            TestScene.Cube("Ground", Vector3.down * 0.5f, new Vector3(100f, 1f, 100f));
            Beam("Hot", Vector3.zero);
            Beam("Cold", Vector3.right * 12f);
            Heater("Flame", new Vector3(0f, 2.1f, 0f), 2.5f, 1150f);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            ball.transform.position = new Vector3(0f, 0.5f, 12f);
            ball.AddComponent<Rigidbody>();
            ball.AddComponent<MeltableObject>().detail = 8;
            Heater("Furnace", new Vector3(0f, 0.5f, 12f), 3f, 2500f);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            MeltableObject hot = GameObject.Find("Hot").GetComponent<MeltableObject>(), cold = GameObject.Find("Cold").GetComponent<MeltableObject>(), melting = GameObject.Find("Ball").GetComponent<MeltableObject>();
            var whole = hot.WorldBounds;
            for (int i = 0; i < 500; i++) yield return new WaitForFixedUpdate();
            Assert.That(hot.IsBent, Is.True);
            Assert.That(hot.WorldBounds.min.y, Is.LessThan(whole.min.y - 0.15f), "it sags");
            Assert.That(hot.WorldBounds.max.y, Is.GreaterThan(whole.max.y - 0.05f), "from where it lies on its posts");
            Assert.That(Physics.Raycast(new Vector3(0f, 0.5f, 0f), Vector3.up, out var under, 5f), Is.True);
            Assert.That(under.point.y, Is.LessThan(whole.min.y - 0.1f), "and is struck where it is now");
            Assert.That(cold.IsBent, Is.False);
            Assert.That(cold.Hottest, Is.EqualTo(HeatLimits.Cold));
            Assert.That(melting.WorldBounds.size.y, Is.LessThan(0.65f), "the ball has run out");
            Assert.That(melting.WorldBounds.size.x, Is.GreaterThan(1.05f));
            Assert.That(melting.WorldBounds.min.y, Is.GreaterThan(-0.05f), "over the floor, not through it");
            foreach (var heater in Object.FindObjectsByType<RuptureHeater>()) heater.enabled = false;
            for (int i = 0; i < 1500; i++) yield return new WaitForFixedUpdate();
            float sagged = hot.WorldBounds.min.y;
            for (int i = 0; i < 100; i++) yield return new WaitForFixedUpdate();
            Assert.That(hot.WorldBounds.min.y, Is.EqualTo(sagged).Within(0.001f), "cooled, it keeps the shape it has");
            Assert.That(MeltableObject.RestoreAll(), Is.EqualTo(2));
            Assert.That(hot.WorldBounds.min.y, Is.EqualTo(whole.min.y).Within(0.002f), "restored, it is straight");
            Assert.That(hot.GetComponent<BoxCollider>().enabled, Is.True);
            Assert.That(melting.GetComponent<Rigidbody>().isKinematic, Is.False, "and a body is physics' to move again");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator WhatIsHotBreaksMoreEasily()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            static void Make(string name, float x, string material, bool melts)
            {
                var go = TestScene.Cube(name, new Vector3(x, melts ? 1.5f : 1f, 0f), melts ? new Vector3(2f, 0.3f, 0.5f) : new Vector3(1f, 2f, 0.3f));
                go.SetActive(false);
                var one = go.AddComponent<BreakableObject>();
                one.material = BreakableBuildingBaker.Preset(material);
                one.pieces = 12;
                one.holdTogether = !melts;
                if (melts) go.AddComponent<MeltableObject>().heldBy = MeltHold.OneEnd;
                go.SetActive(true);
            }
            Make("Stone", 0f, "Concrete", false);
            Make("Pane", 5f, "Glass", false);
            Make("Bar", 10f, "Steel", true);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            BreakableObject stone = GameObject.Find("Stone").GetComponent<BreakableObject>(), pane = GameObject.Find("Pane").GetComponent<BreakableObject>(), bar = GameObject.Find("Bar").GetComponent<BreakableObject>();
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
            float cold = stone.BreakEnergy;
            RuptureHeat.At(stone.transform.position, 6f, 700f, 200f);
            Assert.That(stone.Temperature, Is.InRange(600f, 701f));
            Assert.That(stone.BreakEnergy, Is.LessThan(cold * 0.6f));
            RuptureHeat.At(pane.transform.position, 3f, 1000f, 60f);
            for (int i = 0; i < 500 && !pane.IsBroken; i++) yield return new WaitForFixedUpdate();   // (it is still being cut, beside the game)
            Assert.That(pane.IsBroken, Is.True, "glass that is too hot breaks by itself");
            Assert.That(stone.IsBroken, Is.False);
            stone.Restore();
            Assert.That(stone.BreakEnergy, Is.EqualTo(cold).Within(cold * 0.001f), "put back, it is cold");
            for (int i = 0; i < 200; i++) { RuptureHeat.At(bar.transform.position + new Vector3(-0.4f, 0.2f, 0f), 1.2f, 1300f, 0.05f); yield return new WaitForFixedUpdate(); }
            var bent = bar.GetComponent<MeltableObject>();
            Assert.That(bent.IsBent, Is.True);
            float low = bent.WorldBounds.min.y;
            Assert.That(low, Is.LessThan(1.25f));
            bar.Break(bar.transform.position, Vector3.zero);
            Assert.That(bar.IsBroken, Is.True);
            float bottom = float.MaxValue;
            foreach (var piece in bar.Pieces) bottom = Mathf.Min(bottom, piece.GetComponent<Renderer>().bounds.min.y);
            Assert.That(bottom, Is.EqualTo(low).Within(0.1f), "it breaks in the shape it was bent to");
            bar.Restore();
            Assert.That(bent.IsBent, Is.False);
            Assert.That(bent.WorldBounds.min.y, Is.EqualTo(1.35f).Within(0.01f), "and is put back as it was at first");
            yield return new ExitPlayMode();
        }

        [Test]
        public void BeforePlayTheEditorShowsWhatAHeaterDoes()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var beam = Beam("Beam", Vector3.zero);
            Frame("House", Vector3.forward * 5f, true);
            var heater = Heater("Flame", new Vector3(0f, 2f, 1.5f), 5f, 1200f);
            var reached = HeatReach.Of(heater);
            Assert.That(reached.Count, Is.EqualTo(3), "the beam, and the steel and the concrete of the house");
            foreach (var one in reached) Assert.That(HeatReach.Describe(one), Does.Contain("softens after"));
            var shown = beam.GetComponent<Renderer>();
            var mesh = beam.GetComponent<MeshFilter>().sharedMesh;
            HeatPreview.Show(20f);
            Assert.That(HeatPreview.Follow(new List<RuptureHeater> { heater }, 60.0), Is.False, "it gets to the time asked for");
            Assert.That(HeatPreview.MeshOf(beam).bounds.min.y, Is.LessThan(mesh.bounds.min.y - 0.3f), "the beam sags in the preview");
            Assert.That(shown.forceRenderingOff, Is.True);
            Assert.That(beam.GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(mesh), "and nothing in the scene changes");
            HeatPreview.Show(0f);
            Assert.That(shown.forceRenderingOff, Is.False);
            heater.range = 3f;
            Assert.That(HeatReach.Of(heater), Is.Empty, "a beam that meets nothing heats nothing");
        }
    }
}
