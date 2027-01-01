using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>
    /// What is cut from an object has the object's settings. Every setting there is gets another value here, so a new one that
    /// nobody hands on fails the test until it is, or stands in the list of those a part has of its own.
    /// </summary>
    public class PartSettingsTests
    {
        static readonly string[] Own =
        {
            nameof(BreakableObject.pieces), nameof(BreakableObject.clusters),                                        // its share of them
            nameof(BreakableObject.closeHoles), nameof(BreakableObject.sheetThickness), nameof(BreakableObject.shell),   // it is solid
            nameof(BreakableObject.skinnedCut), nameof(BreakableObject.followBones),                                 // it has no bones
            nameof(BreakableObject.focus), nameof(BreakableObject.focusStrength),                                    // it breaks round the blow
            nameof(BreakableObject.baked), nameof(BreakableObject.brokenVersions), nameof(BreakableObject.cutTogether),  // these are of the whole
            nameof(BreakableObject.keepSurface), nameof(BreakableObject.insides),                                    // these go with its surface
            nameof(BreakableObject.breakRegion), nameof(BreakableObject.points), nameof(BreakableObject.slices),     // at its real size: see below
            nameof(BreakableObject.fixedTo),                                                                          // what is cut loose hangs on nothing
        };

        [UnityTest, Timeout(300000)]
        public IEnumerator APartHasTheSettingsOfWhatItWasSlicedFrom()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var whole = TestScene.Breakable(Vector3.zero);
            whole.transform.localScale = new Vector3(2f, 1f, 1f);
            var settings = typeof(BreakableObject).GetFields(BindingFlags.Instance | BindingFlags.Public)
                .Where(f => !f.IsNotSerialized && !Own.Contains(f.Name)).ToList();
            foreach (var setting in settings) setting.SetValue(whole, Other(setting.GetValue(whole), setting.FieldType));
            whole.pieces = 40;
            whole.clusters = 10;
            whole.breakRegion = new Bounds(new Vector3(0.25f, 0f, 0f), new Vector3(0.5f, 1f, 1f));
            whole.points = new List<Vector3> { new(0.25f, 0.1f, 0f) };
            whole.slices = new List<Pose> { new(new Vector3(0.25f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f)) };
            var parts = whole.Slice(new Plane(Vector3.up, new Vector3(0f, 0.25f, 0f)));
            Assert.That(parts.Count, Is.EqualTo(2));
            foreach (var part in parts)
            {
                var lost = settings.Where(s => !Equals(s.GetValue(part), s.GetValue(whole))).Select(s => $"{s.Name}: {s.GetValue(whole)}, but {s.GetValue(part)} on the part");
                Assert.That(lost, Is.Empty);
                float share = part.Volume / whole.Volume;
                Assert.That(part.pieces, Is.EqualTo(Mathf.RoundToInt(40f * share)));
                Assert.That(part.clusters, Is.EqualTo(Mathf.RoundToInt(10f * share)));
                Assert.That(part.breakRegion, Is.EqualTo(new Bounds(new Vector3(0.5f, 0f, 0f), Vector3.one)), "the region is where it was, at real size");
                Assert.That(part.points[0], Is.EqualTo(new Vector3(0.5f, 0.1f, 0f)));
                Assert.That(part.slices[0].position, Is.EqualTo(new Vector3(0.5f, 0f, 0f)));
            }
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator APartBreaksAlongThePlanesOfTheWhole()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var whole = TestScene.Breakable(Vector3.zero);
            whole.ownStyle = true;
            whole.style.pattern = FracturePattern.Slices;
            whole.slices = new List<Pose> { new(new Vector3(0.2f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f)), new(new Vector3(-0.2f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f)) };
            var parts = whole.Slice(new Plane(Vector3.up, Vector3.zero));
            parts[0].Break(Vector3.zero, Vector3.zero);
            Assert.That(parts[0].Pieces.Count, Is.EqualTo(3));
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ABreakThatGoesWrongDoesNotStopTheClockForTheNext()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            new GameObject("Manager").AddComponent<RuptureManager>().breakBudget = 1f;
            yield return null;
            var whole = TestScene.Breakable(Vector3.zero);
            whole.Sliced += (_, _) => throw new System.InvalidOperationException("a listener that fails");
            Assert.That(() => whole.Slice(new Plane(Vector3.up, Vector3.zero)), Throws.InvalidOperationException);
            yield return TestScene.Frames(3);
            Assert.That(RuptureManager.CanBreakNow, Is.True);
            yield return new ExitPlayMode();
        }

        // A material's style and the settings of a cut have many settings in common, so that a game can cut without a material:
        // each begins at the same value, within the same limits, and a style hands every one of them on.
        [Test]
        public void AStyleHandsOnEverySettingItSharesWithACut()
        {
            var shared = typeof(FractureStyle).GetFields(BindingFlags.Instance | BindingFlags.Public)
                .Select(own => (own, other: typeof(FractureSettings).GetField(own.Name))).Where(f => f.other != null).ToList();
            Assert.That(shared.Count, Is.GreaterThanOrEqualTo(16));
            FractureStyle style = new(), changed = new();
            var settings = new FractureSettings();
            foreach (var (own, other) in shared)
            {
                Assert.That(other.GetValue(settings), Is.EqualTo(own.GetValue(style)), own.Name + " begins the same");
                UnityEngine.RangeAttribute range = own.GetCustomAttribute<UnityEngine.RangeAttribute>(), otherRange = other.GetCustomAttribute<UnityEngine.RangeAttribute>();
                if (range != null && otherRange != null) Assert.That((otherRange.min, otherRange.max), Is.EqualTo((range.min, range.max)), own.Name + " has the same limits");
                own.SetValue(changed, Other(own.GetValue(style), own.FieldType));
            }

            settings = changed.ToSettings(new Bounds(Vector3.zero, Vector3.one));
            foreach (var (own, other) in shared) Assert.That(other.GetValue(settings), Is.EqualTo(own.GetValue(changed)), own.Name + " is handed on");
        }

        // Another value than the one given.
        static object Other(object now, System.Type kind)
        {
            if (kind == typeof(bool)) return !(bool)now;
            if (kind == typeof(int)) return (int)now + 1;
            if (kind == typeof(float)) return (float)now + 0.125f;
            if (kind == typeof(LayerMask)) return (LayerMask)(((LayerMask)now).value & ~2);
            if (kind == typeof(Rect)) return new Rect(0.1f, 0.2f, 0.3f, 0.4f);
            if (kind == typeof(Vector3)) return (Vector3)now + Vector3.one;
            if (kind.IsEnum) return System.Enum.GetValues(kind).Cast<object>().First(v => !v.Equals(now));
            if (typeof(ScriptableObject).IsAssignableFrom(kind)) return ScriptableObject.CreateInstance(kind);
            if (kind == typeof(Material)) return new Material(Shader.Find("Sprites/Default"));
            if (kind == typeof(FractureStyle)) return new FractureStyle();
            throw new System.NotSupportedException($"say here what another {kind.Name} is");
        }
    }
}
