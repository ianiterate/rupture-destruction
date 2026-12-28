using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>How unlike each other alike columns are: not at all where a player has to reason about them, and by default as they always were.</summary>
    public class UnevenTests : BakingTests
    {
        const string SlabPath = "Assets/__RuptureTest_EvenSlab.asset";
        const int Columns = 8, Sides = 64;
        const float High = 3f, Thick = 0.4f, Radius = 4f;

        [TearDown]
        public void RemoveSlab() => AssetDatabase.DeleteAsset(SlabPath);

        // The slab, kept whole, and columns 1 to 8 as they were before there was such a setting (written down from commit 4fe8b57).
        // (But for what is left standing of the columns that are gone, under 0.004: how that carries itself has changed since, with the faces of its pieces.)
        static readonly float[] WholeBefore = { 0.502516866f, 0.362318844f, 0.351108909f, 0.340570986f, 0.319936931f, 0.321286082f, 0.336065114f, 0.33208999f, 0.325403512f };
        static readonly float[] Without12Before = { 0.446682513f, 0.0029603804f, 0.00282079959f, 0.434580922f, 0.408251107f, 0.409972668f, 0.428831279f, 0.423758835f, 0.415226668f };
        static readonly float[] Without78Before = { 0.446682364f, 0.462331951f, 0.4480277f, 0.434580922f, 0.408251107f, 0.409972668f, 0.428831279f, 0.00258375215f, 0.00268726097f };

        static Mesh Disc(float radius, float thick)
        {
            var v = new List<Vector3>();
            Vector3 At(int i, float y) => new(radius * Mathf.Cos(i * 2f * Mathf.PI / Sides), y, radius * Mathf.Sin(i * 2f * Mathf.PI / Sides));
            float h = thick * 0.5f;
            for (int i = 0; i < Sides; i++)
            {
                Vector3 a = At(i, -h), b = At((i + 1) % Sides, -h), c = At(i, h), d = At((i + 1) % Sides, h);
                v.AddRange(new[] { a, c, d, a, d, b, new Vector3(0f, h, 0f), d, c, new Vector3(0f, -h, 0f), a, b });
            }
            var mesh = new Mesh { name = "Slab" };
            mesh.SetVertices(v); mesh.SetTriangles(Enumerable.Range(0, v.Count).ToArray(), 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        static string NameOf(int column) => "Column " + column.ToString(CultureInfo.InvariantCulture);

        // Concrete that breaks in even wedges and rings. (In the usual uneven lumps a slab leans harder on one column than on
        // the next, whatever their strength: the weight goes the way its pieces touch.)
        static RuptureMaterial EvenSlab()
        {
            var material = Object.Instantiate(BreakableBuildingBaker.Preset("Concrete"));
            material.style = new FractureStyle { pattern = FracturePattern.Radial, axisMode = AxisMode.Thinnest, rays = 16, rings = 4, randomRays = 0f, randomRings = 0f, ringFocus = 0f };
            AssetDatabase.CreateAsset(material, SlabPath);
            return material;
        }

        // Eight equal columns in a ring under a round slab. Column 1 mirrors 8, 2 mirrors 7, and so on.
        static BakedBuilding Ring(float? uneven, bool wholeSlab)
        {
            TestScene.WithGround(100f, 100f);
            var root = new GameObject("Ring");
            for (int i = 1; i <= Columns; i++)
            {
                float a = (i - 0.5f) * 2f * Mathf.PI / Columns;
                var column = GameObject.CreatePrimitive(PrimitiveType.Cube);
                column.name = NameOf(i);
                column.transform.SetParent(root.transform, false);
                column.transform.localScale = new Vector3(0.5f, High, 0.5f);
                column.transform.localPosition = new Vector3(Radius * Mathf.Cos(a), High * 0.5f, Radius * Mathf.Sin(a));
            }
            var slab = new GameObject("Slab", typeof(MeshFilter), typeof(MeshRenderer));
            slab.transform.SetParent(root.transform, false);
            slab.transform.localPosition = new Vector3(0f, High + Thick * 0.5f, 0f);
            slab.GetComponent<MeshFilter>().sharedMesh = Disc(Radius + 0.8f, Thick);
            var element = slab.AddComponent<BreakableElement>();
            if (wholeSlab) element.cut = BreakableElement.CutMode.KeepWhole;
            else element.material = EvenSlab();
            var player = Bake(root);
            player.strain = true; player.bending = true;
            if (uneven.HasValue) player.uneven = uneven.Value;
            return player;
        }

        static int IndexOf(BakedBuilding building, int column) => System.Array.FindIndex(building.structure.elements, e => e.name == NameOf(column));

        static float[] Strains(BakedBuilding building)
        {
            var strains = new float[Columns + 1];
            for (int i = 1; i <= Columns; i++) strains[i] = building.strainer.TryStrainOf(IndexOf(building, i), out float carries) ? carries : -1f;
            strains[0] = building.strainer.TryStrainOf(System.Array.FindIndex(building.structure.elements, e => e.name == "Slab"), out float slab) ? slab : -1f;
            return strains;
        }

        static string Text(float[] strains) => string.Join(", ", strains.Select(s => s.ToString("G9", CultureInfo.InvariantCulture) + "f"));

        static void Take(BakedBuilding building, int column) => building.RemoveBox(building.transform.TransformPoint(building.structure.elements[IndexOf(building, column)].bounds.center), Quaternion.identity, new Vector3(0.25f, High * 0.5f - 0.3f, 0.25f));

        static IEnumerator Steps(int steps) { for (int i = 0; i < steps; i++) yield return null; }

        static void Same(float[] expected, float[] found, float within, string when)
        {
            for (int i = 0; i < expected.Length; i++) Assert.That(found[i], Is.EqualTo(expected[i]).Within(expected[i] * within), $"{(i == 0 ? "the slab" : NameOf(i))} {when}");
        }

        // Every column but those taken away is as strained as the one opposite in the mirror was.
        static void Mirrored(float[] without12, float[] without78)
        {
            for (int i = 3; i <= Columns; i++) Assert.That(without12[i], Is.EqualTo(without78[Columns + 1 - i]).Within(1).Percent, $"{NameOf(i)} and its mirror image {NameOf(Columns + 1 - i)}");
        }

        [UnityTest]
        public IEnumerator AlikeColumnsAreEquallyStrongWhenNoneIsUneven()
        {
            Ring(0f, false);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            yield return Steps(60);
            var whole = Strains(building);
            for (int i = 2; i <= Columns; i++) Assert.That(whole[i], Is.EqualTo(whole[1]).Within(0.1f).Percent, "whole, all columns are strained alike");
            Take(building, 1); Take(building, 2);
            yield return Steps(5);
            var without12 = Strains(building);
            Assert.That(without12[3], Is.GreaterThan(without12[5] * 1.2f), "the column beside the gap carries more than the one across");
            Assert.That(building.Restore());
            yield return Steps(5);
            Take(building, 7); Take(building, 8);
            yield return Steps(5);
            var without78 = Strains(building);
            Debug.Log($"SHAPE even whole {Text(whole)} | without 1 2 {Text(without12)} | without 7 8 {Text(without78)}");
            Mirrored(without12, without78);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator LeftAloneTheStrainsAreWhatTheyWereAndUnevenMayChangeAfterARestore()
        {
            Ring(null, true);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            yield return Steps(60);
            var whole = Strains(building);
            Take(building, 1); Take(building, 2);
            yield return Steps(5);
            var without12 = Strains(building);
            Assert.That(building.Restore());
            yield return Steps(5);
            Take(building, 7); Take(building, 8);
            yield return Steps(5);
            var without78 = Strains(building);
            Debug.Log($"SHAPE default whole {Text(whole)} | without 1 2 {Text(without12)} | without 7 8 {Text(without78)}");
            Same(WholeBefore, whole, 1e-6f, "whole");
            Same(Without12Before, without12, 1e-6f, "without 1 and 2");
            Same(Without78Before, without78, 1e-6f, "without 7 and 8");

            // Changed between a restore and the next blow: at once for the whole building, and for what comes after.
            Assert.That(building.Restore());
            building.uneven = 0f;
            var even = Strains(building);
            for (int i = 2; i <= Columns; i++) Assert.That(even[i], Is.EqualTo(even[1]).Within(0.1f).Percent, "all columns are strained alike");
            Vector3 fourth = building.transform.TransformPoint(building.structure.elements[IndexOf(building, 4)].bounds.center);
            Assert.That(building.StrainAt(fourth), Is.EqualTo(even[4]));
            Take(building, 1); Take(building, 2);
            yield return Steps(5);
            without12 = Strains(building);
            building.Restore();
            Take(building, 7); Take(building, 8);
            yield return Steps(5);
            Mirrored(without12, Strains(building));

            // And back while two are gone: from the next step on, and after a restore, all is as it was. (Worked out again
            // from where the sums had come to rest, so to within what they rest at.)
            building.uneven = 0.08f;
            yield return Steps(5);
            Same(Without78Before, Strains(building), 5e-3f, "back at the default");
            building.Restore();
            Same(WholeBefore, Strains(building), 1e-6f, "back at the default and whole");
            yield return new ExitPlayMode();
        }

        [Test]
        public void TheLoadsBeforePlayFollowIt()
        {
            var building = Ring(null, true);
            var before = Strains(LoadPreview.Of(building).Copy);
            building.uneven = 0f;
            var after = Strains(LoadPreview.Of(building).Copy);
            Assert.That(before[1], Is.Not.EqualTo(before[2]).Within(1).Percent);
            Assert.That(after[1], Is.EqualTo(after[2]).Within(0.1f).Percent);
        }
    }
}
