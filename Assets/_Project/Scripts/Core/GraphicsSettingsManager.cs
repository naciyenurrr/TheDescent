using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheDescent.Core
{
    /// <summary>Player-facing graphics options. Saved as JSON in PlayerPrefs.</summary>
    [Serializable]
    public class GraphicsOptions
    {
        public int qualityLevel = 2;          // 0 Düşük, 1 Orta, 2 Yüksek, 3 Ultra
        public int width;                     // 0 = native
        public int height;
        public int windowMode = 0;            // 0 tam ekran (pencereli), 1 özel tam ekran, 2 pencere
        public bool vSync = true;
        public int frameRateLimit = 60;       // 0 = sınırsız
        public int shadowQuality = 3;         // 0 kapalı, 1 düşük, 2 orta, 3 yüksek
        public int postQuality = 2;           // 0 düşük, 1 orta, 2 yüksek
        public int textureQuality = 0;        // 0 tam, 1 yarım, 2 çeyrek çözünürlük
    }

    /// <summary>
    /// Applies graphics options: quality level, resolution, window mode, VSync, frame rate limit,
    /// shadow budget (through <see cref="LightBudget"/>), post-processing and texture quality.
    /// The frame rate limit is the single biggest saving: without it the GPU renders hundreds of
    /// frames per second that the monitor never shows.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class GraphicsSettingsManager : MonoBehaviour
    {
        private const string PrefsKey = "TheDescent.Graphics.v1";

        public static GraphicsSettingsManager Instance { get; private set; }

        public static readonly string[] QualityNames = { "Düşük", "Orta", "Yüksek", "Ultra" };
        public static readonly int[] FrameRateOptions = { 30, 60, 75, 120, 144, 0 };

        [SerializeField] private Volume postVolume;
        [SerializeField] private Camera mainCamera;

        public GraphicsOptions Options { get; private set; } = new GraphicsOptions();
        public event Action<GraphicsOptions> Applied;

        private VolumeProfile runtimeProfile;
        private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        public IReadOnlyList<Vector2Int> Resolutions => resolutions;

        public void Configure(Volume volume, Camera cam) { postVolume = volume; mainCamera = cam; }

        private void Awake()
        {
            Instance = this;
            foreach (Resolution r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (v.x >= 1024 && !resolutions.Contains(v)) resolutions.Add(v);
            }
            if (resolutions.Count == 0) resolutions.Add(new Vector2Int(Screen.width, Screen.height));
            Load();
            Apply(false);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Picking a preset also resets shadows / post / textures to that preset's values.</summary>
        public void SetQualityPreset(int level)
        {
            level = Mathf.Clamp(level, 0, QualityNames.Length - 1);
            Options.qualityLevel = level;
            Options.shadowQuality = new[] { 1, 2, 3, 3 }[level];
            Options.postQuality = new[] { 0, 1, 2, 2 }[level];
            Options.textureQuality = level == 0 ? 1 : 0;
        }

        public void Apply(bool save = true)
        {
            GraphicsOptions o = Options;

            if (QualitySettings.GetQualityLevel() != o.qualityLevel && o.qualityLevel < QualitySettings.names.Length)
                QualitySettings.SetQualityLevel(o.qualityLevel, true);

            // With VSync on, Unity ignores targetFrameRate and renders at the monitor's refresh rate
            // (144 Hz on many laptops). A frame limit below the refresh rate therefore wins over VSync.
            double refresh = Screen.currentResolution.refreshRateRatio.value;
            bool limitBelowRefresh = o.frameRateLimit > 0 && (refresh <= 0 || o.frameRateLimit < refresh - 1);
            QualitySettings.vSyncCount = o.vSync && !limitBelowRefresh ? 1 : 0;
            Application.targetFrameRate = o.frameRateLimit > 0 ? o.frameRateLimit : (o.vSync ? -1 : 300);
            QualitySettings.globalTextureMipmapLimit = Mathf.Clamp(o.textureQuality, 0, 2);

#if !UNITY_EDITOR
            FullScreenMode mode = o.windowMode == 0 ? FullScreenMode.FullScreenWindow
                                : o.windowMode == 1 ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.Windowed;
            int w = o.width > 0 ? o.width : Screen.currentResolution.width;
            int h = o.height > 0 ? o.height : Screen.currentResolution.height;
            if (Screen.width != w || Screen.height != h || Screen.fullScreenMode != mode) Screen.SetResolution(w, h, mode);
#endif

            ApplyPost(o.postQuality);
            if (LightBudget.Instance != null) LightBudget.Instance.SetShadowQuality(o.shadowQuality);

            if (save) Save();
            Applied?.Invoke(o);
        }

        private void ApplyPost(int level)
        {
            if (mainCamera != null)
            {
                var data = mainCamera.GetUniversalAdditionalCameraData();
                data.antialiasing = level == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = level >= 2 ? AntialiasingQuality.High : AntialiasingQuality.Medium;
            }
            if (postVolume == null) return;
            // Work on a runtime copy so the profile asset on disk is never modified.
            if (runtimeProfile == null) { runtimeProfile = Instantiate(postVolume.sharedProfile); postVolume.profile = runtimeProfile; }

            if (runtimeProfile.TryGet(out FilmGrain grain)) grain.active = level >= 1;
            if (runtimeProfile.TryGet(out ChromaticAberration ca)) ca.active = level >= 1;
            if (runtimeProfile.TryGet(out Bloom bloom))
            {
                bloom.highQualityFiltering.Override(level >= 2);
                bloom.downscale.Override(level >= 2 ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter);
                bloom.maxIterations.Override(level >= 2 ? 6 : 4);
            }
        }

        private void Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try { Options = JsonUtility.FromJson<GraphicsOptions>(json) ?? new GraphicsOptions(); }
                catch (ArgumentException) { Options = new GraphicsOptions(); }
            }
            else Options.qualityLevel = Mathf.Min(QualitySettings.GetQualityLevel(), QualityNames.Length - 1);
        }

        private void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Options));
            PlayerPrefs.Save();
        }
    }
}
