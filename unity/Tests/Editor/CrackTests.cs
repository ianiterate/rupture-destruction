using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Cracks before a thing breaks: along the lines it will break on, each material its own way, and never more than a look.</summary>
    public class CrackTests : BakingTests
    {
        const int Standing = -1;

        [TearDown]
        public void PutPipelineBack() => TestScene.UseBuiltIn();

        static (Vector3[], int[]) Block(Vector3 centre, Vector3 size, params Vector3[] leaveOut)
        {
            var corners = MeshSlicer.Box(centre, size).Outside;
            var kept = new List<Vector3>();
            for (int i = 0; i < corners.Count; i += 3)
            {
                Vector3 normal = Vector3.Cross(corners[i + 1] - corners[i], corners[i + 2] - corners[i]).normalized;
                if (!leaveOut.Any(n => Vector3.Dot(n, normal) > 0.9f)) kept.AddRange(corners.GetRange(i, 3));
            }

            return (kept.ToArray(), Enumerable.Range(0, kept.Count).ToArray());
        }

        static void Part(GameObject root, string name, Vector3 at, Vector3 size, string material, int pieces = 0)
        {
            var part = TestScene.Part(root, name, at, size);
            var element = part.AddComponent<BreakableElement>();
            element.material = BreakableBuildingBaker.Preset(material);
            element.pieces = pieces;
        }

        // A pane of 2 x 2 m in a frame of concrete, its middle at 1.5 m.
        static BakedBuilding Window(string name, Vector3 at, int glassPieces)
        {
            var root = new GameObject(name);
            root.transform.position = at;
            Part(root, "Sill", new Vector3(0f, 0.25f, 0f), new Vector3(3f, 0.5f, 0.2f), "Concrete");
            Part(root, "Left", new Vector3(-1.25f, 1.5f, 0f), new Vector3(0.5f, 2f, 0.2f), "Concrete");
            Part(root, "Right", new Vector3(1.25f, 1.5f, 0f), new Vector3(0.5f, 2f, 0.2f), "Concrete");
            Part(root, "Lintel", new Vector3(0f, 2.65f, 0f), new Vector3(3f, 0.3f, 0.2f), "Concrete");
            Part(root, "Pane", new Vector3(0f, 1.5f, 0f), new Vector3(2f, 2f, 0.02f), "Glass");
            var building = root.AddComponent<BreakableBuilding>();
            building.material = BreakableBuildingBaker.Preset("Concrete");
            building.glassPieces = glassPieces;
            Bake(building);
            return root.GetComponent<BakedBuilding>();
        }

        [Test]
        public void OnlyABuildingAddedByHandHasItsPanesCutInParts()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Assert.That(new GameObject("By a script").AddComponent<BreakableBuilding>().glassPieces, Is.Zero, "a game's own scripts make what they made");
            var byHand = new GameObject("By hand");
            Selection.activeGameObject = byHand;
            Assert.That(EditorApplication.ExecuteMenuItem("Component/Rupture/Breakable Building"));
            Assert.That(byHand.GetComponent<BreakableBuilding>().glassPieces, Is.EqualTo(20));
        }

        // A wall on a footing, its front at z = -0.1.
        static BakedBuilding Wall(string name, Vector3 at, string material)
        {
            var root = new GameObject(name);
            root.transform.position = at;
            Part(root, "Footing", new Vector3(0f, 0.25f, 0f), new Vector3(4f, 0.5f, 0.6f), "Concrete");
            Part(root, "Wall", new Vector3(0f, 2f, 0f), new Vector3(4f, 3f, 0.2f), material);
            return Bake(root);
        }

        static BakedBuilding Find(string name) => GameObject.Find(name).GetComponent<BakedBuilding>();

        static int IndexOf(BakedBuilding building, string name) => System.Array.FindIndex(building.structure.elements, e => e.name == name);

        // Until what cracked is drawn: the lines are looked for beside the game.
        static IEnumerator Drawn(System.Func<bool> there)
        {
            for (float from = Time.realtimeSinceStartup; !there() && Time.realtimeSinceStartup - from < 5f;) yield return null;
            Assert.That(there(), "the cracks are drawn");
        }

        [Test]
        public void TheLinesAreWhereThePiecesMeet()
        {
            // Two blocks side by side and one across the top of both.
            var map = CrackFinder.Of(
                new List<(Vector3[], int[])>
                {
                    Block(new Vector3(-0.5f, 0.5f, 0f), Vector3.one, Vector3.right, Vector3.up),
                    Block(new Vector3(0.5f, 0.5f, 0f), Vector3.one, Vector3.left, Vector3.up),
                    Block(new Vector3(0f, 1.5f, 0f), new Vector3(2f, 1f, 1f), Vector3.down),
                },
                Vector3.one,
                0f);
            float Between(int one, int other) => map.seams.Where(s => (s.one == one && s.other == other) || (s.one == other && s.other == one)).Sum(s => Vector3.Distance(map.at[s.from], map.at[s.to]));
            Assert.That(Between(0, 1), Is.EqualTo(3f).Within(0.01f), "down the front, along the bottom and up the back");
            Assert.That(Between(0, 2), Is.EqualTo(3f).Within(0.01f), "round three sides of the first");
            Assert.That(Between(1, 2), Is.EqualTo(3f).Within(0.01f));
            Assert.That(map.seams.Select(s => s.normal.magnitude), Is.All.EqualTo(1f).Within(1e-3f));
        }

        // In a browser there is no other thread: the search for a wall of brick would take all of a frame, and more.
        [UnityTest]
        public IEnumerator WithoutAnotherThreadTheSameLinesAreFoundALittleAtATime()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var opened = new List<int>();
            bool before = ObjectCracks.InSteps;
            foreach (bool inSteps in new[] { false, true })
            {
                ObjectCracks.InSteps = inSteps;
                var go = TestScene.Cube("Wall", new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.25f));
                go.SetActive(false);
                var wall = go.AddComponent<BreakableObject>();
                wall.material = BreakableBuildingBaker.Preset("Brick");
                wall.pieces = 200;
                wall.holdTogether = false;
                wall.seed = 7;
                wall.ownStyle = true;
                wall.style.pattern = FracturePattern.Bricks;
                go.SetActive(true);
                for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 30f && !wall.IsReady;) yield return null;
                var read = wall.Cutting.meshes.Select(mesh => (mesh.vertices, mesh.triangles)).ToList();
                var whole = CrackFinder.Of(read, Vector3.one, wall.crackWidth);
                var steps = CrackFinder.InSteps(read, Vector3.one, wall.crackWidth).ToList();
                Assert.That(steps.Count, Is.GreaterThan(read.Count), "in many steps");
                Assert.That(steps.Take(steps.Count - 1), Is.All.Null);
                Assert.That(steps[^1].at, Is.EqualTo(whole.at));
                Assert.That(steps[^1].seams, Is.EqualTo(whole.seams));
                // (Too weak to break it: bricks that fall would open more, and when they do is not the same twice.)
                wall.ApplyDamage(wall.BreakEnergy * 0.4f, wall.transform.position - (Vector3.forward * 0.125f));
                Assert.That(wall.IsBroken, Is.False);
                for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 10f && wall.Cracks.Open == 0;) yield return null;
                opened.Add(wall.Cracks.Open);
                Object.Destroy(go);
                yield return null;
            }

            ObjectCracks.InSteps = before;
            Assert.That(opened[0], Is.GreaterThan(0), "it cracks");
            Assert.That(opened[1], Is.EqualTo(opened[0]), "and as much when the lines are found in steps");
            yield return new ExitPlayMode();
        }

        [Test]
        public void ACrackIsWidestWhereItBeginsAndRunsOut()
        {
            // Five places in a row, a metre apart.
            var map = new CrackMap { at = Enumerable.Range(0, 5).Select(i => Vector3.right * i).ToArray(), seams = Enumerable.Range(0, 4).Select(i => new CrackMap.Seam { one = i, other = i, from = i, to = i + 1, normal = Vector3.up }).ToArray() };
            map.first = new[] { 0, 1, 3, 5, 7, 8 };
            map.meeting = new[] { 0, 0, 1, 1, 2, 2, 3, 3 };
            var style = new CrackStyle { reach = 5f, widest = 0.01f };
            var ends = CrackSpread.None(map);
            Assert.That(CrackSpread.Run(map, new List<(int, float)> { (0, 0.5f) }, style, 1, ends));
            Assert.That(ends[0], Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(ends[2], Is.EqualTo(0.3f).Within(1e-4f), "a metre on it has lost a fifth");
            Assert.That(ends[5], Is.LessThan(0f), "it stops on the way along the third");
            Assert.That(ends[6], Is.LessThan(0f), "and does not get to the fourth");
            var lines = CrackLines.Of(map, ends, style, 1, Matrix4x4.identity, Vector3.up);
            Assert.That(lines.Open, Is.EqualTo(3));
            Assert.That(lines.at.Take(lines.count).Max(p => p.x), Is.EqualTo(2.5f).Within(1e-3f), "half a metre beyond where a tenth is left");
            Assert.That(CrackSpread.Run(map, new List<(int, float)> { (0, 0.4f) }, style, 1, ends), Is.False, "it never closes again");
        }

        [Test]
        public void WhatHasNotOpenedFartherIsKeptAsItWas()
        {
            var map = new CrackMap { at = Enumerable.Range(0, 5).Select(i => Vector3.right * i).ToArray(), seams = Enumerable.Range(0, 4).Select(i => new CrackMap.Seam { one = i, other = i, from = i, to = i + 1, normal = Vector3.back }).ToArray() };
            var style = CrackStyle.Of(BreakBehaviour.Brittle);
            var ends = new[] { 0.5f, 0.4f, 0.4f, 0.3f, -1f, -1f, -1f, -1f };
            var before = CrackLines.Of(map, ends, style, 1, Matrix4x4.identity, Vector3.up);
            ends[2] = 0.6f; ends[4] = 0.3f;
            var anew = CrackLines.Of(map, ends, style, 1, Matrix4x4.identity, Vector3.up);
            var kept = CrackLines.Of(map, ends, style, 1, Matrix4x4.identity, Vector3.up, before: before);
            Assert.That(kept.Open, Is.EqualTo(anew.Open).And.EqualTo(3));
            Assert.That(kept.first, Is.EqualTo(anew.first));
            Assert.That(kept.at.Take(kept.count), Is.EqualTo(anew.at.Take(anew.count)));
            Assert.That(kept.across.Take(kept.count), Is.EqualTo(anew.across.Take(anew.count)));
            Assert.That(kept.wide.Take(kept.count), Is.EqualTo(anew.wide.Take(anew.count)));
        }

        // A hole in a wall of brick is hundreds of pieces, and the wall has thousands of lines: each piece knows its own.
        [Test]
        public void APieceKnowsTheLinesRoundIt()
        {
            const int Places = 400, Lines = 3000, Pieces = 200;
            var random = new System.Random(3);
            Vector3 Any() => new((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
            var map = new CrackMap { at = Enumerable.Range(0, Places).Select(_ => Any()).ToArray(), thinnest = 2 };
            map.seams = Enumerable.Range(0, Lines).Select(i => new CrackMap.Seam { one = random.Next(Pieces), other = i % 7 == 0 ? -1 : random.Next(Pieces), from = random.Next(Places), to = random.Next(Places), normal = i % 2 == 0 ? Vector3.forward : Vector3.back }).ToArray();
            for (int piece = 0; piece < Pieces + 2; piece++)
            {
                var found = new List<(int place, float share)>();
                map.AddRound(piece, 0.5f, found);
                var all = map.seams.Where(s => s.one == piece || s.other == piece).SelectMany(s => new[] { (s.from, 0.5f), (s.to, 0.5f) });
                Assert.That(found, Is.EqualTo(all), $"round piece {piece}");
            }
        }

        [Test]
        public void MasonryCracksInSteps()
        {
            var map = new CrackMap { at = new[] { Vector3.zero, new Vector3(1f, 1f, 0f) }, seams = new[] { new CrackMap.Seam { from = 0, to = 1, normal = Vector3.back } }, first = new[] { 0, 1, 2 }, meeting = new[] { 0, 0 } };
            var ends = new[] { 1f, 1f };
            var lines = CrackLines.Of(map, ends, CrackStyle.Of(BreakBehaviour.Masonry), 1, Matrix4x4.identity, Vector3.up);
            for (int i = 2; i < lines.count; i += 2)
            {
                Vector3 step = lines.at[i] - lines.at[i - 2];
                Assert.That(Mathf.Min(Mathf.Abs(step.x), Mathf.Abs(step.y)), Is.LessThan(1e-4f), "along a bed or up a joint, never across a brick");
            }

            Assert.That(lines.at[0], Is.EqualTo(Vector3.zero));
            Assert.That(lines.at[lines.count - 1], Is.EqualTo(new Vector3(1f, 1f, 0f)), "from one end to the other all the same");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator EachMaterialCracksButSteel()
        {
            TestScene.WithGround();
            var materials = new[] { "Concrete", "Brick", "Timber", "Glass", "Steel" };
            for (int i = 0; i < materials.Length; i++) Wall(materials[i], Vector3.right * (i * 8f), materials[i]);
            yield return new EnterPlayMode();
            yield return TestScene.Frames(3);
            foreach (string material in materials)
            {
                var wall = Find(material);
                int m = IndexOf(wall, "Wall");
                for (int g = wall.structure.PiecesOf(m).first; g < wall.structure.PiecesOf(m).end; g++) wall.cracked.Open(g, 0.6f);
                if (material != "Steel") yield return Drawn(() => wall.crackLook.LinesOf(m).open > 0);
                Assert.That(wall.StandingShare, Is.EqualTo(1f).Within(1e-5f), "it is a look and no more");
            }

            Assert.That(Find("Steel").crackLook.Open, Is.Zero, "steel bends");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AShotTakesPartOfAPaneAndTheRestStaysInItsFrameCracked([Values(false, true)] bool strain)
        {
            TestScene.WithGround();
            Window("Window", Vector3.zero, 20).strain = strain;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            var window = Find("Window");
            int pane = IndexOf(window, "Pane");
            var (first, end) = window.structure.PiecesOf(pane);
            Assert.That(end - first, Is.GreaterThanOrEqualTo(15), "it is cut into enough parts");
            window.Break(new Vector3(0.3f, 1.7f, 0f), 0.02f, Vector3.forward * 5f);
            yield return TestScene.Seconds(2f);
            int left = Enumerable.Range(first, end - first).Count(g => window.pieces.state[g] == Standing);
            Assert.That(left, Is.LessThan(end - first), "part of it is gone");
            Assert.That(left, Is.GreaterThan((end - first) / 2), "and most is still in the frame");
            Assert.That(Enumerable.Range(0, first).Select(g => window.pieces.state[g]), Is.All.EqualTo(Standing), "which stands");
            yield return Drawn(() => window.crackLook.LinesOf(pane).drawn > 0);
            var (open, drawn) = window.crackLook.LinesOf(pane);
            Assert.That(drawn, Is.LessThan(open), "nothing is drawn where the hole is");
            Assert.That(window.Restore());
            yield return TestScene.Frames(3);
            Assert.That(window.crackLook.Open, Is.Zero, "a new pane has no cracks");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator PanesOfOneSizeCrackAlongTheSameLines()
        {
            const int Panes = 6;
            TestScene.WithGround();
            var root = new GameObject("Shop");
            // (So large that none is cut into enough pieces for cracks to run along its own cuts.)
            for (int i = 0; i < Panes; i++) Part(root, "Pane" + i, new Vector3(i * 2f, 1.5f, 0f), new Vector3(1.9f, 3f, 0.02f), "Glass", 2);
            Bake(root);
            yield return new EnterPlayMode();
            yield return TestScene.Frames(3);
            var shop = Find("Shop");
            var panes = Enumerable.Range(0, Panes).Select(i => IndexOf(shop, "Pane" + i)).ToArray();
            Assert.That(panes.Select(m => shop.structure.elements[m].shape).Distinct().Count(), Is.EqualTo(Panes), "each is cut its own way");
            foreach (int m in panes) shop.cracked.Open(shop.structure.PiecesOf(m).first, 0.6f);
            yield return Drawn(() => panes.All(m => shop.crackLook.LinesOf(m).drawn > 0));
            Assert.That(shop.common.cracks.Found, Is.EqualTo(1), "but their lines are looked for once");
            yield return new ExitPlayMode();
        }

        [Test]
        public void WithoutTheSettingPanesAreCutAsBefore()
        {
            TestScene.Empty();
            var before = Window("Before", Vector3.zero, 0);
            var after = Window("After", Vector3.right * 10f, 20);
            Assert.That(before.structure.PieceCountOf(IndexOf(before, "Pane")), Is.LessThan(4));
            Assert.That(before.structure.glassCarriesNothing, Is.False);
            Assert.That(after.structure.glassCarriesNothing);
            for (int m = 0; m < before.structure.elements.Length; m++)
                if (before.structure.elements[m].name != "Pane") Assert.That(after.structure.PieceCountOf(m), Is.EqualTo(before.structure.PieceCountOf(m)), "nothing but the glass is cut finer");
        }

        // Light parts beside heavy ones, each as it is cut without a number of its own.
        static BakedBuilding LightAndHeavy(string name, Vector3 at, int glassPieces)
        {
            var root = new GameObject(name);
            root.transform.position = at;
            Part(root, "Footing", new Vector3(0f, 0.25f, 0f), new Vector3(8f, 0.5f, 0.6f), "Concrete");
            Part(root, "Pane", new Vector3(-3f, 1.1f, 0f), new Vector3(1f, 1.2f, 0.02f), "Glass");
            Part(root, "Mullion", new Vector3(-1f, 1.25f, 0f), new Vector3(0.12f, 1.5f, 0.12f), "Concrete");
            Part(root, "Kerb", new Vector3(1f, 0.65f, 0f), new Vector3(0.8f, 0.3f, 0.2f), "Brick");
            Part(root, "Board", new Vector3(3f, 1.25f, 0f), new Vector3(1f, 1.5f, 0.05f), "Timber");
            var building = root.AddComponent<BreakableBuilding>();
            building.material = BreakableBuildingBaker.Preset("Concrete");
            building.glassPieces = glassPieces;
            Bake(building);
            return root.GetComponent<BakedBuilding>();
        }

        [Test]
        public void ALightPartIsCutNoFinerUnlessItIsGlassAndAskedFor()
        {
            TestScene.Empty();
            var plain = LightAndHeavy("Plain", Vector3.zero, 0);
            foreach (string light in new[] { "Pane", "Mullion", "Kerb", "Board" })
                Assert.That(plain.structure.PieceCountOf(IndexOf(plain, light)), Is.EqualTo(1), $"the {light} weighs less than one piece");
            Assert.That(plain.structure.PieceCountOf(IndexOf(plain, "Footing")), Is.GreaterThan(10));

            var asked = LightAndHeavy("Asked", Vector3.right * 20f, 20);
            Assert.That(asked.structure.PieceCountOf(IndexOf(asked, "Pane")), Is.GreaterThanOrEqualTo(20), "glass, and asked for");
            foreach (string light in new[] { "Mullion", "Kerb", "Board" })
                Assert.That(asked.structure.PieceCountOf(IndexOf(asked, light)), Is.EqualTo(1), $"the {light} is no glass");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ABulletCracksAPaneThatHolds()
        {
            TestScene.WithGround();
            Window("Window", Vector3.zero, 0);
            yield return new EnterPlayMode();
            yield return TestScene.Frames(3);
            var window = Find("Window");
            int pane = IndexOf(window, "Pane");
            Assert.That(Physics.Raycast(new Vector3(0.4f, 1.2f, -5f), Vector3.forward, out var hit, 100f));
            Assert.That(RuptureMarks.Leave(hit, 0.009f));
            yield return Drawn(() => window.crackLook.LinesOf(pane).drawn > 5);
            Assert.That(window.StandingShare, Is.EqualTo(1f));
            Assert.That(window.structure.PieceCountOf(pane), Is.LessThan(4), "though it breaks into so few pieces, the cracks have lines of their own");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AColumnCracksUnderMoreThanItsLoad()
        {
            TestScene.WithGround();
            var root = new GameObject("Table");
            for (int c = 0; c < 4; c++) Part(root, "Column" + c, new Vector3(c % 2 == 0 ? -1.5f : 1.5f, 1.5f, c < 2 ? -1.5f : 1.5f), new Vector3(0.4f, 3f, 0.4f), "Concrete", 4);
            Part(root, "Middle", new Vector3(0f, 1.5f, 0f), new Vector3(0.4f, 3f, 0.4f), "Concrete", 4);
            Part(root, "Block", new Vector3(0f, 3.75f, 0f), new Vector3(3.4f, 1.5f, 3.4f), "Concrete", 8);
            var table = Bake(root);
            table.strain = true; table.uneven = 0f; table.safety = 1.7f;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Seconds(0.5f);
            table = Find("Table");
            Assert.That(table.crackLook.Open, Is.Zero, "whole, it carries what it was made for");
            table.Break(new Vector3(0f, 1.5f, 0f), 1f, Vector3.zero);
            yield return TestScene.Seconds(1f);
            var others = Enumerable.Range(0, 4).Select(c => IndexOf(table, "Column" + c)).ToArray();
            yield return Drawn(() => others.Any(m => table.crackLook.LinesOf(m).drawn > 0));
            Assert.That(others.Any(m => table.crackLook.LinesOf(m).drawn > 0 && table.pieces.elementState[m] == Standing), "a column cracks while it stands");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheyGoWithAPartThatFallsAndIntoTheRubble()
        {
            TestScene.WithGround();
            Wall("House", Vector3.zero, "Concrete").mergeSettledAfter = 0.5f;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            var wall = Find("House");
            int m = IndexOf(wall, "Wall");
            var (first, end) = wall.structure.PiecesOf(m);
            for (int g = first; g < end; g++) wall.cracked.Open(g, 0.7f);
            yield return Drawn(() => wall.crackLook.LinesOf(m).drawn > 0);
            for (float x = -1.8f; x < 2f; x += 0.4f) wall.Break(new Vector3(x, 0.8f, 0f), 0.3f, Vector3.zero);
            for (float x = -1.8f; x < 2f; x += 0.4f) wall.Break(new Vector3(x, 2.3f, 0f), 0.1f, Vector3.zero);
            yield return TestScene.Frames(20);
            var fell = Enumerable.Range(first, end - first).Where(g => wall.pieces.state[g] >= 0).ToArray();
            Assert.That(fell.GroupBy(g => wall.pieces.state[g]).Any(part => part.Count() > 1), "a part of several pieces came down");
            Assert.That(wall.crackLook.LinesOf(m).drawn, Is.GreaterThan(0), "with cracks in it");
            for (int i = 0; i < 60 && wall.crackLook.LinesOf(m).drawn > 0; i++) yield return TestScene.Seconds(1f);
            Assert.That(wall.crackLook.LinesOf(m).drawn, Is.Zero, "all of it is merged");
            yield return TestScene.Merged(wall);
            var solid = MarkDrawing.MaterialOf(MarkDrawing.CrackInSolid);
            Assert.That(Object.FindObjectsByType<MeshRenderer>().Count(r => r.sharedMaterials.Contains(solid)), Is.GreaterThan(0), "the rubble is drawn with them");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ItComesDownTheSameWithAndWithoutThem()
        {
            var ends = new List<string>();
            foreach (bool shown in new[] { true, false })
            {
                TestScene.WithGround();
                var wall = Wall("House", Vector3.zero, "Brick");
                wall.strain = true; wall.showCracks = shown;
                yield return new EnterPlayMode();
                Time.captureDeltaTime = Time.fixedDeltaTime;
                yield return TestScene.Frames(3);
                wall = Find("House");
                wall.Break(new Vector3(-1.2f, 1f, 0f), 0.5f, Vector3.forward * 3f);
                yield return TestScene.Seconds(2f);
                Assert.That(wall.crackLook.Open > 0, Is.EqualTo(shown));
                ends.Add(string.Join(" ", wall.pieces.state));
                yield return new ExitPlayMode();
            }

            Assert.That(ends[0], Is.EqualTo(ends[1]));
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AnObjectCracksUnderABlowThatDoesNotBreakIt([Values(false, true)] bool together)
        {
            TestScene.WithGround();
            var cube = TestScene.Breakable(Vector3.up * 0.5f, 14, true);
            cube.holdTogether = together;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return new WaitUntil(() => Object.FindAnyObjectByType<BreakableObject>().IsReady);
            var one = Object.FindAnyObjectByType<BreakableObject>();
            var top = new Vector3(0.1f, 1f, 0.1f);
            Assert.That(one.ApplyDamage(one.BreakEnergy * 0.01f / (together ? 14f : 1f), top), Is.False);
            yield return TestScene.Frames(5);
            Assert.That(one.Cracks.Open, Is.Zero, "a mere touch leaves nothing");
            Assert.That(one.ApplyDamage(one.BreakEnergy * 0.4f / (together ? 28f : 1f), top), Is.False);
            yield return Drawn(() => one.Cracks.Open > 0);
            Assert.That(one.IsBroken, Is.False);
            int before = one.Cracks.Open;
            Assert.That(one.ApplyDamage(one.BreakEnergy * (together ? 0.15f : 1f), top));
            yield return TestScene.Frames(10);
            if (together) Assert.That(one.Cracks.Open, Is.GreaterThan(before), "it runs on from the hole");
            else Assert.That(one.Cracks.Open, Is.Zero, "it lies in pieces");
            one.Restore();
            Assert.That(one.Cracks.Open, Is.Zero, "and is whole again");
            yield return new ExitPlayMode();
        }
    }
}
