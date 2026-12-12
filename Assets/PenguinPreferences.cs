using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal sealed class PenguinPreferences : IDisposable
{
    const string Prefix = "PenguinCar.";
    internal static readonly int[] FrameRates = { 30, 60, 120, 144, 240, -1 };
    internal static readonly string[] QualityNames = { "Performance", "Balanced", "High" };

    readonly Transform owner;
    readonly RenderPipelineAsset originalPipeline = QualitySettings.renderPipeline;
    readonly UniversalRenderPipelineAsset basePipeline =
        GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
    readonly int originalVSync = QualitySettings.vSyncCount;
    readonly int originalFrameRate = Application.targetFrameRate;
    readonly float originalVolume = AudioListener.volume;
    UniversalRenderPipelineAsset performancePipeline;
    Volume qualityVolume;
    VolumeProfile aoProfile;
    ScreenSpaceAmbientOcclusionVolumeOverride ambientOcclusion;
    int appliedQuality = -1;

    public bool Fullscreen;
    public bool VSync;
    public int FrameLimit;
    public int GraphicsQuality;
    public int VolumePercent;
    public int SensitivityPercent;
    public bool InvertY;

    public PenguinPreferences(Transform owner)
    {
        this.owner = owner;
        Load(useDefaults: false);
        Apply();
    }

    public Vector2 ScaleLook(Vector2 delta, float sensitivity)
    {
        Vector2 look = delta * (sensitivity * SensitivityPercent / 100f);
        if (InvertY) look.y = -look.y;
        return look;
    }

    public void RestoreDefaults()
    {
        Load(useDefaults: true);
        SaveAndApply();
    }

    void Load(bool useDefaults)
    {
        int Read(string name, int fallback, int min, int max) =>
            useDefaults ? fallback : Mathf.Clamp(PlayerPrefs.GetInt(Prefix + name, fallback), min, max);

        Fullscreen = Read(nameof(Fullscreen), 0, 0, 1) != 0;
        VSync = Read(nameof(VSync), originalVSync > 0 ? 1 : 0, 0, 1) != 0;
        FrameLimit = Read(nameof(FrameLimit), 2, 0, FrameRates.Length - 1);
        GraphicsQuality = Read(nameof(GraphicsQuality), 2, 0, QualityNames.Length - 1);
        VolumePercent = Read(nameof(VolumePercent), 100, 0, 100);
        SensitivityPercent = Read(nameof(SensitivityPercent), 100, 20, 200);
        InvertY = Read(nameof(InvertY), 0, 0, 1) != 0;
    }

    public void SaveAndApply()
    {
        Apply();
        PlayerPrefs.SetInt(Prefix + nameof(Fullscreen), Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(Prefix + nameof(VSync), VSync ? 1 : 0);
        PlayerPrefs.SetInt(Prefix + nameof(FrameLimit), FrameLimit);
        PlayerPrefs.SetInt(Prefix + nameof(GraphicsQuality), GraphicsQuality);
        PlayerPrefs.SetInt(Prefix + nameof(VolumePercent), VolumePercent);
        PlayerPrefs.SetInt(Prefix + nameof(SensitivityPercent), SensitivityPercent);
        PlayerPrefs.SetInt(Prefix + nameof(InvertY), InvertY ? 1 : 0);
        PlayerPrefs.Save();
    }

    void Apply()
    {
        if (!Application.isEditor)
        {
            var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (Screen.fullScreenMode != mode) Screen.fullScreenMode = mode;
        }

        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = VSync ? -1 : FrameRates[FrameLimit];
        AudioListener.volume = VolumePercent / 100f;
        ApplyGraphicsQuality();
    }

    void ApplyGraphicsQuality()
    {
        if (appliedQuality == GraphicsQuality || !basePipeline) return;
        appliedQuality = GraphicsQuality;
        if (GraphicsQuality == 2)
        {
            QualitySettings.renderPipeline = originalPipeline;
            if (ambientOcclusion) ambientOcclusion.active = false;
            return;
        }

        if (!performancePipeline)
        {
            performancePipeline = UnityEngine.Object.Instantiate(basePipeline);
            performancePipeline.name = "PenguinCar Graphics Settings";
            var volumeObject = new GameObject("Graphics Settings Volume");
            volumeObject.transform.SetParent(owner, false);
            qualityVolume = volumeObject.AddComponent<Volume>();
            qualityVolume.isGlobal = true;
            qualityVolume.priority = 100;
            aoProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            qualityVolume.sharedProfile = aoProfile;
            ambientOcclusion = aoProfile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
            ambientOcclusion.mode = ScreenSpaceAmbientOcclusionMode.SSAO;
            ambientOcclusion.quality = ScreenSpaceAmbientOcclusionQuality.Custom;
            ambientOcclusion.downsample = true;
        }

        bool balanced = GraphicsQuality == 1;
        performancePipeline.renderScale = balanced ? .9f : .75f;
        performancePipeline.shadowDistance = balanced ? 30 : 22;
        performancePipeline.shadowCascadeCount = balanced ? 2 : 1;
        performancePipeline.mainLightShadowmapResolution = balanced ? 2048 : 1024;
        ambientOcclusion.active = true;
        ambientOcclusion.intensity = balanced ? .4f : 0;
        QualitySettings.renderPipeline = performancePipeline;
    }

    public void Dispose()
    {
        QualitySettings.vSyncCount = originalVSync;
        Application.targetFrameRate = originalFrameRate;
        AudioListener.volume = originalVolume;
        QualitySettings.renderPipeline = originalPipeline;
        if (qualityVolume) UnityEngine.Object.Destroy(qualityVolume.gameObject);
        if (ambientOcclusion) UnityEngine.Object.Destroy(ambientOcclusion);
        if (aoProfile) UnityEngine.Object.Destroy(aoProfile);
        if (performancePipeline) UnityEngine.Object.Destroy(performancePipeline);
    }
}
