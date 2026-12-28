using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What the Editor shows of a field before the game plays is what the field then does, and the scene check says what a field lacks.</summary>
    public class FieldPreviewTests : FieldBuildingTests
    {
        [TearDown]
        public void PutPreviewAway() => FieldPreview.Drop();

        // What the preview gives an element, some time after the field began.
        static float Share(RuptureField field, string building, string element, float seconds)
        {
            FieldPreview.Show(field, seconds);
            var of = Find(building);
            var trial = FieldPreview.Of(of);
            Assert.That(trial, Is.Not.Null, $"it reaches {building}");
            return trial.ShareOf(System.Array.FindIndex(of.structure.elements, e => e.name == element));
        }

        /// <summary>The slider runs a wave through a row of panels: what is red then is what breaks in play.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ThePreviewShowsWhatWillBreak()
        {
            TestScene.WithGround();
            Panels("Glass", "Brick", "Concrete");
            Frame("Away", Vector3.right * 100f, true);
            var wave = Field(new Vector3(-4f, 1f, 0f), 40f, f => (f.damage, f.waveSpeed, f.waveLength, f.fromStart) = (50f, 10f, 2f, false));
            wave.name = "Wave";
            Assert.That(wave.Ends, Is.EqualTo(4.2f).Within(1e-3f), "it is over once the wave has gone through");
            int objects = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length;
            foreach (var name in new[] { "Glass", "Brick", "Concrete" }) Assert.That(Share(wave, "Panels", name, 0f), Is.LessThan(0.5f), name + " at first");
            Assert.That(FieldPreview.Of(Find("Away")), Is.Null, "it does not reach that one");
            Assert.That(Share(wave, "Panels", "Glass", 0.5f), Is.GreaterThanOrEqualTo(1f), "the wave has come to the glass");
            Assert.That(Share(wave, "Panels", "Brick", 0.5f), Is.LessThan(0.5f));
            Assert.That(Share(wave, "Panels", "Brick", 4f), Is.GreaterThanOrEqualTo(1f));
            Assert.That(Share(wave, "Panels", "Concrete", 4f), Is.EqualTo(1f / 3f).Within(0.01f));
            var drawn = FieldPreview.Of(Find("Panels"));
            Assert.That(drawn.BreakingLast.Select(m => drawn.ShareOf(m) >= 1f), Is.Ordered, "what breaks is drawn over the rest");
            Assert.That(drawn.Text("Panels"), Does.Match("2 of [0-9]+ parts break"));
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length, Is.EqualTo(objects), "nothing is added to the scene");
            FieldPreview.Drop();
            Assert.That(Resources.FindObjectsOfTypeAll<GameObject>().Any(go => go.name == "Rupture field preview"), Is.False, "nothing is left");

            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Steps(10);
            GameObject.Find("Wave").GetComponent<RuptureField>().Fire();
            yield return TestScene.Steps(260);
            var row = Find("Panels");
            Assert.That(Stands(row, "Glass"), Is.EqualTo(0f));
            Assert.That(Stands(row, "Brick"), Is.EqualTo(0f));
            Assert.That(Stands(row, "Concrete"), Is.EqualTo(1f));
            yield return new ExitPlayMode();
        }

        /// <summary>Weakened, loaded, heated and shaken parts show as well, by what each then has to carry.</summary>
        [Test]
        public void ThePreviewShowsWhatPartsCarry()
        {
            TestScene.WithGround();
            Frame("House", Vector3.right * 40f, true);       // (not at the origin: where it stands counts)
            static float Column(float seconds, System.Action<RuptureField> set)
            {
                var field = Field(Vector3.right * 40f, 12f, f => { f.fromStart = false; set(f); });
                float share = Share(field, "House", "Column 0 0", seconds);
                Object.DestroyImmediate(field.gameObject);
                return share;
            }

            float rest = Column(1f, f => f.forward = 1f);
            Assert.That(rest, Is.InRange(0.1f, 0.9f));
            Assert.That(Column(1f, f => f.load = 0.5f), Is.EqualTo(rest * 1.5f).Within(rest * 0.03f), "half as much again");
            Assert.That(Column(1f, f => f.weaken = 0.5f), Is.EqualTo(rest * 2f).Within(rest * 0.03f), "half as strong");
            Assert.That(Column(20f, f => f.temperature = 700f), Is.GreaterThan(rest * 1.1f), "hot steel is weaker");
            Assert.That(Column(8f, f => (f.shake, f.shakeRate) = (0.12f, 3f)), Is.GreaterThan(rest * 1.2f), "at the worst of an earthquake");
        }

        /// <summary>The Inspector shows the settings that do something as the others are: no size for a ball, no wave length without a wave.</summary>
        [Test]
        public void OnlySettingsThatDoSomethingAreShown()
        {
            TestScene.Empty();
            var field = Field(Vector3.zero, 10f, f => f.outward = 1f);
            string Hidden() => string.Join(" ", "radius size height core noiseSize noiseSpeed waveLength shakeRate".Split(' ').Where(name => !FieldRules.Shows(name, field)));
            Assert.That(Hidden(), Is.EqualTo("size height core noiseSize noiseSpeed waveLength shakeRate"), "a ball, as strong at its edge as in its middle");
            (field.shape, field.falloff, field.noise, field.waveSpeed, field.shake) = (FieldShape.Column, BlastFalloff.Even, 0.5f, 10f, 0.2f);
            Assert.That(Hidden(), Is.EqualTo("size"), "a column, uneven, with a wave that shakes");
            field.shape = FieldShape.Box;
            Assert.That(Hidden(), Is.EqualTo("radius height"), "a box");
            foreach (var setting in typeof(RuptureField).GetFields()) if (setting.Name is "outward" or "affects" or "fromStart") Assert.That(FieldRules.Shows(setting.Name, field), setting.Name);
        }

        /// <summary>The Inspector says in words what a field does as it is set, and what a number means at 0.</summary>
        [Test]
        public void TheInspectorSaysWhatAFieldDoes()
        {
            TestScene.Empty();
            var field = Field(Vector3.zero, 40f, f => (f.outward, f.fromStart) = (0f, false));
            Assert.That(FieldWords.Of(field), Is.EqualTo("It does nothing yet: give one of its effects a number."));
            FieldKinds.Shockwave(field);
            Assert.That(FieldWords.Of(field), Is.EqualTo("Once fired, a wave goes out from its middle, 40 m far at 60 m/s. It pushes loose things outward and up. Its damage breaks glass and brick and knocks concrete and timber parts loose."));
            (field.waveSpeed, field.lasts, field.delay, field.damage, field.fromStart, field.outward, field.lift) = (0f, 0f, 2f, 1f, true, -5f, 0f);
            Assert.That(FieldWords.Of(field), Is.EqualTo("From the start, after 2 s, it acts on all within 40 m until it is stopped. It pushes loose things inward. In a second its damage knocks glass parts loose."));
            field.radius = 0.15f;
            Assert.That(FieldWords.Of(field), Does.Contain("it acts on all within 15 cm until"), "a small one in centimetres");
            field.radius = 40f;
            (field.damage, field.weaken, field.load, field.temperature, field.shake) = (0f, 0.9f, 1f, 800f, 0.1f);
            Assert.That(FieldWords.Of(field), Does.EndWith("What stands loses 90% of its strength for good. What stands weighs 2 times as much. It heats things up to 800 \u00b0C. It shakes the ground, as a light earthquake does."));
            Assert.That(string.Join(", ", "outward lasts heaviest waveSpeed delay radius".Split(' ').Select(name => FieldRules.AtZero(name, field) ?? "-")), Is.EqualTo("off, until stopped, no limit, no wave, -, -"));
            field.waveSpeed = 10f;
            Assert.That(FieldRules.AtZero("lasts", field), Is.EqualTo("until it has passed"));
        }

        /// <summary>What the words say of a material is what the ready-made one takes, and what the field really does to it.</summary>
        [Test]
        public void TheWordsKnowTheMaterials()
        {
            foreach (var (name, breaks) in FieldWords.Materials)
            {
                var material = BreakableBuildingBaker.Preset(char.ToUpperInvariant(name[0]) + name[1..]);
                Assert.That(material.shatterEnergy, Is.EqualTo(breaks * 1000f).Within(1f), name);
            }
        }

        /// <summary>A building that is not baked yet is found where a field reaches it.</summary>
        [Test]
        public void ABuildingThatIsNotBakedIsFound()
        {
            TestScene.Empty();
            var building = new GameObject("House").AddComponent<BreakableBuilding>();
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(building.transform, false);
            wall.transform.position = Vector3.right * 10f;
            Assert.That(FieldPreview.Reaches(Field(Vector3.zero, 12f, f => f.damage = 1f), building), Is.True);
            Assert.That(FieldPreview.Reaches(Field(Vector3.zero, 5f, f => f.damage = 1f), building), Is.False);
        }

        /// <summary>The ready-made fields of the menu do something and wait until they are fired. What a field lacks is found, and Strain switched on with one click.</summary>
        [Test]
        public void TheSceneCheckFindsWhatAFieldLacks()
        {
            TestScene.Empty();
            foreach (string kind in new[] { "Shockwave", "Earthquake", "Gust", "Weak Zone", "Hold in Mid-Air" })
            {
                Assert.That(EditorApplication.ExecuteMenuItem("GameObject/Rupture/Field/" + kind), Is.True, kind);
                Assert.That(Selection.activeGameObject.GetComponent<RuptureField>().fromStart, Is.False, kind);
                Assert.That(RuptureChecker.Check(), Is.Empty, kind);
                Object.DestroyImmediate(Selection.activeGameObject);
            }

            Frame("House", Vector3.zero, false);
            Field(Vector3.zero, 10f, f => f.shape = FieldShape.Path);
            var brief = Field(Vector3.zero, 10f, f => (f.shake, f.waveSpeed) = (0.2f, 60f));
            var found = RuptureChecker.Check();
            Assert.That(found.Exists(f => !f.Error && f.Message.Contains("every effect of this Rupture Field is at 0")));
            Assert.That(found.Exists(f => f.Error && f.Message.Contains("it has no points")));
            found.Find(f => f.Message.Contains("before the ground has gone to and fro once")).Fix();
            Assert.That((brief.waveLength, brief.lasts), Is.EqualTo((0f, 12f)));
            var strain = found.Find(f => f.Message.Contains("its Strain is off"));
            Assert.That(strain, Is.Not.Null);
            strain.Fix();
            Assert.That(Find("House").strain, Is.True);
            Assert.That(RuptureChecker.Check().Exists(f => f.Message.Contains("its Strain is off")), Is.False);
        }
    }
}
