using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>
    /// Times what the game's thread spends on drawing the scene, in release builds and on the web too, in every render pipeline.
    /// What the graphics card does with it is not in it.
    /// </summary>
    sealed class RuptureDrawMeter
    {
        long began;
        double ms;

        /// <summary>Starts timing.</summary>
        internal void Begin()
        {
            RenderPipelineManager.beginContextRendering += Starts;
            RenderPipelineManager.endContextRendering += Ends;
            Camera.onPreCull += Starts;
            Camera.onPostRender += Ends;
        }

        /// <summary>Stops timing.</summary>
        internal void End()
        {
            RenderPipelineManager.beginContextRendering -= Starts;
            RenderPipelineManager.endContextRendering -= Ends;
            Camera.onPreCull -= Starts;
            Camera.onPostRender -= Ends;
        }

        /// <summary>What drawing took since the last call, ms.</summary>
        internal float Take()
        {
            float took = (float)ms;
            ms = 0.0;
            return took;
        }

        void Starts(ScriptableRenderContext context, List<Camera> cameras) => began = cameras.Exists(IsGame) ? Stopwatch.GetTimestamp() : 0L;

        void Starts(Camera camera) => began = IsGame(camera) ? Stopwatch.GetTimestamp() : 0L;

        void Ends(ScriptableRenderContext context, List<Camera> cameras) => Ends();

        void Ends(Camera camera) => Ends();

        void Ends()
        {
            if (began == 0L) return;
            ms += (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency;
            began = 0L;
        }

        // (Not the Editor's own: its Scene view draws the same scene again.)
        static bool IsGame(Camera camera) => camera && camera.cameraType is CameraType.Game or CameraType.VR;
    }
}
