using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rupture.Showcase
{
    /// <summary>
    /// Draws no more pixels than a graphics card keeps up with. Light is worked out for each of them, and a 5K screen has five times as many as a 1080p
    /// one. The rest of the picture is made from those that are drawn and the frames before; what is written over it stays as sharp as the screen.
    /// </summary>
    sealed class PixelLimit : IDisposable
    {
        const float Coarsest = 0.5f;       // with a smaller share of the pixels, each way, bricks run together
        const float InBrowser = 0.5f;      // of what a program draws: one thread does all the work there, and Unity cannot make the rest from earlier frames

        readonly Camera eye;
        UniversalRenderPipelineAsset own;
        float most, authored;
        int samples;
        Vector2Int fitted;

        /// <summary>Initializes a new instance of the <see cref="PixelLimit"/> class.</summary>
        /// <param name="eye">The camera whose picture it is.</param>
        internal PixelLimit(Camera eye)
        {
            this.eye = eye;
            RenderPipelineManager.beginContextRendering += Fit;
        }

        // (Made of the frames before it, the picture needs a card that computes. In a browser it is only made larger.)
        static bool Can => SystemInfo.supportsComputeShaders && !Choices.Browser;

        /// <summary>Draws with these settings from now on.</summary>
        /// <param name="settings">The settings. A copy of them is used: they are a file of the project.</param>
        /// <param name="pixels">How many are drawn at most.</param>
        internal void Use(UniversalRenderPipelineAsset settings, float pixels)
        {
            var before = own;
            own = UnityEngine.Object.Instantiate(settings);
            (most, authored, samples, fitted) = (Choices.Browser ? pixels * InBrowser : pixels, own.renderScale, own.msaaSampleCount, default);
            QualitySettings.renderPipeline = own;
            if (before) UnityEngine.Object.Destroy(before);
        }

        /// <summary>Whether it is darker where things touch. For that everything is drawn once more. (Not in the editor: it changes a file of the project.)</summary>
        /// <param name="on">Whether it is.</param>
        internal void Touch(bool on)
        {
            foreach (var one in own.rendererDataList)
                foreach (var feature in one.rendererFeatures)
                    if (feature is ScreenSpaceAmbientOcclusion) feature.SetActive(on);
        }

        void Fit(ScriptableRenderContext context, System.Collections.Generic.List<Camera> cameras)
        {
            if (!eye) return;
            var size = new Vector2Int(eye.pixelWidth, eye.pixelHeight);
            if (size == fitted || RenderPipelineManager.currentPipeline is not UniversalRenderPipeline pipeline) return;
            fitted = size;
            float share = Mathf.Clamp(Mathf.Sqrt(most / Mathf.Max(1f, (float)size.x * size.y)), Coarsest, authored);
            bool all = share > 0.99f || !Can || !pipeline.SetUpscaler("unity.stp");
            if (all) pipeline.SetUpscaler("unity.auto");
            own.renderScale = share;
            // (It smooths the edges itself, and does so only when nothing else has.)
            own.msaaSampleCount = all ? samples : 1;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            RenderPipelineManager.beginContextRendering -= Fit;
            if (own) UnityEngine.Object.Destroy(own);
        }
    }
}
