using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Showcase;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>
    /// The showcase: it starts, everything in it can be used, and it has every option there is, with what it does. (Only in a project that has
    /// the sample and says so: RUPTURE_SHOWCASE among its scripting symbols.)
    /// </summary>
    public partial class ShowcaseTests
    {
        // What a chapter uses, and what is not for one: there is nothing to turn while it plays.
        static readonly HashSet<string> notShown = new()
        {
            nameof(RuptureProjectile),      // the ball, the rifle and the dozer have its settings among their own
            "BreakableBuilding",            // read as a building is baked, in the editor
            "BreakableElement",             // the same
            nameof(BreakableLayers),        // read as the game starts: its layers are Breakable Objects from then on
            nameof(RuptureWorld),           // gives a level a physics world of its own, all of it or none
            "RuptureBenchmark",             // measures a building, in a scene of its own
        };

        static readonly string[] inAssets = { "Assets" };

        readonly List<string> wrong = new();
        Showcase.Showcase made;

        [UnityTearDown]
        public IEnumerator Leave()
        {
            Application.logMessageReceived -= Heard;
            Time.captureDeltaTime = 0f;
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        void Heard(string says, string where, LogType kind)
        {
            if (kind is LogType.Error or LogType.Exception or LogType.Assert) wrong.Add(says);
        }

        [SetUp]
        public void Load() => EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Showcase t:Scene", inAssets)[0]));

        // Its first chapter, by way of the title as a player comes to it. (Each test starts the game itself: what waits for this is forgotten when that begins.)
        IEnumerator Open()
        {
            wrong.Clear();
            Application.logMessageReceived += Heard;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return null;
            made = Object.FindAnyObjectByType<Showcase.Showcase>();
            for (int i = 0; i < 100000 && !made.Overlay.Title.IsReady; i++) yield return null;
            Assert.That(made.Overlay.Title.IsReady, "the hall is furnished behind the title");
            made.Turn("enter");
            yield return Frames(3);
            Assert.That(made.Now, Is.Not.Null, "it is in a chapter");
        }

        static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        void NothingWrong(string where) => Assert.That(wrong, Is.Empty, where);

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator EveryToolAndEveryButtonWorksInEveryChapter()
        {
            yield return new EnterPlayMode();
            yield return Open();
            for (int i = 0; i < Chapters.All.Count; i++)
            {
                made.Go(i, false);
                yield return Frames(3);
                string where = Chapters.All[i].Name;
                Assert.That(made.Now.Subjects.Count > 0 && made.Tools.Hand.Count > 0, $"{where} has options and tools");
                foreach (var tool in made.Tools.Hand.ToArray())
                {
                    made.Tools.Take(tool.Title);
                    yield return Frames(2);
                    made.Tools.Press(made.Now.transform.TransformPoint(made.Now.View.At));
                    yield return Frames(30);
                    made.Tools.Let();
                    yield return Frames(40);
                    NothingWrong($"{where}, {tool.Title}");
                }

                foreach (var deed in made.Now.Deeds)
                {
                    deed.Do();
                    yield return Frames(60);
                    NothingWrong($"{where}, {deed.Name}");
                }

                made.Times.PutBack();
                yield return Frames(3);
                foreach (var one in made.Now.Buildings) Assert.That(one.StandingShare, Is.GreaterThan(0.999f), $"{where}: {one.name} stands again");
                NothingWrong($"{where} is put back");
            }
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator EveryOptionIsInItAndSaysWhatItDoes()
        {
            yield return new EnterPlayMode();
            yield return Open();
            var shown = new HashSet<string>();
            var amiss = new List<string>();
            for (int i = 0; i < Chapters.All.Count; i++)
            {
                made.Go(i, false);
                yield return Frames(2);
                foreach (var one in made.Now.Subjects.Concat(made.Tools.Hand.Select(tool => tool.Subject)))
                {
                    string where = $"{Chapters.All[i].Name}, {one.Title}";
                    for (var kind = one.Of.GetType(); kind != null; kind = kind.BaseType) shown.Add(kind.Name);
                    Say(amiss, $"{where}: nothing is said of", one.Options.Where(option => string.IsNullOrWhiteSpace(option.Says)).Select(option => option.Name));
                    Say(amiss, $"{where}: moved before anyone touched it:", one.Options.Where(option => option.IsMoved).Select(option => option.Name));
                    Say(amiss, $"{where}: it has no", one.First.Where(name => one.Named(name) == null));
                    Say(amiss, $"{where}: seen at once and does nothing:", one.Main.Where(option => !option.Does).Select(option => option.Name));
                }
            }

            var kinds = typeof(BreakableObject).Assembly.GetTypes().Where(one => one.IsPublic && !one.IsAbstract && typeof(MonoBehaviour).IsAssignableFrom(one)
                && one.GetCustomAttributes(typeof(AddComponentMenu), false).Cast<AddComponentMenu>().Any(menu => menu.componentMenu.StartsWith("Rupture/", System.StringComparison.Ordinal)));
            Say(amiss, "no chapter has", kinds.Select(one => one.Name).Where(name => !shown.Contains(name) && !notShown.Contains(name)));
            Assert.That(amiss, Is.Empty, string.Join("\n", amiss));
        }

        static void Say(List<string> amiss, string what, IEnumerable<string> names)
        {
            string all = string.Join(", ", names);
            if (all.Length > 0) amiss.Add($"{what} {all}");
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator TheRangeIsWalkedWithTheMouseAndTheKeys()
        {
            yield return new EnterPlayMode();
            yield return Open();
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var mouse = InputSystem.AddDevice<Mouse>();
            var keys = InputSystem.AddDevice<Keyboard>();
            mouse.MakeCurrent();
            keys.MakeCurrent();
            made.Go(Chapters.All.Count - 1, false);
            yield return Frames(5);
            var walker = made.Now.Walker;
            Assert.That(walker, Is.Not.Null);
            var begun = walker.Sight;
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W));
            yield return Frames(50);
            InputSystem.QueueStateEvent(keys, default(KeyboardState));
            Assert.That(Vector3.Dot(walker.Sight.position - begun.position, begun.forward), Is.GreaterThan(1f), "W walks on");
            var middle = new Vector2(Screen.width, Screen.height) * 0.5f;
            yield return Click(mouse, middle);
            Assert.That(made.Caught, "a click takes hold of the mouse");
            Assert.That(Object.FindObjectsByType<RuptureProjectile>(), Is.Empty, "and fires nothing");
            var looked = walker.Sight.rotation;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = middle, delta = new Vector2(200f, 0f) });
            yield return Frames(5);
            Assert.That(Quaternion.Angle(looked, walker.Sight.rotation), Is.GreaterThan(5f), "the mouse turns the head");
            yield return Click(mouse, middle);
            Assert.That(Object.FindObjectsByType<RuptureProjectile>(), Is.Not.Empty, "the next click fires");
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Digit2));
            yield return Frames(3);
            Assert.That(made.Tools.Now.Title, Is.EqualTo("Cannon"));
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Escape));
            yield return Frames(3);
            Assert.That(made.Caught, Is.False, "Escape lets the mouse go");
            Assert.That(made.Overlay.Menu.Open, Is.False, "and only that");
            NothingWrong("the range");
        }

        static IEnumerator Click(Mouse mouse, Vector2 at)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
            yield return Frames(3);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return Frames(3);
        }
    }
}
