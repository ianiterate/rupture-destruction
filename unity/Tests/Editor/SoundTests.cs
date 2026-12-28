using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>The sounds of what breaks go where the game's other sounds go.</summary>
    public class SoundTests
    {
        const string Mixer = "Assets/RuptureTest_Mixer.mixer";

        [TearDown]
        public void RemoveMixer() => AssetDatabase.DeleteAsset(Mixer);

        [UnityTest]
        public IEnumerator EverySoundPlaysThroughTheGroupItIsGiven()
        {
            TestScene.Empty();
            // (Unity's own way to make a mixer is not public.)
            var maker = typeof(AudioImporter).Assembly.GetType("UnityEditor.Audio.AudioMixerController").GetMethod("CreateMixerControllerAtPath", BindingFlags.Static | BindingFlags.Public);
            maker.Invoke(null, new object[] { Mixer });
            yield return new EnterPlayMode();
            var effects = AssetDatabase.LoadAllAssetsAtPath(Mixer).OfType<AudioMixerGroup>().First();
            var sound = new GameObject("Sound").AddComponent<RuptureSound>();
            sound.breaking = new[] { AudioClip.Create("crack", 4410, 1, 44100, false) };
            sound.gap = 0f;
            // (Which voice plays a sound does not matter: with the project's audio off the first is free again at once.)
            bool Grouped() => sound.GetComponentsInChildren<AudioSource>().Any(voice => voice.outputAudioMixerGroup == effects);
            TestScene.Breakable(Vector3.zero).Break(Vector3.zero, Vector3.zero);
            Assert.That(sound.Played, Is.EqualTo(1));
            Assert.That(Grouped(), Is.False, "none given: straight");
            sound.output = effects;
            TestScene.Breakable(Vector3.right * 9f).Break(Vector3.right * 9f, Vector3.zero);
            Assert.That(sound.Played, Is.EqualTo(2));
            Assert.That(Grouped());
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatBreaksIsHeardByWhatItIsMadeOf()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            AudioClip crack = AudioClip.Create("crack", 4410, 1, 44100, false), tinkle = AudioClip.Create("tinkle", 4410, 1, 44100, false);
            var sound = new GameObject("Sound").AddComponent<RuptureSound>();
            sound.breaking = new[] { crack };
            sound.gap = 0f;
            var glass = RuptureMaterial.CreateConcrete();
            bool Heard(AudioClip clip) => sound.GetComponentsInChildren<AudioSource>().Any(voice => voice.clip == clip);
            RuptureEvents.RaiseFractured(Vector3.zero, 1f, glass, 1f);
            Assert.That(Heard(crack), "none of its own: those of the component");
            Assert.That(Heard(tinkle), Is.False);
            glass.sounds = new[] { tinkle };
            RuptureEvents.RaiseFractured(Vector3.zero, 1f, glass, 1f);
            Assert.That(sound.Played, Is.EqualTo(2));
            Assert.That(Heard(tinkle), "its own come first");
            yield return new ExitPlayMode();
        }
    }
}
