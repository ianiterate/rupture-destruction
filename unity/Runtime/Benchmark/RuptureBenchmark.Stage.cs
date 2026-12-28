using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // The benchmark's own stage: a floor, a light and a camera that sees every object, made for the measuring
    // and removed after it, and the objects stood on it for each run.
    public partial class RuptureBenchmark
    {
        Transform stage, row;
        Camera view;
        Material blockMaterial;
        readonly List<Camera> switchedOff = new();
        int vSyncWas, frameRateWas;
        bool perfWas, templateWas, buildingWas;
        float stepWas, scaleWas;

        void SetUp()
        {
            vSyncWas = QualitySettings.vSyncCount;
            frameRateWas = Application.targetFrameRate;
            perfWas = RupturePerf.Enabled;
            // Uncapped, or every frame would wait for the screen and read the same.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            RupturePerf.Enabled = true;
            // One physics step every frame, whatever the machine's speed: every run then simulates the same.
            stepWas = Time.captureDeltaTime;
            scaleWas = Time.timeScale;
            Time.timeScale = 1f;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            sampler = new BenchmarkSampler();

            switchedOff.Clear();
            foreach (var camera in Camera.allCameras) { camera.enabled = false; switchedOff.Add(camera); }
            templateWas = template && template.gameObject.scene.IsValid() && template.gameObject.activeSelf;
            if (templateWas) template.gameObject.SetActive(false);
            buildingWas = building && building.gameObject.scene.IsValid() && building.gameObject.activeSelf;
            if (buildingWas) building.gameObject.SetActive(false);

            stage = new GameObject("Rupture Benchmark Stage").transform;
            stage.position = transform.position;
            OpenWorld();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(stage, false);
            floor.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(400f, 1f, 400f);
            blockMaterial = floor.GetComponent<Renderer>().sharedMaterial;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(stage, false);
            sun.transform.localRotation = Quaternion.Euler(50f, -30f, 0f);
            sun.type = LightType.Directional;
            sun.shadows = shadows ? LightShadows.Soft : LightShadows.None;

            view = new GameObject("View").AddComponent<Camera>();
            view.transform.SetParent(stage, false);
            view.farClipPlane = 600f;
            if (!screen) screen = gameObject.AddComponent<RuptureBenchmarkScreen>();
            screen.enabled = false;
        }

        // Put back what SetUp changed, and remove the stage. The words on screen stay until the benchmark goes.
        void Finish()
        {
            IsRunning = false;
            QualitySettings.vSyncCount = vSyncWas;
            Application.targetFrameRate = frameRateWas;
            RupturePerf.Enabled = perfWas;
            Time.captureDeltaTime = stepWas;
            Time.timeScale = scaleWas;
            sampler?.Dispose();
            sampler = null;
            Clear();
            // The stage's camera stays, to draw the report, when the scene has no other.
            if (view && switchedOff.Count == 0) view.transform.SetParent(transform, true);
            foreach (var camera in switchedOff) if (camera) camera.enabled = true;
            switchedOff.Clear();
            if (templateWas && template) template.gameObject.SetActive(true);
            if (buildingWas && building) building.gameObject.SetActive(true);
            if (stage) Destroy(stage.gameObject);
            CloseWorld();
        }

        // Stand a number of objects in a square, and set the camera where it sees them all.
        void Stand(int count)
        {
            row = new GameObject($"{count} objects").transform;
            row.SetParent(stage, false);
            int side = Mathf.CeilToInt(Mathf.Sqrt(count));
            float half = (side - 1) * spacing * 0.5f;
            for (int i = 0; i < count; i++)
            {
                var at = stage.TransformPoint(new Vector3((i % side) * spacing - half, 0f, (i / side) * spacing - half));
                standing.Add(template ? Copy(at) : Block(at));
            }
            float reach = half + spacing;
            view.transform.localPosition = new Vector3(0f, reach * 0.7f + 3f, -(reach * 1.5f + 6f));
            view.transform.LookAt(stage.TransformPoint(new Vector3(0f, 1f, 0f)));
        }

        BreakableObject Copy(Vector3 at)
        {
            // (At the height it was made for: its own, above the stage's floor.)
            var copy = Instantiate(template, at + new Vector3(0f, template.transform.position.y, 0f), template.transform.rotation, row);
            copy.gameObject.SetActive(true);
            return copy;
        }

        // The block that is broken when no template is given: concrete, 1 x 2 x 1 m, breaking all at once.
        BreakableObject Block(Vector3 at)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Block";
            cube.transform.SetParent(row, false);
            cube.transform.position = at + new Vector3(0f, 1f, 0f);
            cube.transform.localScale = new Vector3(1f, 2f, 1f);
            cube.GetComponent<Renderer>().sharedMaterial = blockMaterial;
            cube.SetActive(false);
            var block = cube.AddComponent<BreakableObject>();
            block.pieces = pieces;
            block.holdTogether = false;
            cube.SetActive(true);
            return block;
        }

        bool AllReady()
        {
            foreach (var o in standing) if (o && !o.IsReady && o.Cutting.CutsAhead) return false;
            return true;
        }

        // Every object is struck in the same frame, low on one side, as by something driving through the row.
        void BreakAll()
        {
            foreach (var o in standing)
            {
                if (!o) continue;
                var box = o.TryGetComponent<Renderer>(out var drawn) ? drawn.bounds : new Bounds(o.transform.position, Vector3.one);
                var point = box.center + new Vector3(-0.9f * box.extents.x, -0.3f * box.extents.y, 0f);
                o.Break(point, new Vector3(6f, 1f, 0f), o.BreakEnergy);
            }
        }

        int Moving()
        {
            int moving = 0;
            foreach (var o in standing)
            {
                if (!o) continue;
                foreach (var piece in o.Pieces) if (piece && !piece.IsSleeping()) moving++;
            }
            return moving;
        }

        // Where every piece is, to the centimetre, as one number.
        uint Checksum()
        {
            var sum = new PlaceSum();
            foreach (var o in standing)
            {
                if (!o) continue;
                foreach (var piece in o.Pieces)
                    if (piece) sum.Add(stage.InverseTransformPoint(piece.position));
            }

            return sum.Value;
        }

        void Clear()
        {
            standing.Clear();
            ClearBuildings();
            if (row) Destroy(row.gameObject);
            row = null;
        }
    }
}
