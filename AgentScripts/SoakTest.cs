using System; using System.IO; using UnityEngine; using UnityEditor; using UnityEngine.Profiling; using TheDescent.Core; using TheDescent.Player;
/// <summary>Play mode endurance test: visits the seven floors in turn with everything running and logs memory once per round. Arg: "output file|minutes".</summary>
public static class SoakTest
{
    static double end, next; static int step, frames; static string file;
    public static string Main(string arg)
    {
        if (!Application.isPlaying) return "not playing";
        var a = arg.Split('|'); file = a[0]; end = Time.realtimeSinceStartupAsDouble + 60 * double.Parse(a[1]); next = 0; step = 0; frames = Time.frameCount;
        SaveManager.Instance.AutosaveEnabled = false; File.WriteAllText(file, ""); EditorApplication.update += Tick; return "started";
    }
    static void Tick()
    {
        double t = Time.realtimeSinceStartupAsDouble;
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
        if (t < next) return; next = t + 4;
        if (step % 7 == 0)
        {
            GC.Collect();
            File.AppendAllText(file, $"round {step / 7} frames={Time.frameCount - frames} managed={Profiler.GetMonoUsedSizeLong() / 1048576} MB total={Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB objects={Resources.FindObjectsOfTypeAll<UnityEngine.Object>().Length}\n");
        }
        if (t > end) { File.AppendAllText(file, "DONE\n"); EditorApplication.update -= Tick; return; }
        var fm = FloorManager.Instance; fm.SetCurrentFloor(7 - step % 7); step++;
        if (GameStateManager.Instance.State == GameState.Dialogue) GameStateManager.Instance.SetState(GameState.Playing);
        PlayerController.Instance.Teleport(fm.Current.root.transform.position + new Vector3(0, 0.05f, -9f), Quaternion.Euler(0, 180, 0));
    }
}
