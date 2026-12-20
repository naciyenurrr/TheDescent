using UnityEditor;
public static class FlipModel { public static string Main(string v) { PlayerSettings.useFlipModelSwapchain = v == "on"; AssetDatabase.SaveAssets(); return "useFlipModelSwapchain=" + PlayerSettings.useFlipModelSwapchain; } }
