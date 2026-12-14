using System.Reflection;
using System.Text;
using TheDescent.Core;
using TheDescent.UI;
using UnityEngine;

public static class SettingsTest
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        var pause = Object.FindFirstObjectByType<PauseMenu>();
        var menu = SettingsMenu.Instance;
        switch (stage)
        {
            case "open":
                typeof(TutorialGuide).GetMethod("OnContinue", F).Invoke(Object.FindFirstObjectByType<TutorialGuide>(), null);
                typeof(PauseMenu).GetMethod("Toggle", F).Invoke(pause, null);
                typeof(PauseMenu).GetMethod("OpenSettings", F).Invoke(pause, null);
                break;
            case "low":
                typeof(SettingsMenu).GetMethod("Step", F).Invoke(menu, new object[] { 0, -1 }); // Yüksek -> Orta
                typeof(SettingsMenu).GetMethod("Step", F).Invoke(menu, new object[] { 0, -1 }); // Orta -> Düşük
                typeof(SettingsMenu).GetMethod("Apply", F).Invoke(menu, null);
                break;
            case "high":
                typeof(SettingsMenu).GetMethod("Step", F).Invoke(menu, new object[] { 0, +2 }); // Düşük -> Yüksek
                typeof(SettingsMenu).GetMethod("Apply", F).Invoke(menu, null);
                break;
            case "close":
                typeof(PauseMenu).GetMethod("Toggle", F).Invoke(pause, null); // Esc closes settings
                break;
        }
        var o = GraphicsSettingsManager.Instance.Options;
        sb.AppendLine($"state={GameStateManager.Instance.State} settingsOpen={menu.IsOpen} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} rp={QualitySettings.renderPipeline?.name} opt.shadow={o.shadowQuality} post={o.postQuality} tex={o.textureQuality} vsync={QualitySettings.vSyncCount} fps={Application.targetFrameRate} mip={QualitySettings.globalTextureMipmapLimit} shadowedLights={LightBudget.Instance.ShadowedLights}");
        return sb.ToString();
    }
}
