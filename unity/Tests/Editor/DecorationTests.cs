using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Decoration goes with the pieces it sits on, from the first crack to the rubble, and changes nothing about how a building falls.</summary>
    public class DecorationTests : BakingTests
    {
        const string SumKey = "Rupture.Tests.Decoration.Sum", TileName = "Test Tile", IcingName = "Test Icing";
        const int Tiles = 20, TileCorners = 36;

        static Material Coloured(string name)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            return new Material(shader ? shader : Shader.Find("Standard")) { name = name };
        }

        static GameObject Box(Transform parent, string name, Vector3 at, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            return go;
        }

        // A wall on the ground, four by three metres, with twenty tiles and a line of icing on its face or bare.
        static BreakableBuilding Wall(bool tiles, bool icing, BreakableElement.CutMode cut = BreakableElement.CutMode.Cut)
        {
            var root = new GameObject("Decorated").AddComponent<BreakableBuilding>();
            var wall = Box(root.transform, "Wall", new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.3f)).AddComponent<BreakableElement>();
            wall.cut = cut;
            wall.pieces = 24;
            wall.material = BreakableBuildingBaker.Preset("Concrete");
            if (tiles)
            {
                var row = new GameObject("Tiles");
                row.transform.SetParent(root.transform, false);
                row.AddComponent<BreakableDecoration>();
                var pink = Coloured(TileName);
                for (int i = 0; i < Tiles; i++)
                    Box(row.transform, "Tile", new Vector3(-1.6f + 0.8f * (i % 5), 0.6f + 0.6f * (i / 5), -0.17f), new Vector3(0.3f, 0.2f, 0.04f)).GetComponent<MeshRenderer>().sharedMaterial = pink;
            }
            if (icing)
            {
                var strip = Box(root.transform, "Icing", new Vector3(0f, 1.5f, 0.2f), new Vector3(3.9f, 0.1f, 0.1f));
                strip.AddComponent<BreakableDecoration>();
                strip.GetComponent<MeshRenderer>().sharedMaterial = Coloured(IcingName);
            }
            Bake(root);
            return root;
        }

        [SetUp]
        public void EmptyScene()
        {
            if (Application.isPlaying) return;
            TestScene.WithGround(100f, 100f);
        }

        static int MaterialNamed(BakedStructure s, string name) => System.Array.FindIndex(s.materials, m => m && m.name.StartsWith(name, System.StringComparison.Ordinal));

        static BakedDecoration Only(BakedStructure s)
        {
            Assert.That(s.decorations.Length, Is.EqualTo(1));
            Assert.That(s.elements.Length, Is.EqualTo(1), "decoration is no piece of the building");
            Assert.That(s.elements[0].decoration, Is.EqualTo(1));
            return s.decorations[0];
        }

        // The parts of a piece in one material, as sub-meshes.
        static IEnumerable<int> PartsOf(BakedDecoration d, int piece, int material)
        {
            for (int i = d.firstPart[piece]; i < d.firstPart[piece + 1]; i++) if (d.partMaterials[i] == material) yield return d.materials.Length + i;
        }

        static float Volume(Mesh mesh, int sub)
        {
            var v = mesh.vertices; var t = mesh.GetTriangles(sub);
            double sum = 0;
            for (int i = 0; i < t.Length; i += 3) sum += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
            return (float)(sum / 6.0);
        }

        // The sides of a sub-mesh that only one triangle has.
        static int OpenSides(Mesh mesh, int sub)
        {
            var v = mesh.vertices; var t = mesh.GetTriangles(sub);
            var count = new Dictionary<(Vector3Int, Vector3Int), int>();
            Vector3Int At(int i) => Vector3Int.RoundToInt(v[t[i]] * 10000f);
            for (int i = 0; i < t.Length; i++)
            {
                var a = At(i); var b = At(i % 3 == 2 ? i - 2 : i + 1);
                if (a == b) continue;
                count[(a, b)] = count.GetValueOrDefault((a, b)) + 1;
                count[(b, a)] = count.GetValueOrDefault((b, a)) - 1;
            }
            return count.Values.Count(n => n > 0);
        }

        [Test]
        public void EveryTileGoesWholeWithOnePiece()
        {
            var s = Wall(true, false).baked;
            var d = Only(s);
            int tile = MaterialNamed(s, TileName);
            var home = new Dictionary<Vector2Int, HashSet<int>>();
            int corners = 0;
            var at = d.mesh.vertices;
            for (int k = 0; k < s.shapes[0].pieces.Length; k++)
                foreach (int sub in PartsOf(d, k, tile))
                {
                    var t = d.mesh.GetTriangles(sub);
                    corners += t.Length;
                    foreach (int i in t)
                    {
                        // (Which of the twenty a corner is of: the wall's middle is its origin.)
                        var which = new Vector2Int(Mathf.RoundToInt((at[i].x + 1.6f) / 0.8f), Mathf.RoundToInt((at[i].y + 0.9f) / 0.6f));
                        if (!home.TryGetValue(which, out var pieces)) home[which] = pieces = new HashSet<int>();
                        pieces.Add(k);
                    }
                }
            Assert.That(corners, Is.EqualTo(Tiles * TileCorners), "none is lost and none is there twice");
            Assert.That(home.Count, Is.EqualTo(Tiles));
            Assert.That(home.Values.All(p => p.Count == 1), "no tile is shared by two pieces");
            Assert.That(home.Values.Select(p => p.First()).Distinct().Count(), Is.GreaterThan(6), "and they do not all go with the same one");
        }

        [Test]
        public void ALongStripIsDividedAmongThePiecesItRunsOver()
        {
            var s = Wall(false, true).baked;
            var d = Only(s);
            int icing = MaterialNamed(s, IcingName), sharers = 0;
            float volume = 0f, length = 0f;
            var pieces = s.shapes[0].pieces;
            for (int k = 0; k < pieces.Length; k++)
                foreach (int sub in PartsOf(d, k, icing))
                {
                    sharers++;
                    float own = Volume(d.mesh, sub);
                    volume += own;
                    Assert.That(OpenSides(d.mesh, sub), Is.Zero, $"piece {k}: the ends of its stretch are closed");
                    var part = d.mesh.GetSubMesh(sub).bounds;
                    var corners = d.mesh.GetTriangles(sub).Select(i => d.mesh.vertices[i].x).ToArray();
                    length += corners.Max() - corners.Min();
                    Assert.That(corners.Min(), Is.GreaterThan(pieces[k].bounds.min.x - 0.1f), $"piece {k} keeps to its own stretch {part}");
                    Assert.That(corners.Max(), Is.LessThan(pieces[k].bounds.max.x + 0.1f), $"piece {k} keeps to its own stretch {part}");
                }
            Debug.Log($"SHAPE strip: {sharers} of {pieces.Length} pieces, volume {volume:0.00000} of {3.9f * 0.01f:0.00000}, lengths {length:0.00} m, {d.mesh.vertexCount} corners");
            Assert.That(sharers, Is.GreaterThan(3));
            Assert.That(Mathf.Abs(volume), Is.EqualTo(0.039f).Within(0.002f), "together they are the strip");
        }

        [Test]
        public void ABuildingWithoutDecorationHasNone()
        {
            var s = Wall(false, false).baked;
            Assert.That(s.decorations, Is.Empty);
            Assert.That(s.elements[0].decoration, Is.Zero);
        }

        [Test]
        public void TheBuildingIsCutJoinedAndWeighedTheSame()
        {
            var bare = Wall(false, false);
            string print = bare.bakedFingerprint;
            var a = bare.baked;
            var dressed = Wall(true, true);
            var b = dressed.baked;
            Assert.That(dressed.bakedFingerprint, Is.Not.EqualTo(print), "decoration changed since the bake is noticed");
            Assert.That(b.totalMass, Is.EqualTo(a.totalMass));
            Assert.That(b.pieceCount, Is.EqualTo(a.pieceCount));
            Assert.That(b.elements[0].bounds, Is.EqualTo(a.elements[0].bounds));
            Assert.That(b.shapes[0].pieces, Is.EqualTo(a.shapes[0].pieces));
            Assert.That(b.shapes[0].links, Is.EqualTo(a.shapes[0].links));
            Assert.That(b.links, Is.EqualTo(a.links));
            Assert.That(b.sections[0].mesh.GetIndexCount(0) + b.sections[0].mesh.GetIndexCount(1) + b.sections[0].mesh.GetIndexCount(2),
                Is.EqualTo(a.sections[0].mesh.GetIndexCount(0) + ((Tiles + 1) * TileCorners)), "whole, it is drawn as it was given: nothing is divided yet");
        }

        static IEnumerator Steps(int n) { for (int i = 0; i < n; i++) yield return new WaitForFixedUpdate(); }

        // The corners a material should be drawn with now: those of every piece that is still there.
        static int Expected(BakedBuilding b, int material, out int gone)
        {
            var d = b.structure.decorations[0];
            int n = 0; gone = 0;
            for (int k = 0; k < b.structure.pieceCount; k++)
                foreach (int sub in PartsOf(d, k, material))
                    if (b.pieces.IsGone(k)) gone++; else n += (int)d.mesh.GetIndexCount(sub);
            return n;
        }

        static int InTheField(string name)
        {
            int n = 0;
            foreach (var r in RubbleField.Instance.GetComponentsInChildren<MeshRenderer>())
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                for (int i = 0; i < r.sharedMaterials.Length; i++) if (r.sharedMaterials[i] && r.sharedMaterials[i].name.StartsWith(name, System.StringComparison.Ordinal)) n += (int)mesh.GetIndexCount(i);
            }
            return n;
        }

        [UnityTest]
        public IEnumerator PiecesKeepTheirTilesStandingLooseMergedAndRestored([Values(true, false)] bool merged)
        {
            var player = Wall(true, false).GetComponent<BakedBuilding>();
            player.mergeDraws = merged;
            player.debrisBelow = 0f;
            player.mergeSettledAfter = 0.5f;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 80; i++) yield return null;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            int tile = MaterialNamed(building.structure, TileName);
            Assert.That(GameObject.Find("Tile").GetComponent<Renderer>().enabled, Is.False, "the tiles it was baked from are hidden in play");
            Assert.That(building.drawing.DrawnIn(tile), Is.Zero, "whole, they are in the section's mesh");

            building.Break(new Vector3(1f, 2f, 0f), 0.6f, Vector3.forward * 2f);
            yield return null; yield return null;
            Assert.That(building.StandingPieces, Is.InRange(1, building.PieceCount - 1), "part of it stands and part is loose");
            Assert.That(building.drawing.DrawnIn(tile), Is.EqualTo(Expected(building, tile, out int gone)), "every piece that is there shows its own");
            Assert.That(gone, Is.Zero, "nothing has crumbled");

            // Lying still, then handed to the rubble field.
            for (int i = 0; i < 500; i++) yield return null;
            yield return TestScene.Merged(building);
            int inField = InTheField(TileName), drawn = building.drawing.DrawnIn(tile);
            Debug.Log($"SHAPE decoration merged {merged}: {inField} corners in the rubble field, {drawn} still drawn, of {Tiles * TileCorners}");
            Assert.That(inField, Is.GreaterThan(0), "merged rubble keeps its tiles");
            Assert.That(inField + drawn, Is.EqualTo(Tiles * TileCorners), "and none is lost on the way");

            BakedBuilding.RestoreAll();
            yield return null; yield return null;
            Assert.That(building.StandingShare, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(building.drawing.DrawnIn(tile), Is.Zero);
            var whole = building.GetComponentsInChildren<MeshRenderer>().Single(r => r.enabled);
            Assert.That(whole.sharedMaterials.Any(m => m.name.StartsWith(TileName, System.StringComparison.Ordinal)), "it is drawn whole again, tiles and all");
            yield return new ExitPlayMode();
        }

        // A sign on a part of a building, a little proud of its face.
        static void AddSign(MeshFilter part)
        {
            var bounds = part.sharedMesh.bounds;
            var sign = new GameObject("Sign");
            sign.transform.SetParent(part.transform, false);
            sign.transform.localPosition = bounds.center + (Vector3.back * (bounds.extents.z * 1.02f));
            sign.transform.localScale = bounds.size * 0.6f;
            sign.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            sign.AddComponent<MeshRenderer>().sharedMaterial = Coloured(TileName);
            sign.AddComponent<BreakableDecoration>();
        }

        // Where every loose part lies, to the last bit.
        static uint Checksum(out int bodies)
        {
            uint sum = 2166136261;
            bodies = 0;
            foreach (var body in Object.FindObjectsByType<BakedBody>().OrderBy(b => b.id))
            {
                bodies++;
                for (int k = 0; k < 3; k++) sum = (sum ^ (uint)System.BitConverter.SingleToInt32Bits(body.rb.position[k])) * 16777619;
            }
            return sum;
        }

        [UnityTest]
        public IEnumerator ItFallsTheSameWithAndWithoutDecoration()
        {
            var sums = new List<uint>();
            for (int round = 0; round < 2; round++)
            {
                if (round > 0) EmptyScene();
                var tower = SampleTower.Create(Vector3.zero, 4);
                if (round == 1) foreach (var filter in tower.GetComponentsInChildren<MeshFilter>()) AddSign(filter);
                Assert.That(Bake(tower).decorations.Length > 0, Is.EqualTo(round == 1));
                new GameObject("World").AddComponent<RuptureWorld>();
                yield return new EnterPlayMode();
                Time.captureDeltaTime = Time.fixedDeltaTime;
                for (int i = 0; i < 80; i++) yield return null;
                var building = Object.FindAnyObjectByType<BakedBuilding>();
                yield return new WaitForFixedUpdate();
                building.Break(new Vector3(-3f, 1.5f, 0f), 3.5f, Vector3.right * 4f);
                yield return Steps(300);
                uint sum = Checksum(out int bodies);
                Debug.Log($"SHAPE decoration round {round}: {bodies} bodies, standing {building.StandingShare:0.0000}, checksum {sum:x8}");
                SessionState.SetString(SumKey + round, sum.ToString(System.Globalization.CultureInfo.InvariantCulture));
                Time.captureDeltaTime = 0f;
                yield return new ExitPlayMode();
            }
            for (int round = 0; round < 2; round++) { sums.Add(uint.Parse(SessionState.GetString(SumKey + round, "0"), System.Globalization.CultureInfo.InvariantCulture)); SessionState.EraseString(SumKey + round); }
            Assert.That(sums[1], Is.EqualTo(sums[0]), "the same blow, the same collapse, to the last bit");
        }
    }
}
