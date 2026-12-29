using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    // What the report says of this benchmark, and of where it ran.
    public partial class RuptureBenchmark : IBenchmarkRun
    {
        bool IBenchmarkRun.OfBuildings => building;

        string IBenchmarkRun.Earlier => compareWith;

        float IBenchmarkRun.Tolerance => tolerance;

        string IBenchmarkRun.Broken
        {
            get
            {
                if (building) return $"{building.name}, a baked building of {building.PieceCount} pieces, brought down whole{(marks > 0 ? $", with {marks} bullet marks on each" : string.Empty)}{(strikes > 0 ? $", and its rubble struck by {strikes} balls" : string.Empty)}";
                if (template) return $"{template.name}, {template.pieces} pieces asked";
                return $"a concrete block of 1 x 2 x 1 m, {pieces} pieces asked";
            }
        }

        string IBenchmarkRun.WhereShort => Application.isEditor ? "in the Editor" : Debug.isDebugBuild ? "development build" : "release build";

        string IBenchmarkRun.Where
        {
            get
            {
                string player = Application.isEditor ? "the Editor (a built game is faster: measure there for numbers to rely on)" : Debug.isDebugBuild ? "a development build" : "a release build";
                string pipeline = GraphicsSettings.currentRenderPipeline ? GraphicsSettings.currentRenderPipeline.GetType().Name : "Built-in pipeline";
                return $"Ran in {player}, Unity {Application.unityVersion}, {SystemInfo.graphicsDeviceType}, {pipeline}{System.Environment.NewLine}"
                    + $"{SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}, {Screen.width} x {Screen.height}, quality \"{QualitySettings.names[QualitySettings.GetQualityLevel()]}\", "
                    + $"shadows {(shadows ? "on" : "off")}, physics step {BenchmarkReport.F(Mathf.Round(Time.fixedDeltaTime * 1000f))} ms";
            }
        }
    }
}
