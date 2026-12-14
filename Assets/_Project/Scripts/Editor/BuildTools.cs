using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// Windows release build. Each build goes into its own timestamped folder, so a previous
    /// working build is never overwritten; "Builds/Windows/Latest.txt" points at the newest one.
    /// Menu: The Descent > Build Windows Release
    /// </summary>
    public static class BuildTools
    {
        public const string Root = "Builds/Windows";

        [MenuItem("The Descent/Build Windows Release")]
        public static string BuildWindows()
        {
            // Direct3D 11 first: on this machine the D3D12 swap chain fails at startup.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12 });
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.usePlayerLog = true;
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            string folder = $"{Root}/TheDescent_{System.DateTime.Now:yyyyMMdd_HHmm}";
            Directory.CreateDirectory(folder);
            var options = new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = $"{folder}/TheDescent.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            string result = $"{s.result}: {options.locationPathName}  size={s.totalSize / 1048576} MB  time={s.totalTime.TotalSeconds:F0}s  errors={s.totalErrors} warnings={s.totalWarnings}";
            if (s.result == BuildResult.Succeeded) File.WriteAllText($"{Root}/Latest.txt", Path.GetFullPath(options.locationPathName));
            Debug.Log("[BuildTools] " + result);
            return result;
        }
    }
}
