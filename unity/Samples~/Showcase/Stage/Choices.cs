using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rupture.Showcase
{
    /// <summary>How fine the picture is.</summary>
    enum Picture
    {
        /// <summary>For a laptop without a graphics card of its own.</summary>
        Low,

        /// <summary>Between the two.</summary>
        Medium,

        /// <summary>All of it.</summary>
        High,
    }

    /// <summary>What the player chose in the menu. It is kept for the next time.</summary>
    sealed class Choices
    {
        const string Fine = "showcase sharpness", Loud = "showcase volume";     // what they are kept as
        const float UsualVolume = 0.8f;

        /// <summary>Whether it plays on a web page. There it has no bounced light, no window of its own and nothing to quit. (A test sets it, to draw as it does there.)</summary>
        internal static bool Browser { get; set; } = Application.platform == RuntimePlatform.WebGLPlayer;

        static readonly Color sky = Style.Hex("d6d3cc");

        readonly UniversalAdditionalCameraData view;
        readonly VolumeProfile air;
        readonly Rig rig;
        readonly bool keeps;
        readonly RenderPipelineAsset usual = QualitySettings.renderPipeline;
        readonly int waits = QualitySettings.vSyncCount;
        readonly PixelLimit limit;
        Picture picture;
        float volume;

        /// <summary>Initializes a new instance of the <see cref="Choices"/> class, as they were left.</summary>
        /// <param name="eye">The camera.</param>
        /// <param name="air">The air of the hall, and how the picture is developed.</param>
        /// <param name="rig">The light.</param>
        /// <param name="keeps">Reads and writes them. A film begins the same every time.</param>
        internal Choices(Camera eye, VolumeProfile air, Rig rig, bool keeps)
        {
            (view, limit, this.air, this.rig, this.keeps) = (eye.GetUniversalAdditionalCameraData(), new PixelLimit(eye), air, rig, keeps);
            int best = (int)(Browser ? Picture.Medium : Picture.High);
            Picture = (Picture)Mathf.Clamp(keeps ? PlayerPrefs.GetInt(Fine, best) : best, 0, 2);
            QualitySettings.vSyncCount = keeps ? 1 : 0;
            Volume = keeps ? PlayerPrefs.GetFloat(Loud, UsualVolume) : UsualVolume;
        }

        /// <summary>How fine the picture is.</summary>
        internal Picture Picture
        {
            get => picture;
            set => Draw(value);
        }

        // (How many pixels are drawn.)
        static float Most(Picture how) => how switch { Picture.High => 5e6f, Picture.Medium => 3.6e6f, _ => 2.4e6f };

        // (What costs most and is missed least goes first: the light that bounces and what the floor mirrors.)
        void Draw(Picture how)
        {
            picture = how;
            if (keeps) PlayerPrefs.SetInt(Fine, (int)how);
            // (The showcase draws with settings of its own, whatever the project it is in has.)
            limit.Use(Stores.Get<UniversalRenderPipelineAsset>(how.ToString()), Most(how));
            bool bounces = how == Picture.High && SystemInfo.supportsComputeShaders && !Browser;
            if (air.TryGet(out SurfaceCacheGIVolumeOverride light)) light.active = bounces;
            rig.Mirror(how != Picture.Low);
            // (On a web page one thread gives the card all it draws, so what moves is drawn less often there: for one lamp, and not for the contact shadows.)
            bool few = Browser && how != Picture.High;
            rig.Cast(few);
            if (Browser) limit.Touch(!few);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = sky * (bounces ? 0.2f : 0.35f);
            view.antialiasing = how == Picture.Low ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }

        /// <summary>How loud it is, 0 to 1.</summary>
        internal float Volume
        {
            get => volume;
            set => Hear(value);
        }

        void Hear(float loud)
        {
            volume = loud;
            if (keeps) PlayerPrefs.SetFloat(Loud, loud);
            AudioListener.volume = loud * loud;
        }

        /// <summary>Whether it fills the screen.</summary>
        internal static bool Full
        {
            get => UnityEngine.Screen.fullScreen;
            set => Fill(value);
        }

        static void Fill(bool whole)
        {
            if (Browser)
            {
                UnityEngine.Screen.fullScreen = whole;
                return;
            }

            var all = UnityEngine.Screen.currentResolution;
            if (whole) UnityEngine.Screen.SetResolution(all.width, all.height, FullScreenMode.FullScreenWindow);
            else UnityEngine.Screen.SetResolution(Mathf.Min(1600, all.width * 4 / 5), Mathf.Min(900, all.height * 4 / 5), FullScreenMode.Windowed);
        }

        /// <summary>Leaves the project as it was.</summary>
        internal void PutBack()
        {
            QualitySettings.renderPipeline = usual;
            limit.Dispose();
            QualitySettings.vSyncCount = waits;
            AudioListener.volume = 1f;
        }
    }
}
