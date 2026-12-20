using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TheDescent.Player;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheDescent.Core
{
    /// <summary>
    /// Measures real performance in the built game.
    ///  - F3 shows a small overlay: FPS, CPU and GPU frame time, GC allocation, active/shadowed lights.
    ///  - Command line "-benchmark": removes the frame cap, samples six camera views (2× Kat 7, 2× Kat 5, 1× Kat 4, 1× Kat 3) for a few
    ///    seconds each, writes benchmark.txt next to the save files and quits.
    ///    Optional "-quality N" (0..3) picks the graphics level for the run.
    /// Hidden and idle (one key check per frame) unless used.
    /// </summary>
    public class PerformanceMonitor : MonoBehaviour
    {
        [SerializeField] private TMP_Text overlay;
        [SerializeField] private float sampleSeconds = 6f;

        public static bool BenchmarkMode { get; private set; }
        public static bool PerfLogMode { get; private set; } // "-perflog": measure with the player's real settings (cap, VSync) and quit

        private readonly FrameTiming[] timings = new FrameTiming[1];
        private ProfilerRecorder gcRecorder;
        private bool visible;
        private float accum, cpuAccum, gpuAccum; private long gcAccum; private int frames;
        private float nextRefresh;
        private readonly StringBuilder sb = new StringBuilder(256);

        public void Configure(TMP_Text text) => overlay = text;

        private void Awake()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-benchmark") BenchmarkMode = true;
                if (args[i] == "-perflog") PerfLogMode = true;
                if (args[i] == "-quality" && i + 1 < args.Length && int.TryParse(args[i + 1], out int q) && GraphicsSettingsManager.Instance != null)
                {
                    GraphicsSettingsManager.Instance.SetQualityPreset(q);
                    GraphicsSettingsManager.Instance.Apply(false);
                }
            }
            if (overlay != null) overlay.gameObject.SetActive(false);
        }

        private void OnEnable() => gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        private void OnDisable() => gcRecorder.Dispose();

        private void Start()
        {
            if (BenchmarkMode) StartCoroutine(RunBenchmark());
            else if (PerfLogMode) StartCoroutine(RunPerfLog());
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                visible = !visible;
                if (overlay != null) overlay.gameObject.SetActive(visible);
            }
            if (!visible && !BenchmarkMode) return;

            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
            {
                cpuAccum += (float)timings[0].cpuFrameTime;
                gpuAccum += (float)timings[0].gpuFrameTime;
            }
            accum += Time.unscaledDeltaTime;
            gcAccum += gcRecorder.LastValue;
            frames++;

            if (visible && overlay != null && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.5f;
                sb.Clear();
                sb.Append("FPS ").Append(Mathf.RoundToInt(frames / Mathf.Max(accum, 0.0001f)))
                  .Append("   CPU ").Append((cpuAccum / frames).ToString("F1")).Append(" ms")
                  .Append("   GPU ").Append((gpuAccum / frames).ToString("F1")).Append(" ms")
                  .Append("\nGC ").Append(gcAccum / frames / 1024f > 0 ? (gcAccum / frames / 1024f).ToString("F1") : "0").Append(" KB/kare")
                  .Append("   Işık ").Append(LightBudget.Instance != null ? LightBudget.Instance.ActiveLights : 0)
                  .Append(" (gölgeli ").Append(LightBudget.Instance != null ? LightBudget.Instance.ShadowedLights : 0).Append(')')
                  .Append("   ").Append(QualitySettings.names[QualitySettings.GetQualityLevel()]);
                overlay.SetText(sb);
                accum = cpuAccum = gpuAccum = 0; gcAccum = 0; frames = 0;
            }
        }

        private IEnumerator RunBenchmark()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var report = new StringBuilder();
            report.AppendLine($"The Descent benchmark  {System.DateTime.Now}");
            report.AppendLine($"GPU: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})  CPU: {SystemInfo.processorType}  RAM: {SystemInfo.systemMemorySize} MB");
            report.AppendLine($"Resolution: {Screen.width}x{Screen.height}  Quality: {QualitySettings.names[QualitySettings.GetQualityLevel()]}");

            // Skip menus / tutorial so only the world is measured.
            yield return new WaitForSecondsRealtime(1f);
            GameStateManager.Instance.SetState(GameState.Playing);
            PlayerController player = FindFirstObjectByType<PlayerController>();

            var views = new (string name, Vector3 pos, float yaw)[]
            {
                ("Hücre (spawn)", player.transform.position, player.transform.eulerAngles.y),
                ("Salon (geniş görüş)", new Vector3(-4f, player.transform.position.y, -12f), 40f),
            };
            foreach (var v in views)
            {
                player.Teleport(v.pos, Quaternion.Euler(0, v.yaw, 0));
                yield return new WaitForSecondsRealtime(2f); // settle (light budget, streaming)
                yield return Sample(v.name, report);
            }

            // Floor 5: the greenhouse is the largest open space; the manifold view adds the steam burst.
            FloorEntry f5 = FloorManager.Instance != null ? FloorManager.Instance.GetFloor(5) : null;
            if (f5 != null)
            {
                FloorManager.Instance.SetCurrentFloor(5);
                Vector3 o = f5.root.transform.position;
                var rig = player.GetComponent<TheDescent.CameraSystem.PlayerCameraRig>();
                player.Teleport(o + new Vector3(0f, 0f, -10.5f), Quaternion.Euler(0, 180f, 0));
                if (rig != null) rig.SetYaw(180f);
                yield return new WaitForSecondsRealtime(2f);
                yield return Sample("Kat 5 sera (geniş)", report);
                player.Teleport(o + new Vector3(8.5f, 0f, -23f), Quaternion.Euler(0, 90f, 0));
                if (rig != null) rig.SetYaw(90f);
                var steam = FindFirstObjectByType<TheDescent.Puzzles.SteamCloud>();
                if (steam != null) steam.Burst(12f);
                yield return new WaitForSecondsRealtime(1f);
                yield return Sample("Kat 5 vanalar + buhar", report);
            }

            // Floor 4: the generator hall (largest room, spinning flywheels, the guard's lamp).
            FloorEntry f4 = FloorManager.Instance != null ? FloorManager.Instance.GetFloor(4) : null;
            if (f4 != null)
            {
                FloorManager.Instance.SetCurrentFloor(4);
                var rig4 = player.GetComponent<TheDescent.CameraSystem.PlayerCameraRig>();
                player.Teleport(f4.root.transform.position + new Vector3(0f, 0f, -10.6f), Quaternion.Euler(0, 180f, 0));
                if (rig4 != null) rig4.SetYaw(180f);
                yield return new WaitForSecondsRealtime(2f);
                yield return Sample("Kat 4 jeneratör salonu", report);
            }

            // Floor 3: the dining hall looking into the ward corridor (most characters and lamps in view).
            FloorEntry f3 = FloorManager.Instance != null ? FloorManager.Instance.GetFloor(3) : null;
            if (f3 != null)
            {
                FloorManager.Instance.SetCurrentFloor(3);
                var rig3 = player.GetComponent<TheDescent.CameraSystem.PlayerCameraRig>();
                player.Teleport(f3.root.transform.position + new Vector3(14f, 0f, -22.5f), Quaternion.Euler(0, 315f, 0));
                if (rig3 != null) rig3.SetYaw(315f);
                yield return new WaitForSecondsRealtime(2f);
                yield return Sample("Kat 3 yemekhane", report);
            }

            // Floor 2: archive hall from the entry gate (shelf maze, beacons, both hunters).
            FloorEntry f2 = FloorManager.Instance != null ? FloorManager.Instance.GetFloor(2) : null;
            if (f2 != null)
            {
                FloorManager.Instance.SetCurrentFloor(2);
                var rig2 = player.GetComponent<TheDescent.CameraSystem.PlayerCameraRig>();
                player.Teleport(f2.root.transform.position + new Vector3(0f, 0f, -14f), Quaternion.Euler(0, 200f, 0));
                if (rig2 != null) rig2.SetYaw(200f);
                yield return new WaitForSecondsRealtime(2f);
                yield return Sample("Kat 2 arşiv", report);
            }

            // Floor 1: the void, looking at the shutdown station under the one shadowed light.
            FloorEntry f1 = FloorManager.Instance != null ? FloorManager.Instance.GetFloor(1) : null;
            if (f1 != null)
            {
                FloorManager.Instance.SetCurrentFloor(1);
                var rig1 = player.GetComponent<TheDescent.CameraSystem.PlayerCameraRig>();
                player.Teleport(f1.root.transform.position + new Vector3(6f, 0f, -18f), Quaternion.Euler(0, 210f, 0));
                if (rig1 != null) rig1.SetYaw(210f);
                yield return new WaitForSecondsRealtime(2f);
                yield return Sample("Kat 1 temel", report);
            }

            string path = Path.Combine(Application.persistentDataPath, "benchmark.txt");
            File.WriteAllText(path, report.ToString());
            Debug.Log(report.ToString());
            Application.Quit();
        }

        private IEnumerator RunPerfLog()
        {
            yield return new WaitForSecondsRealtime(3f);
            var report = new StringBuilder();
            report.AppendLine($"perflog vSyncCount={QualitySettings.vSyncCount} targetFrameRate={Application.targetFrameRate} refresh={Screen.currentResolution.refreshRateRatio.value:F0}Hz mode={Screen.fullScreenMode} state={GameStateManager.Instance.State}");
            yield return Sample("Gerçek ayarlar", report);
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "perflog.txt"), report.ToString());
            Application.Quit();
        }

        private IEnumerator Sample(string label, StringBuilder report)
        {
            var frameMs = new List<float>(2048);
            float cpu = 0, gpu = 0; long gc = 0; int gcFrames = 0; int n = 0;
            var proc = System.Diagnostics.Process.GetCurrentProcess();
            proc.Refresh();
            double cpuStart = proc.TotalProcessorTime.TotalMilliseconds;
            float end = Time.realtimeSinceStartup + sampleSeconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                frameMs.Add(Time.unscaledDeltaTime * 1000f);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0) { cpu += (float)timings[0].cpuFrameTime; gpu += (float)timings[0].gpuFrameTime; n++; }
                gc += gcRecorder.LastValue; if (gcRecorder.LastValue > 0) gcFrames++;
            }
            proc.Refresh();
            double processCpu = (proc.TotalProcessorTime.TotalMilliseconds - cpuStart) / (sampleSeconds * 1000.0) * 100.0;
            frameMs.Sort();
            float avg = 0; foreach (float f in frameMs) avg += f; avg /= frameMs.Count;
            report.AppendLine($"[{label}] frames={frameMs.Count}  avg={avg:F2} ms ({1000f / avg:F0} FPS)  p50={frameMs[frameMs.Count / 2]:F2}  p99={frameMs[(int)(frameMs.Count * 0.99f)]:F2}  " +
                              $"CPU={(n > 0 ? cpu / n : 0):F2} ms  GPU={(n > 0 ? gpu / n : 0):F2} ms  GC={gc / 1024} KB total, {gcFrames} frames allocated  " +
                              $"lights={LightBudget.Instance?.ActiveLights} shadowed={LightBudget.Instance?.ShadowedLights}  mem={System.GC.GetTotalMemory(false) / 1048576} MB managed  processCPU={processCpu:F0}% of one core");
        }
    }
}
