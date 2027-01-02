using NUnit.Framework;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>The scene check finds set-ups that will not break as meant, and fixes the simple ones.</summary>
    public class CheckerTests
    {
        [Test]
        public void AHealthySceneHasNoFindingsAndMistakesAreFoundAndFixed()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.AddComponent<BreakableObject>();
            Assert.That(RuptureChecker.Check(), Is.Empty, "a cube with a Breakable Object is fine as it is");

            GameObjectUtility.SetStaticEditorFlags(cube, StaticEditorFlags.BatchingStatic);
            var found = RuptureChecker.Check();
            Assert.That(found.Count, Is.EqualTo(1));
            Assert.That(found[0].Error);
            Assert.That(found[0].Message, Does.Contain("Batching Static"));
            Assert.That(found[0].About, Is.EqualTo(cube.GetComponent<BreakableObject>()));
            found[0].Fix();
            Assert.That(RuptureChecker.Check(), Is.Empty, "fixed with its button");

            Object.DestroyImmediate(cube.GetComponent<Collider>());
            Assert.That(RuptureChecker.Check().Exists(f => f.Message.Contains("no collider")));
            Object.DestroyImmediate(cube);

            SampleBuilding.Create(Vector3.zero);
            new GameObject("Blade").AddComponent<RuptureBlade>();
            new GameObject("Bomb").AddComponent<RuptureBomb>().energy = 0f;
            new GameObject("Box").AddComponent<RuptureFoundation>().transform.position = new Vector3(500f, 0f, 0f);
            found = RuptureChecker.Check();
            Assert.That(found.Exists(f => f.Error && f.Message.Contains("not baked")), "an unbaked building");
            Assert.That(found.Exists(f => f.Error && f.Message.Contains("needs a collider")), "a blade with no collider");
            Assert.That(found.Exists(f => f.Error && f.Message.Contains("no energy")), "a bomb with no energy");
            Assert.That(found.Exists(f => !f.Error && f.Message.Contains("holds nothing")), "a foundation box round nothing");
            Assert.That(found.FindIndex(f => !f.Error), Is.GreaterThan(found.FindLastIndex(f => f.Error)), "errors come first");
        }

        [Test]
        public void AFoundationBoxThatReachesIntoTheNeighbourIsNamed()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            static BreakableObject Slab(string name, float x, float wide)
            {
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = name;
                slab.transform.position = new Vector3(x, 1.5f, 0f);
                slab.transform.localScale = new Vector3(wide, 3f, 0.25f);
                return slab.AddComponent<BreakableObject>();
            }

            Slab("Wall", 0f, 4f);
            var door = Slab("Door", 2.5f, 1f);
            var box = new GameObject("Hinges").AddComponent<RuptureFoundation>();
            box.transform.SetParent(door.transform, false);     // (Where it hangs makes no difference.)
            RuptureFinding Said() => RuptureChecker.Check().Find(f => f.About == box);
            void Put(float x, float z)
            {
                box.transform.position = new Vector3(x, 1f, z);
                box.transform.localScale = new Vector3(0.4f, 0.1f, 1f);
            }

            Put(2f, 0f);
            Assert.That(Said()?.Message, Does.Contain("2 breakable objects").And.Contain("Wall").And.Contain("Door"));
            Put(2.4f, 0f);
            Assert.That(Said(), Is.Null, "it is in the door alone");
            Put(0.8f, 0f);
            Assert.That(Said(), Is.Null, "in the wall, far from its corners and its middle: it holds something");
            Put(20f, 0f);
            Assert.That(Said()?.Message, Does.Contain("holds nothing"));
        }

        [Test]
        public void MorePiecesThanAreMadeAheadAreNamed()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var manager = new GameObject("Manager").AddComponent<RuptureManager>();
            for (int i = 0; i < 4; i++)
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube).AddComponent<BreakableObject>();
                wall.pieces = 400;
                wall.pieceLife = 5f;
            }

            static bool Found() => RuptureChecker.Check().Exists(f => f.Message.Contains("about 1600 pieces") && f.Message.Contains("Pieces Ahead"));
            Assert.That(Found(), Is.False, "they fit");
            manager.piecesAhead = 1000;
            Assert.That(Found());
            manager.piecesAhead = 0;
            Assert.That(Found(), Is.False, "none is meant to be made ahead");
            // (A wall of brick has a piece for each brick, whatever Pieces says: four of these do not fit.)
            manager.piecesAhead = 3000;
            foreach (var wall in Object.FindObjectsByType<BreakableObject>())
            {
                wall.transform.localScale = new Vector3(4f, 3f, 0.25f);
                wall.material = BreakableBuildingBaker.Preset("Brick");
                wall.ownStyle = true;
                wall.style.pattern = FracturePattern.Bricks;
                Assert.That(wall.Pattern.PiecesInAll, Is.InRange(700, 1000));
            }

            Assert.That(RuptureChecker.Check().Exists(f => f.Message.Contains("only 3000 are made before")), "four brick walls do not");
        }

        [Test]
        public void DecorationIsFineOnABuildingAndOnAnObjectAndNowhereElse()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var icing = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            icing.name = "Icing";
            icing.AddComponent<BreakableDecoration>();
            static string Said() => string.Join("\n", RuptureChecker.Check().ConvertAll(f => f.Message).FindAll(m => m.StartsWith("Icing", System.StringComparison.Ordinal) || m.StartsWith("Cake", System.StringComparison.Ordinal)));
            Assert.That(Said(), Does.Contain("inside a Breakable Building or below a Breakable Object"), "on nothing that breaks");

            var cake = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cake.name = "Cake";
            cake.AddComponent<BreakableObject>();
            icing.transform.SetParent(cake.transform, false);
            Assert.That(Said(), Is.Empty, "below a Breakable Object");

            cake.AddComponent<BreakableDecoration>();
            Object.DestroyImmediate(icing);
            Assert.That(Said(), Does.Contain("no mesh"), "an object is not its own decoration");
            Object.DestroyImmediate(cake);

            var building = SampleBuilding.Create(Vector3.zero);
            icing = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            icing.name = "Icing";
            icing.AddComponent<BreakableDecoration>();
            icing.transform.SetParent(building.transform, false);
            Assert.That(Said(), Is.Empty, "in a building");
        }

        [Test]
        public void AUnitIsReadFromATooltip()
        {
            Assert.That(Rupture.Editor.RuptureGUI.UnitOf("How far it reaches, m."), Is.EqualTo("m"));
            Assert.That(Rupture.Editor.RuptureGUI.UnitOf("The blast's energy, J: a hand grenade is about 0.5 MJ."), Is.EqualTo("J"));
            Assert.That(Rupture.Editor.RuptureGUI.UnitOf("The time before it starts working, seconds."), Is.EqualTo("s"));
            Assert.That(Rupture.Editor.RuptureGUI.UnitOf("Breaks smaller than this (m3) make no sound."), Is.EqualTo("m\u00b3"));
            Assert.That(Rupture.Editor.RuptureGUI.UnitOf("How hard it lifts, m/s2 (gravity is 9.8)."), Is.EqualTo("m/s\u00b2"));
            Assert.That(Rupture.Editor.RuptureGUI.UnitOf("How hot it is, degrees C. Steel softens from 400."), Is.EqualTo("\u00b0C"));
            Assert.That(Rupture.Editor.RuptureGUI.UnitOf("How fast the gusts change."), Is.Null);
        }
    }
}
