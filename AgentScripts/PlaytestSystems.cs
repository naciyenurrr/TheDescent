using System; using System.Collections; using System.IO; using System.Linq; using UnityEngine; using UnityEditor;
using TheDescent.Core; using TheDescent.Player; using TheDescent.Interaction; using TheDescent.Puzzles; using TheDescent.Inventory; using TheDescent.AI; using TheDescent.Audio;
/// <summary>Play mode test: archive radio, tension audio, fall guard; "prep" and "check" test that safes and conclusions survive saving. Arg: "run|file", "prep" or "check".</summary>
public static class PlaytestSystems
{
    static IEnumerator run; static float until; static string Out; static int ok, bad;
    public static string Main(string arg)
    {
        if (!Application.isPlaying) return "not playing";
        if (arg == "prep") return Prep();
        if (arg == "check") return State("after load");
        Out = arg.Substring(4); ok = bad = 0; File.WriteAllText(Out, ""); SaveManager.Instance.AutosaveEnabled = false;
        run = Go(); EditorApplication.update += Tick; return "started";
    }
    static string State(string when)
    {
        var l = FloorManager.Instance.Current.root.GetComponentInChildren<CodeLock>(true);
        return $"{when}: floor={FloorManager.Instance.Current.data.floorNumber} deductions={DeductionManager.Instance.SolvedCount} secrets={InventoryManager.Instance.SecretsFound}/{InventoryManager.Instance.SecretsTotal} safe7 solved={l.Solved} prompt='{l.Prompt}' clues={InventoryManager.Instance.Clues.Count}";
    }
    static string Prep()
    {
        var D = DeductionManager.Instance; var inv = InventoryManager.Instance;
        for (int i = 0; i < 3; i++) { inv.AddClue(D.All[i].first); inv.AddClue(D.All[i].second); D.TryLink(D.All[i].first, D.All[i].second, out _); }
        FloorManager.Instance.Current.root.GetComponentInChildren<CodeLock>(true).Submit("4140", out _);
        return "submitted 4140";
    }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
        if (Time.unscaledTime < until) return;
        try { if (!run.MoveNext()) { EditorApplication.update -= Tick; Line($"DONE ok={ok} bad={bad}"); return; } until = Time.unscaledTime + (float)run.Current; }
        catch (Exception e) { Line("EXC " + e); EditorApplication.update -= Tick; }
    }
    static void Line(string s) => File.AppendAllText(Out, s + "\n");
    static void Check(bool good, string what) { if (good) ok++; else bad++; Line((good ? "ok   " : "FAIL ") + what); }

    static IEnumerator Go()
    {
        var P = PlayerController.Instance; var I = P.GetComponent<PlayerInteractor>(); var gsm = GameStateManager.Instance; var cm = CaptureManager.Instance;
        FloorManager.Instance.SetCurrentFloor(2); gsm.SetState(GameState.Playing); yield return 0.5f;
        Transform r = FloorManager.Instance.Current.root.transform; var hunters = r.GetComponentsInChildren<GuardAI>();
        // tension: calm in the lift lobby, rising beside a hunter
        var ten = UnityEngine.Object.FindFirstObjectByType<TensionAudio>(); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        T Get<T>(string n) => (T)typeof(TensionAudio).GetField(n, F).GetValue(ten);
        P.Teleport(r.position + new Vector3(0, 0.05f, -5.6f), Quaternion.identity); yield return 4f;
        float calm = ten.Danger; float calmHeart = Get<AudioSource>("heart").volume;
        P.Teleport(hunters[0].transform.position - hunters[0].transform.forward * 4f + Vector3.up * 0.05f, hunters[0].transform.rotation); yield return 1f;
        float d = hunters.Min(h => h.DistanceToPlayer), unseen = ten.Danger; // unseen, it follows distance alone: (1 - d/9) * 0.8
        Check(unseen > 0.05f && Mathf.Abs(unseen - (1f - d / 9f) * 0.8f) < 0.15f || cm.Hunted, $"behind a hunter at {d:F1} m: danger {unseen:F2}, hunted {cm.Hunted}");
        P.Teleport(hunters[0].transform.position + hunters[0].transform.forward * 4f + Vector3.up * 0.05f, hunters[0].transform.rotation);
        float peak = 0f, heart = 0f, music = 0f, red = 0f;
        for (int i = 0; i < 12; i++) { yield return 0.2f; peak = Mathf.Max(peak, ten.Danger); heart = Mathf.Max(heart, Get<AudioSource>("heart").volume); music = Mathf.Max(music, Get<AudioSource>("music").volume); red = Mathf.Max(red, Get<CanvasGroup>("vignette").alpha); }
        Check(calm < 0.1f && calmHeart < 0.02f, $"calm far away: danger {calm:F2}, heart {calmHeart:F2}");
        Check(peak > 0.7f && heart > 0.2f && music > 0.2f && red > 0.1f, $"hunted: danger {peak:F2}, heart {heart:F2}, music {music:F2}, red edge {red:F2}");
        // radio: both hunters calm, then switched on; player waits in the lobby
        while (cm.IsCapturing || Time.time < CaptureManager.GraceUntil) yield return 0.5f; // freshly respawned players are ignored for a moment
        P.Teleport(r.position + new Vector3(0, 0.05f, -5.6f), Quaternion.identity); foreach (var h in hunters) h.ResetGuard(P.transform.position); yield return 1f;
        var radio = r.GetComponentInChildren<NoiseLure>(true); Vector3 at = radio.transform.position; float d0 = hunters.Min(h => Vector3.Distance(h.transform.position, at)), dMin = d0;
        radio.Interact(I); string first = ""; yield return 0.5f; first = string.Join("/", hunters.Select(h => h.State));
        for (int i = 0; i < 40 && dMin > 3f; i++) { yield return 0.5f; dMin = Mathf.Min(dMin, hunters.Min(h => Vector3.Distance(h.transform.position, at))); }
        Check(dMin < 5f && dMin < d0, $"radio pulls the hunters: {d0:F1} m -> {dMin:F1} m, states {first}"); Check(!radio.CanInteract(I), "radio cools down");
        // fall guard
        cm.SetCheckpoint(r.position + new Vector3(0, 0.05f, -5.6f), Quaternion.identity); P.Teleport(r.position + new Vector3(40f, -6f, 0), Quaternion.identity); yield return 0.6f;
        Check(Vector3.Distance(P.transform.position, r.position + new Vector3(0, 0, -5.6f)) < 1f, $"fall guard returned the player to {P.transform.position - r.position}");
        yield return 0.1f;
    }
}
