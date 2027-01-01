using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Showcase;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Rupture.Tests
{
    /// <content>What went wrong in a browser once: walking stopped, and a sharp screen was drawn in full.</content>
    public partial class ShowcaseTests
    {
        // What a player's panel sends for a key that is held: with nothing in focus it goes to the very top of it. (Without a window none is sent, so the test does.)
        static void Navigate(VisualElement top, NavigationMoveEvent.Direction way)
        {
            using var pressed = NavigationMoveEvent.GetPooled(way);
            pressed.target = top;
            top.SendEvent(pressed);
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator WalkingGoesOnForAsLongAsTheKeyIsHeld([Values(false, true)] bool aims)
        {
            yield return new EnterPlayMode();
            yield return Open();
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keys = InputSystem.AddDevice<Keyboard>();
            keys.MakeCurrent();
            made.Go(Chapters.All.Count - 1, false);
            yield return Frames(5);
            if (aims) made.Catch(true);
            var top = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.panel.visualTree;
            var walker = made.Now.Walker;
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W));
            yield return Frames(5);
            for (int step = 0; step < 6; step++)
            {
                foreach (var way in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Right }) Navigate(top, way);
                var from = walker.Sight.position;
                yield return Frames(10);
                Assert.That(made.Overlay.IsTyping, Is.False, "a held key picks no field to type in");
                Assert.That(Vector3.Distance(walker.Sight.position, from), Is.GreaterThan(0.2f), $"W still walks on after {step + 1} times");
            }

            InputSystem.QueueStateEvent(keys, default(KeyboardState));
            if (aims) made.Catch(false);
            NothingWrong("the range");
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator ABrowserDrawsNoMoreThanALaptopKeepsUpWith()
        {
            yield return new EnterPlayMode();
            yield return Open();
            made.Go(Chapters.All.Count - 1, false);
            yield return Frames(5);
            var eye = Object.FindAnyObjectByType<Camera>();
            var before = made.Choices.Picture;
            var screen = new RenderTexture(3456, 2160, 24);     // a laptop's
            try
            {
                Choices.Browser = true;
                made.Choices.Picture = Picture.Medium;          // as a browser begins
                eye.targetTexture = screen;
                eye.Render();
                var how = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                Assert.That(how.renderScale * how.renderScale * screen.width * screen.height, Is.LessThan(2e6f), "pixels that are drawn");
                Assert.That(Object.FindObjectsByType<Light>().Count(one => one.isActiveAndEnabled && one.shadows != LightShadows.None), Is.LessThanOrEqualTo(1), "lamps that cast shadows");
                Assert.That(Touches(how).Any(one => one.isActive), Is.False, "nothing is drawn once more for the contact shadows");
            }
            finally
            {
                // (They are a file of the project.)
                foreach (var one in Touches((UniversalRenderPipelineAsset)QualitySettings.renderPipeline)) one.SetActive(true);
                eye.targetTexture = null;
                screen.Release();
                Choices.Browser = false;
                made.Choices.Picture = before;
            }
        }

        static System.Collections.Generic.IEnumerable<ScriptableRendererFeature> Touches(UniversalRenderPipelineAsset how)
            => how.rendererDataList.ToArray().SelectMany(one => one.rendererFeatures).Where(one => one is ScreenSpaceAmbientOcclusion);
    }
}
