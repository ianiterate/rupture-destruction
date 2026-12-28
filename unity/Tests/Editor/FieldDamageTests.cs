using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What a field does to what stands: it damages parts until they let go and break, weakens, loads and heats them. What comes down then does so by its own loads.</summary>
    public class FieldDamageTests : FieldBuildingTests
    {
        /// <summary>The same damage breaks glass and brick and leaves concrete, timber and steel standing.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator EachMaterialTakesWhatItCan()
        {
            TestScene.WithGround();
            Panels("Glass", "Brick", "Concrete", "Timber", "Steel");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Panels");
            yield return TestScene.Steps(10);
            Field(new Vector3(8f, 1f, 0f), 30f, f => (f.damage, f.waveSpeed, f.waveLength) = (50f, 60f, 4f));
            yield return TestScene.Steps(60);
            foreach (var name in new[] { "Glass", "Brick" }) Assert.That(Stands(building, name), Is.EqualTo(0f), name);
            foreach (var name in new[] { "Concrete", "Timber", "Steel" }) Assert.That(Stands(building, name), Is.EqualTo(1f), name);
            yield return new ExitPlayMode();
        }

        /// <summary>Damage adds up: what one wave does not break the next one does. What passes gives it once, whatever the steps, and what stays gives it every second.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator DamageAddsUp()
        {
            TestScene.WithGround();
            Panels("Concrete", "Brick", "Steel");      // (a panel left alone would tip over)
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Panels");
            yield return TestScene.Steps(10);
            var wave = Field(new Vector3(4f, 1f, 0f), 30f, f => (f.damage, f.waveSpeed, f.waveLength) = (30f, 77f, 3f));
            yield return TestScene.Steps(60);
            Assert.That(Stands(building, "Brick"), Is.EqualTo(1f), "one is not enough");
            var (first, end) = building.structure.PiecesOf(System.Array.FindIndex(building.structure.elements, e => e.name == "Concrete"));
            for (int g = first; g < end; g++) Assert.That(building.damage.ShareOf(g), Is.EqualTo(30f / 150f).Within(1e-3f), "each piece has it once");
            wave.Fire();
            yield return TestScene.Steps(60);
            Assert.That(Stands(building, "Brick"), Is.EqualTo(0f), "two are");
            Assert.That(Stands(building, "Concrete"), Is.EqualTo(1f));

            Assert.That(building.Restore());
            Assert.That(building.damage.ShareOf(first), Is.EqualTo(0f), "as good as new");
            Field(new Vector3(4f, 1f, 0f), 30f, f => (f.damage, f.lasts) = (30f, 0.73f));
            yield return TestScene.Steps(60);
            Assert.That(building.damage.ShareOf(first), Is.EqualTo(30f / 150f).Within(1e-3f), "one that ends has given it once");
            building.Restore();
            var stays = Field(new Vector3(4f, 1f, 0f), 30f, f => f.damage = 30f);
            yield return TestScene.Steps(100);
            stays.Stop();
            Assert.That(building.damage.ShareOf(first), Is.EqualTo(2f * 30f / 150f).Within(0.03f), "one that stays, every second");
            yield return new ExitPlayMode();
        }

        /// <summary>What a field damages and does not break is cracked, in buildings and in single objects: a look, and no more.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhatHoldsIsCracked([Values(true, false)] bool shown)
        {
            TestScene.WithGround();
            Panels("Concrete", "Brick", "Steel");
            Find("Panels").showCracks = shown;
            var cube = TestScene.Breakable(new Vector3(-6f, 0.5f, 0f), 14, true);
            cube.showCracks = shown;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Panels");
            var one = Object.FindAnyObjectByType<BreakableObject>();
            yield return new WaitUntil(() => one.IsReady);
            yield return TestScene.Steps(10);
            float each = one.BreakEnergy / one.Volume * 0.4f / 1000f;
            Field(new Vector3(-6f, 0.5f, 0f), 1.5f, f => (f.damage, f.lasts) = (each, 0.5f));
            Field(new Vector3(4f, 1f, 0f), 7f, f => (f.damage, f.lasts) = (15f, 0.5f));
            yield return TestScene.Steps(40);
            for (float from = Time.realtimeSinceStartup; shown && Time.realtimeSinceStartup - from < 5f && (LinesOf(building, "Brick") == 0 || one.Cracks.Open == 0);) yield return null;
            Assert.That(LinesOf(building, "Brick") > 0, Is.EqualTo(shown), "brick that took a third of what breaks it");
            Assert.That(LinesOf(building, "Concrete") > 0, Is.EqualTo(shown), "and concrete that took a tenth");
            Assert.That(LinesOf(building, "Steel"), Is.Zero, "steel does not crack");
            Assert.That(one.Cracks.Open > 0, Is.EqualTo(shown), "and a single object");
            Assert.That(one.IsBroken, Is.False);
            Assert.That(building.StandingShare, Is.EqualTo(1f), "nothing broke of it");
            building.Restore();
            one.Restore();
            yield return TestScene.Steps(5);
            Assert.That(LinesOf(building, "Brick") + one.Cracks.Open, Is.Zero, "as good as new");
            yield return new ExitPlayMode();
        }

        static int LinesOf(BakedBuilding building, string element) =>
            building.crackLook.LinesOf(System.Array.FindIndex(building.structure.elements, e => e.name == element)).open;

        /// <summary>Large parts let go of each other first, whole, and break into pieces only at twice the damage.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator PartsLetGoBeforeTheyBreak()
        {
            TestScene.WithGround();
            var root = new GameObject("Pile");
            Part(root, "Lower", new Vector3(0f, 1f, 0f), new Vector3(3f, 2f, 0.3f), "Concrete");
            Part(root, "Upper", new Vector3(0f, 2.5f, 0f), new Vector3(1f, 1f, 2f), "Concrete");
            Bake(root.AddComponent<BreakableBuilding>());
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Pile");
            yield return TestScene.Steps(10);
            var wave = Field(new Vector3(0f, 1f, 0f), 30f, f => (f.damage, f.waveSpeed, f.waveLength) = (90f, 60f, 4f));
            yield return TestScene.Steps(12);
            Assert.That(Stands(building, "Lower"), Is.EqualTo(1f));
            Assert.That(Stands(building, "Upper"), Is.EqualTo(0f), "it stands on nothing any more");
            Assert.That(building.bodies.all.Count(b => b.active), Is.EqualTo(1));
            Assert.That(building.bodies.all[0].elements.Count, Is.EqualTo(1), "and is whole");
            wave.Fire();
            yield return TestScene.Steps(40);
            Assert.That(Stands(building, "Lower"), Is.EqualTo(0f));
            yield return new ExitPlayMode();
        }

        /// <summary>However much a field breaks at once, no more than so many parts come loose in a step, and those nearest to it first.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ItBreaksThePartsNearestToItFirstAndNotAllInOneStep()
        {
            TestScene.WithGround();
            var root = new GameObject("Wall");
            for (int i = 0; i < 12; i++) Part(root, $"Panel {i}", new Vector3(i * 3.2f, 1.5f, 0f), new Vector3(3f, 3f, 0.2f), "Brick");
            Bake(root.AddComponent<BreakableBuilding>());
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Wall");
            var perStep = new List<int>();
            var where = new List<float>();
            yield return TestScene.Steps(10);
            Assert.That(building.PieceCount, Is.GreaterThan(150));
            Field(Vector3.zero, 60f, f => (f.damage, f.lasts) = (100f, 0.02f));
            int before = building.StandingPieces;
            for (int i = 0; i < 100 && building.StandingPieces > 0; i++)
            {
                yield return new WaitForFixedUpdate();
                if (building.StandingPieces < before) perStep.Add(before - building.StandingPieces);
                before = building.StandingPieces;
                float nearest = float.MaxValue;
                for (int g = 0; g < building.PieceCount; g++) if (building.pieces.StandsYet(g)) nearest = Mathf.Min(nearest, building.pieces.centre[g].magnitude);
                where.Add(nearest);
            }

            Debug.Log($"SHAPE field breaks {building.PieceCount} pieces: {string.Join(" ", perStep)}");
            Assert.That(building.StandingPieces, Is.EqualTo(0), "all of it goes");
            Assert.That(perStep.Max(), Is.LessThanOrEqualTo(48));
            Assert.That(perStep.Count, Is.GreaterThan(2));
            Assert.That(where, Is.Ordered, "from the middle outwards");
            yield return new ExitPlayMode();
        }

        /// <summary>Weakened columns cannot carry their floors any more. The field takes its share once each time it is fired, and Restore gives it back.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhatIsTooWeakGivesWayAndRestoreGivesItsStrengthBack()
        {
            TestScene.WithGround();
            Frame("Parts", Vector3.zero, true);
            Frame("Storeys", Vector3.right * 20f, false);
            Frame("Away", Vector3.right * 60f, true);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var both = new[] { Find("Parts"), Find("Storeys") };
            var away = Find("Away");
            yield return TestScene.Steps(20);
            var field = Field(new Vector3(10f, 1.5f, 0f), 25f, f => f.weaken = 0.3f);
            yield return TestScene.Steps(60);
            foreach (var b in both)
            {
                Assert.That(b.strength.Of(0), Is.EqualTo(0.7f).Within(1e-4f), "once, however long it stays");
                Assert.That(b.StandingShare, Is.EqualTo(1f).Within(1e-4f), b.name + " holds");
            }

            field.Fire();
            yield return TestScene.Steps(10);
            Assert.That(both[0].strength.Of(0), Is.EqualTo(0.49f).Within(1e-4f), "and again when it is fired again");
            field.weaken = 0.9f;
            yield return TestScene.Steps(300);
            foreach (var b in both) Assert.That(b.StandingShare, Is.LessThan(0.5f), b.name + " has come down");
            Assert.That(away.StandingShare, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(away.Restore(), Is.False, "what it does not reach has nothing to put back");
            field.Stop();
            foreach (var b in both) Assert.That(b.Restore());
            yield return TestScene.Steps(100);
            foreach (var b in both)
            {
                Assert.That(b.strength.Of(0), Is.EqualTo(1f));
                Assert.That(b.StandingShare, Is.EqualTo(1f).Within(1e-4f), b.name + " stands again");
            }

            yield return new ExitPlayMode();
        }

        /// <summary>More weight while the field acts, and as much as before once it stops. Too much of it brings the building down.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ALoadWeighsAsLongAsTheFieldActs()
        {
            TestScene.WithGround();
            Frame("Parts", Vector3.zero, true);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Parts");
            yield return TestScene.Steps(30);
            Vector3 column = new(2f, 1.5f, 2f);
            float before = building.StrainAt(column);
            var field = Field(new Vector3(0f, 3f, 0f), 20f, f => f.load = 0.5f);
            yield return TestScene.Steps(20);
            Debug.Log($"SHAPE field load: {before:0.000} to {building.StrainAt(column):0.000}");
            Assert.That(building.StrainAt(column), Is.EqualTo(before * 1.5f).Within(before * 0.03f));
            field.Stop();
            yield return TestScene.Steps(20);
            Assert.That(building.StrainAt(column), Is.EqualTo(before).Within(before * 0.03f), "as it was");
            Assert.That(building.StandingShare, Is.EqualTo(1f).Within(1e-4f));
            field.load = 3f;
            field.Fire();
            yield return TestScene.Steps(200);
            Assert.That(building.StandingShare, Is.LessThan(0.5f));
            yield return new ExitPlayMode();
        }

        /// <summary>A field that is hot heats buildings, breakable and meltable objects as a heater does.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AHotFieldHeatsAsAHeaterDoes()
        {
            TestScene.WithGround();
            Frame("Parts", Vector3.zero, true);
            Frame("Heated", Vector3.right * 40f, true);
            TestScene.Cube("Bar", new Vector3(0f, 1f, 6f), new Vector3(2f, 0.1f, 0.1f)).AddComponent<MeltableObject>();
            TestScene.Breakable(new Vector3(0f, 1f, -6f)).name = "Block";
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var hot = Find("Parts");
            yield return TestScene.Steps(10);
            Field(new Vector3(0f, 1.5f, 0f), 12f, f => f.temperature = 900f);
            var heater = new GameObject("Heater").AddComponent<RuptureHeater>();
            heater.transform.position = new Vector3(40f, 1.5f, 0f);
            (heater.radius, heater.temperature) = (24f, 900f);       // (full heat to half of it)
            yield return TestScene.Steps(50);
            Vector3 column = new(2f, 1.5f, 2f);
            float warm = hot.TemperatureAt(column);
            Debug.Log($"SHAPE hot field {warm:0} degrees, heater {Find("Heated").TemperatureAt(column + Vector3.right * 40f):0}");
            Assert.That(warm, Is.EqualTo(Find("Heated").TemperatureAt(column + Vector3.right * 40f)).Within(warm * 0.1f));
            Assert.That(GameObject.Find("Bar").GetComponent<MeltableObject>().Hottest, Is.GreaterThan(100f));
            Assert.That(GameObject.Find("Block").GetComponent<BreakableObject>().Temperature, Is.GreaterThan(25f));
            yield return TestScene.Steps(700);
            Assert.That(hot.StandingShare, Is.LessThan(0.5f), "and it comes down");
            yield return new ExitPlayMode();
        }

        sealed class Lamp : MonoBehaviour, IRuptureFieldTarget
        {
            internal float taken;
            internal int asked;

            Bounds IRuptureFieldTarget.WorldBounds => new(transform.position, Vector3.one);

            void OnEnable() => RuptureField.Register(this);

            void OnDisable() => RuptureField.Unregister(this);

            void IRuptureFieldTarget.InField(RuptureField field)
            {
                asked++;
                taken += field.DamageAt(transform.position);
            }
        }

        /// <summary>Breakable objects break as by a blow, weakened ones sooner, and a game's own thing is asked through one small interface.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ObjectsAndAGamesOwnThingsAreTargets()
        {
            TestScene.WithGround();
            TestScene.Breakable(new Vector3(0f, 0.5f, 3f), cutAhead: true).name = "Near";
            TestScene.Breakable(new Vector3(0f, 0.5f, 30f), cutAhead: true).name = "Far";
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            BreakableObject near = GameObject.Find("Near").GetComponent<BreakableObject>(), far = GameObject.Find("Far").GetComponent<BreakableObject>();
            for (int i = 0; i < 500 && !(near.IsReady && far.IsReady); i++) yield return null;
            var lamp = new GameObject("Lamp").AddComponent<Lamp>();
            lamp.transform.position = new Vector3(5f, 0f, 0f);
            var wave = Field(Vector3.zero, 12f, f => (f.damage, f.waveSpeed, f.waveLength) = (100f, 50f, 3f));
            yield return TestScene.Steps(30);
            Assert.That(lamp.taken, Is.EqualTo(100e3f).Within(100f), "J for a cubic metre, once");
            Assert.That(lamp.asked, Is.LessThan(12), "and only while it goes by");
            Assert.That(near.IsBroken, Is.False, "concrete takes 150");
            Assert.That(near.DamageShare, Is.EqualTo(100f / 150f).Within(0.01f));
            wave.Fire();
            yield return TestScene.Steps(30);
            Assert.That(near.IsBroken);
            Assert.That(far.IsBroken, Is.False);
            Assert.That(far.Damage, Is.EqualTo(0f));

            Assert.That(BreakableObject.RestoreAll(), Is.EqualTo(1));
            float whole = near.BreakEnergy;
            wave.enabled = false;
            Field(Vector3.zero, 12f, f => f.weaken = 0.5f);
            yield return TestScene.Steps(20);
            Assert.That(near.BreakEnergy, Is.EqualTo(whole * 0.5f).Within(whole * 1e-3f));
            wave.enabled = true;
            yield return TestScene.Steps(30);
            Assert.That(near.IsBroken, "half as strong, one is enough");
            yield return new ExitPlayMode();
        }
    }
}
