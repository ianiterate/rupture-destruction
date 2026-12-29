using System.Collections;
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    // The benchmark of baked buildings: each run brings a number of them down whole, with one size and number
    // of the chunks they crumble into, so the cost of the rubble can be read beside the cost of the collapse.
    public partial class RuptureBenchmark
    {
        // The collapse asked for: every storey gives way, from the ground up, over this long.
        const float CollapseSeconds = 3f;
        // A building shows the scene its first rubble a second after it stands: not while frames are measured.
        const float StandFor = 1.5f;

        readonly List<BakedBuilding> buildings = new();
        int mostDebris;

        IEnumerator RunBuildings()
        {
            // Once unmeasured: the first collapse pays for what the engine and the graphics card prepare only once.
            yield return CollapseOnce(new RuptureBenchmarkResult { objects = 1 });
            foreach (int count in buildingCounts)
            {
                if (count <= 0) continue;
                bool tooSlow = false;
                foreach (var chunks in rubble)
                {
                    var result = new RuptureBenchmarkResult { objects = count, chunkSize = chunks.size, chunkAmount = chunks.amount };
                    yield return CollapseOnce(result);
                    results.Add(result);
                    tooSlow |= stopAbove > 0f && result.meanMs > stopAbove;
                }
                if (tooSlow) break;
            }
        }

        // One run: stand the buildings, measure them standing, bring them down, measure what follows.
        IEnumerator CollapseOnce(RuptureBenchmarkResult result)
        {
            Say($"Rupture benchmark: {result.objects} buildings, chunk size {result.chunkSize:0.##}, amount {result.chunkAmount:0.##}");
            float made = Time.realtimeSinceStartup;
            StandBuildings(result);
            RuptureWorld.Renew();   // (every run starts from the same physics)
            result.readySeconds = Time.realtimeSinceStartup - made;
            // The game's clock stands still for that wait, or each play would start its collapse at another moment.
            Time.timeScale = 0f;
            while (Time.realtimeSinceStartup - made < StandFor) yield return null;
            Time.timeScale = 1f;
            for (int i = 0; i < result.objects; i++) BenchmarkMarks.Leave(buildings[i], marks);

            Say(null);
            result.standingMb = Megabytes(InUse() - emptyBytes);
            yield return Sample(1f, 3, 0.0);
            result.standingMs = sampler.Mean;

            mostDebris = 0;
            int before = RuptureDebris.Active;   // (specks the buildings warm the graphics card with)
            yield return strikes > 0 ? StrikeRubble(result) : BringDown(result);
            sampler.Fill(result);
            result.debris = Mathf.Max(0, mostDebris - before);
            result.movingAtEnd = BakedBuilding.ActiveBodies;
            result.checksum = BuildingChecksum();
            result.memoryMb = Megabytes(InUse() - emptyBytes);

            Clear();
            yield return null;
            yield return Resources.UnloadUnusedAssets();
            yield return null;
        }

        IEnumerator BringDown(RuptureBenchmarkResult result)
        {
            double struck = Time.realtimeSinceStartupAsDouble;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < result.objects; i++) buildings[i].Collapse(1f, CollapseSeconds);
            result.breakMs = (float)clock.Elapsed.TotalMilliseconds;
            yield return Sample(seconds, 0, struck);
        }

        void StandBuildings(RuptureBenchmarkResult result)
        {
            row = new GameObject($"{result.objects} buildings").transform;
            row.SetParent(stage, false);
            var box = building.structure ? building.structure.bounds : new Bounds(Vector3.zero, Vector3.one);
            float apart = Mathf.Max(box.size.x, box.size.z) * 2f;
            int all = result.objects + Mathf.Max(0, standBy);   // (those that fall first)
            int side = Mathf.CeilToInt(Mathf.Sqrt(all));
            float half = (side - 1) * apart * 0.5f;
            for (int i = 0; i < all; i++)
            {
                var at = stage.TransformPoint(new Vector3((i % side) * apart - half, -box.min.y, (i / side) * apart - half));
                var copy = Instantiate(building, at, Quaternion.identity, row);
                copy.chunkSize = result.chunkSize;
                copy.chunkAmount = result.chunkAmount;
                copy.gameObject.SetActive(true);
                buildings.Add(copy);
                if (i < result.objects) result.pieces += copy.PieceCount;
            }
            float reach = half + apart;
            view.transform.localPosition = new Vector3(reach * 0.5f, box.size.y * 0.6f, -(reach * 1.3f + box.size.y));
            view.transform.LookAt(stage.TransformPoint(new Vector3(0f, box.size.y * 0.35f, 0f)));
        }

        // Where every loose part of the buildings is, to the centimetre, and how many pieces stand, as one number.
        uint BuildingChecksum()
        {
            var sum = new PlaceSum();
            foreach (var b in buildings) sum.Add(b.StandingPieces);
            // (A building's loose parts stand beside it, not under it. Asked where the physics has them: a transform is
            // where a part is drawn, between two steps.)
            foreach (var body in row.GetComponentsInChildren<BakedBody>()) sum.Add(stage.InverseTransformPoint(body.rb.position));
            return sum.Value;
        }

        // The rubble a collapse leaves belongs to the scene, not to its building.
        void ClearBuildings()
        {
            if (buildings.Count == 0) return;
            buildings.Clear();
            if (marks > 0) RuptureMarks.Clear();
            RubbleField.Clear();
            RuptureDebris.Clear();
        }
    }
}
