using System; using System.Collections; using System.IO; using System.Linq; using UnityEngine; using UnityEditor;
using TheDescent.Core; using TheDescent.Player; using TheDescent.Interaction; using TheDescent.Puzzles; using TheDescent.Inventory; using TheDescent.UI; using TheDescent.AI; using TheDescent.Audio;
/// <summary>Play mode test of the optional layer: safes, drawer, hints, evidence links, loudspeakers, broken glass, ambience. Arg: output text file.</summary>
public static class PlaytestExtras
{
    static IEnumerator run; static float until; static string Out; static int ok, bad;
    public static string Main(string file)
    {
        if (!Application.isPlaying) return "not playing";
        Out = file; ok = bad = 0; File.WriteAllText(Out, ""); SaveManager.Instance.AutosaveEnabled = false; Time.timeScale = 2f;
        foreach (var c in UnityEngine.Object.FindObjectsByType<TutorialGuide>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
        run = Go(); EditorApplication.update += Tick; return "started";
    }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
        if (Time.unscaledTime < until) return;
        try { if (!run.MoveNext()) { EditorApplication.update -= Tick; Time.timeScale = 1f; Line($"DONE ok={ok} bad={bad}"); return; } until = Time.unscaledTime + (float)run.Current; }
        catch (Exception e) { Line("EXC " + e); EditorApplication.update -= Tick; Time.timeScale = 1f; }
    }
    static void Line(string s) => File.AppendAllText(Out, s + "\n");
    static void Check(bool good, string what) { if (good) ok++; else bad++; Line((good ? "ok   " : "FAIL ") + what); }

