using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>
    /// The Editor can start play without loading the scripts anew (Enter Play Mode Options), which is quicker and keeps
    /// everything static as it was. Nothing of one play may reach the next through that.
    /// </summary>
    public class PlayAgainTests
    {
        bool on;
        EnterPlayModeOptions options;

        [SetUp]
        public void KeepTheScripts()
        {
            on = EditorSettings.enterPlayModeOptionsEnabled;
            options = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        }

        [TearDown]
        public void AsTheProjectHadIt()
        {
            EditorSettings.enterPlayModeOptions = options;
            EditorSettings.enterPlayModeOptionsEnabled = on;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator NothingOfOnePlayReachesTheNext()
        {
            TestScene.WithGround();
            TestScene.Breakable(Vector3.up * 0.5f, cutAhead: true);
            new GameObject("Dust").AddComponent<RuptureDust>();
            new GameObject("Recorder").AddComponent<RuptureRecorder>();
            yield return new EnterPlayMode(false);
            yield return UntilCut();
            var first = Statics();
            int heard = 0;
            RuptureEvents.Fractured += (_, _, _, _) => heard++;
            RuptureEvents.Exploded += (_, _, _) => heard++;
            RuptureEvents.Struck += (_, _) => heard++;
            BakedBuilding.MaxBodies = 7;
            BakedBuilding.MaxSettled = 7;
            BakedBuilding.CoarseAbove = 7;
            BakedBuilding.SinkTime = 7f;
            BakedBuilding.MaxThrow = 7f;
            BakedBuilding.MaxThrowMass = 7f;
            RuptureManager.VehicleLayerName = "Seven";
            RupturePerf.Enabled = false;
            var recorder = Object.FindAnyObjectByType<RuptureRecorder>();
            recorder.Record();
            RuptureBlast.At(Vector3.up, 5e6f);
            yield return TestScene.Frames(20);
            Assert.That(heard, Is.GreaterThan(1), "the listeners of the first play heard its blast");
            yield return new ExitPlayMode();

            yield return new EnterPlayMode(false);
            yield return UntilCut();
            var second = Statics();
            heard = 0;
            var different = first.Keys.Where(k => !second.TryGetValue(k, out string now) || now != first[k])
                .Select(k => $"{k}: {first[k]}, then {second.GetValueOrDefault(k)}").ToList();
            Assert.That(different, Is.Empty, "what is static is as it was at the start of the first play");
            RuptureBlast.At(Vector3.up, 5e6f);
            yield return TestScene.Frames(3);
            Assert.That(heard, Is.Zero, "the listeners of the first play hear nothing of the second");
            yield return new ExitPlayMode();
        }

        // (It is cut beside the game, and then its pieces are made ahead: how far that is when a play has begun is not the same twice.)
        static IEnumerator UntilCut()
        {
            var one = Object.FindAnyObjectByType<BreakableObject>();
            for (int i = 0; i < 1000 && !one.PiecesWait; i++) yield return null;
            Assert.That(one.IsReady, "it is cut");
            Assert.That(ReadyPieces.Waiting, Is.GreaterThan(0), "and its pieces are made ahead");
        }

        // What every static field of the package holds that can hold something else: a number or text itself, of a list
        // how many are in it, of anything else whether it is there.
        static Dictionary<string, string> Statics()
        {
            var found = new Dictionary<string, string>();
            foreach (var type in typeof(BreakableObject).Assembly.GetTypes())
            {
                if (type.ContainsGenericParameters || type.Name.StartsWith('<')) continue;
                foreach (var field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    // (Room that grows as it is needed, and what each thread has for itself, says nothing about a play.)
                    if (!field.IsLiteral && !field.FieldType.IsArray && !field.IsDefined(typeof(System.ThreadStaticAttribute), false)) Note(found, type.Name + "." + field.Name, field.GetValue(null));
                }
            }

            return found;
        }

        // (Of a list of a kind of our own: what is in that.)
        static void Note(Dictionary<string, string> found, string name, object value)
        {
            // (When its pieces were made ahead is not the same twice either.)
            found[name] = name is "ReadyPieces.frame" or "ReadyPieces.switchedOnAt" ? "a moment" : Describe(value);
            if (value == null || value is Object || value.GetType().IsEnum || value.GetType().Assembly != typeof(BreakableObject).Assembly) return;
            foreach (var inside in value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (!inside.FieldType.IsArray) found[$"{name}.{inside.Name}"] = Describe(inside.GetValue(value));
        }

        static string Describe(object value) => value switch
        {
            null => "nothing",
            Object unity => unity ? "something" : "nothing",
            string text => text,
            System.Delegate listeners => $"{listeners.GetInvocationList().Length} listeners",
            ICollection list => $"{list.Count} in it",
            _ => value.GetType().IsValueType ? value.ToString() : "something",
        };
    }
}