    static IEnumerator Go()
    {
        var P = PlayerController.Instance; var I = P.GetComponent<PlayerInteractor>(); var inv = InventoryManager.Instance; var prog = ProgressionManager.Instance; var gsm = GameStateManager.Instance;
        for (int n = 7; n >= 1; n--)
        {
            FloorManager.Instance.SetCurrentFloor(n); gsm.SetState(GameState.Playing); yield return 0.2f;
            Transform root = FloorManager.Instance.Current.root.transform;
            foreach (var g in root.GetComponentsInChildren<GuardAI>(true)) g.enabled = false;
            foreach (var steam in root.GetComponentsInChildren<SteamCloud>(true)) steam.gameObject.SetActive(false); // vented rooms, as after the main puzzle
            foreach (var step in FloorManager.Instance.Current.data.objectives)
                if (step.HintLevels().Count() != 3 || step.HintLevels().Distinct().Count() != 3) Check(false, $"F{n} hints of '{step.text}'");
            // the safe: look at it, two wrong numbers, then the right one
            CodeLock l = root.GetComponentInChildren<CodeLock>(true); Transform safe = l.transform.parent;
            string seen = ""; int hitsLock = 0;
            foreach (var (fwd, side) in new[] { (1.5f, 0f), (1.1f, 0f), (1.1f, 0.5f), (1.1f, -0.5f), (1.9f, 0f) })
            {
                Vector3 at = safe.position + safe.forward * fwd + safe.right * side, to = safe.position - at; to.y = 0f;
                P.Teleport(at + Vector3.up * 0.05f, Quaternion.LookRotation(to)); yield return 0.7f;
                if (ReferenceEquals(I.Focused, l)) hitsLock++;
                seen += $" {(I.Focused as Component)?.name ?? "-"}(cam {Vector3.Distance(Camera.main.transform.position, P.transform.position):F1})";
            }
            Check(hitsLock >= 2, $"F{n} safe can be focused from {hitsLock}/5 spots:{seen}");
            l.Interact(I); yield return 0.1f;
            string wrong = l.Submit(new string('0', l.CodeLength), out _); bool stillShut = !l.Solved;
            string right = l.Submit(l.Answer, out _); for (int i = 0; i < 30 && !InspectPanel.Instance.IsOpen; i++) yield return 0.1f; yield return 0.1f;
            Check(stillShut && l.Solved && inv.Clues.Any(c => c.id == "SECRET_" + n), $"F{n} safe: wrong stays shut, right gives the record ({inv.SecretsFound}/{inv.SecretsTotal}), panel open={InspectPanel.Instance.IsOpen}");
            yield return 0.3f; InspectPanel.Instance.Close(); yield return 0.1f;
            Check(gsm.State == GameState.Playing, $"F{n} control returned after reading ({gsm.State})");
            var amb = GameObject.Find("Bed_A").GetComponent<AudioSource>(); var amb2 = GameObject.Find("Bed_B").GetComponent<AudioSource>();
            Check((amb.isPlaying && amb.clip.name == "AMB_F" + n) || (amb2.isPlaying && amb2.clip.name == "AMB_F" + n), $"F{n} ambience {amb.clip?.name}/{amb2.clip?.name}");
        }
        // drawer on 7
        FloorManager.Instance.SetCurrentFloor(7); yield return 0.2f;
        var drawer = FloorManager.Instance.Current.root.GetComponentsInChildren<OpenableContainer>(true).First(o => o.Prompt.StartsWith("Çekmece"));
        drawer.Interact(I); yield return 0.8f; Check(inv.HasClue("F7_ADA_FILE") && InspectPanel.Instance.IsOpen, "F7 drawer gives Ada's file"); yield return 0.2f; InspectPanel.Instance.Close(); yield return 0.1f;
        // surfaces
        foreach (var (n, p, want) in new[] { (4, new Vector3(0, 0.1f, -26f), FloorSurface.Metal), (5, new Vector3(0, 0.1f, -6f), FloorSurface.Tile), (5, new Vector3(3f, 0.1f, -12f), FloorSurface.Soil), (3, new Vector3(-8f, 0.1f, -15.5f), FloorSurface.Cloth), (7, new Vector3(5f, 0.1f, -9f), FloorSurface.Concrete) })
        { FloorManager.Instance.SetCurrentFloor(n); yield return 0.1f; var s = SurfaceAudio.Instance.SurfaceAt(FloorManager.Instance.Current.root.transform.position + p); Check(s == want, $"surface F{n} {s} (want {want})"); }
        // evidence
        var D = DeductionManager.Instance; foreach (var d in D.All) { inv.AddClue(d.first); inv.AddClue(d.second); }
        Check(D.TryLink(D.All[0].first, D.All[4].second, out _) == null, "unrelated clues do not link");
        Check(D.All.All(d => D.HasOpenLink(d.first)), "open links are announced");
        foreach (var d in D.All) { var r = D.TryLink(d.second, d.first, out bool isNew); if (r != d || !isNew || !prog.HasFlag(d.flag)) Check(false, "link " + d.flag); }
        Check(D.SolvedCount == D.TotalCount, $"all conclusions {D.SolvedCount}/{D.TotalCount}");
        // journal through its real buttons
        var journal = UnityEngine.Object.FindFirstObjectByType<JournalUI>(FindObjectsInactive.Include); gsm.SetState(GameState.Playing);
        journal.GetType().GetMethod("Toggle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(journal, null); yield return 0.2f;
        Check(journal.IsOpen && gsm.State == GameState.Dialogue, "journal opens"); journal.Select(3); yield return 0.3f;
        journal.GetType().GetMethod("Toggle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(journal, null); Check(!journal.IsOpen && gsm.State == GameState.Playing, "journal closes");
        // Gözcü: glass and loudspeaker
        FloorManager.Instance.SetCurrentFloor(6); yield return 0.2f; Transform r6 = FloorManager.Instance.Current.root.transform;
        GuardAI gz = r6.GetComponentsInChildren<GuardAI>(true).First(); gz.enabled = true; P.Teleport(r6.position + new Vector3(8f, 0.05f, -3f), Quaternion.identity); yield return 1f;
        var lure = r6.GetComponentInChildren<NoiseLure>(true); Vector3 horn = r6.position + new Vector3(12.8f, 0, -10.6f); float d0 = Vector3.Distance(gz.transform.position, horn); lure.Interact(I);
        float dMin = d0; for (int i = 0; i < 24; i++) { yield return 0.5f; dMin = Mathf.Min(dMin, Vector3.Distance(gz.transform.position, horn)); if (dMin < 3f) break; }
        Check(dMin < 4f, $"Gözcü goes to the loudspeaker: {d0:F1} m -> {dMin:F1} m, state {gz.State}"); Check(!lure.CanInteract(I), "loudspeaker cools down");
        var trap = r6.GetComponentsInChildren<NoiseTrap>(true).OrderBy(t => t.transform.position.x).First(); gz.ResetGuard(r6.position); yield return 0.2f;
        var walker = P.GetComponent<FootstepAudio>(); P.Teleport(trap.transform.position + Vector3.up * 0.05f, Quaternion.identity); yield return 0.4f;
                walker.GetType().GetField("Stepped", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(walker)?.GetType().GetMethod("Invoke").Invoke(walker.GetType().GetField("Stepped", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(walker), null);
        Check(NoiseSystem.LastNoiseRadius == 10f, $"step on glass carries {NoiseSystem.LastNoiseRadius} m");
        yield return 0.1f;
    }
}
