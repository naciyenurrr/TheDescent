using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using UnityEditor;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.AI;
using TheDescent.Core; using TheDescent.Player; using TheDescent.Interaction; using TheDescent.Puzzles; using TheDescent.Inventory; using TheDescent.UI; using TheDescent.AI; using TheDescent.Audio;
/// <summary>Play mode test of the seven enemies. A virtual gamepad walks the player through the real input system.
/// Arg: "floor|output file". One floor per run, about a minute.</summary>
public static class EnemyTest
{
    static readonly Stack<IEnumerator> run = new Stack<IEnumerator>(); static float until; static string Out; static int ok, bad; static Gamepad pad;
    static InputSettings.EditorInputBehaviorInPlayMode oldEditor; static InputSettings.BackgroundBehavior oldBack;
    static PlayerController P => PlayerController.Instance;
    static CaptureManager C => CaptureManager.Instance;
    static ProgressionManager Prog => ProgressionManager.Instance;
    static string token; static Transform root; static bool stop; static float took;

    public static string Main(string arg)
    {
        if (!Application.isPlaying) return "not playing";
        var a = arg.Split('|'); int floor = a[0][0] - '0'; Out = a[1]; ok = bad = 0; File.WriteAllText(Out, ""); token = Guid.NewGuid().ToString(); SessionState.SetString("EnemyTest", token);
        SaveManager.Instance.AutosaveEnabled = false; Time.timeScale = 3f; Application.runInBackground = true;
        foreach (var c in UnityEngine.Object.FindObjectsByType<TutorialGuide>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
        oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode; oldBack = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        pad = InputSystem.AddDevice<Gamepad>("TestPad");
        FloorManager.Instance.SetCurrentFloor(floor); GameStateManager.Instance.SetState(GameState.Playing);
        root = FloorManager.Instance.Current.root.transform;
        C.SetCheckpoint(W(0, -5.6f), Quaternion.Euler(0, 180, 0)); P.Teleport(W(0, -5.6f), Quaternion.Euler(0, 180, 0));
        run.Clear(); run.Push((IEnumerator)typeof(EnemyTest).GetMethod("Floor" + a[0], BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null));
        EditorApplication.update += Tick; return "started";
    }
    static void End(string s)
    {
        EditorApplication.update -= Tick; Line(s); Time.timeScale = 1f; if (pad != null) InputSystem.RemoveDevice(pad); pad = null;
        InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor; InputSystem.settings.backgroundBehavior = oldBack;
    }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
        if (SessionState.GetString("EnemyTest", "") != token) { Out = Out + ".old"; End("EXC replaced by a newer run"); return; }
        if (GameStateManager.Instance.State == GameState.MainMenu) { End("EXC the main menu is open"); return; }
        if (Time.time < until) return;
        try
        {
            if (run.Count == 0) { End($"DONE ok={ok} bad={bad}"); return; }
            var top = run.Peek();
            if (!top.MoveNext()) { run.Pop(); return; }
            if (top.Current is IEnumerator sub) run.Push(sub); else until = Time.time + (float)top.Current;
        }
        catch (Exception e) { End("EXC " + e); }
    }
    static void Line(string s) => File.AppendAllText(Out, s + "\n");
    static void Check(bool good, string what) { if (good) ok++; else bad++; Line((good ? "ok   " : "FAIL ") + what); }
    static Vector3 W(float x, float z) => root.position + new Vector3(x, 0.05f, z);
    static Vector3 L => P.transform.position - root.position;
    static void Pad(Vector2 stick, bool sprint = false, bool west = false)
    {
        var s = new GamepadState { leftStick = stick }; if (sprint) s = s.WithButton(GamepadButton.LeftStick); if (west) s = s.WithButton(GamepadButton.West);
        InputSystem.QueueStateEvent(pad, s);
    }
    static void Crouch(bool on) { if (P.IsCrouching != on) typeof(PlayerController).GetMethod("ToggleCrouch", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(P, null); }
    static string Black => ((TMPro.TMP_Text)typeof(CaptureManager).GetFields(BindingFlags.NonPublic | BindingFlags.Instance).First(f => f.Name == "fadeLabel").GetValue(C)).text.Replace("\n", " / ");

    /// <summary>Walks through local points. hold = wait while true; ends early when stop is set or somebody is caught.</summary>
    static IEnumerator Go(float limit, bool sprint, Func<Vector3, bool> hold, params Vector2[] points)
    {
        float t0 = Time.time; int caps = C.CaptureCount; stop = false;
        foreach (var q in points)
            while (true)
            {
                Vector3 d = root.position + new Vector3(q.x, 0, q.y) - P.transform.position; d.y = 0;
                if (d.magnitude < 0.35f) break;
                if (stop || C.CaptureCount > caps || Time.time - t0 > limit) { Pad(Vector2.zero); took = Time.time - t0; yield return 0f; yield break; }
                Vector3 dir = d.normalized;
                if (hold != null && hold(dir)) { Pad(Vector2.zero); yield return 0f; continue; }
                Transform cam = Camera.main.transform; Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized, r = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
                Pad(new Vector2(Vector3.Dot(dir, r), Vector3.Dot(dir, f)), sprint); yield return 0f;
            }
        Pad(Vector2.zero); took = Time.time - t0; yield return 0.1f;
    }
    static IEnumerator Wait(float seconds, Func<bool> done) { float t0 = Time.time; while (Time.time - t0 < seconds && !done()) yield return 0f; took = Time.time - t0; }
    static IEnumerator WakeUp() { Pad(Vector2.zero); yield return Wait(12f, () => !C.IsCapturing && GameStateManager.Instance.IsPlaying); yield return 0.2f; }
    static Vector2[] Path(float x, float z)
    {
        var p = new NavMeshPath(); NavMesh.SamplePosition(W(x, z), out var h, 2f, NavMesh.AllAreas); NavMesh.SamplePosition(P.transform.position, out var s, 2f, NavMesh.AllAreas);
        NavMesh.CalculatePath(s.position, h.position, NavMesh.AllAreas, p); if (p.status != NavMeshPathStatus.PathComplete) Line($"  path to {x},{z}: {p.status}");
        return p.corners.Skip(1).Select(c => new Vector2(c.x - root.position.x, c.z - root.position.z)).ToArray();
    }
    static bool Home => new Vector2(L.x, L.z + 5.6f).magnitude < 1.5f;

    // ---------------------------------------------------------------- 7
    static IEnumerator Floor7()
    {
        var g = root.GetComponentsInChildren<GuardAI>().First(); yield return 1f;
        P.Teleport(g.transform.position + g.transform.forward * 3f, Quaternion.identity); yield return 3f;
        Check(g.State != GuardState.Chase && !C.IsCapturing, $"F7 harmless while nothing is wrong: {g.State}, label '{C.ThreatLabel}'");
        StoryEvents.Raise("F7_WRONG_ANSWER"); yield return 3.2f; Check(g.State == GuardState.Chase, $"F7 wrong answer: {g.State}, '{C.ThreatLabel}' / '{C.ThreatHint}'");
        int n = C.CaptureCount; yield return Wait(15f, () => C.CaptureCount > n); Check(C.CaptureCount == n + 1, $"F7 takes a player who stands still after {took:F1}s"); yield return 3f; Line("  black: " + Black); yield return WakeUp(); Check(Home, $"F7 woke up at the checkpoint {L}");
    }
    // ---------------------------------------------------------------- 6
    static IEnumerator Floor6()
    {
        var e = root.GetComponentInChildren<WatchingEye>(); Prog.ClearFlag("F6_LOOP_SET"); yield return 0.2f; e.ResetThreat(); int n = C.CaptureCount;
        P.Teleport(W(8.5f, -13.4f), Quaternion.identity); yield return Wait(40f, () => e.State == WatchingEye.Mode.Lockdown);
        Check(e.State == WatchingEye.Mode.Lockdown, $"F6 player standing under the rail is noticed after {took:F1}s, label '{C.ThreatLabel}'"); yield return 1f; Check(e.DoorShut, "F6 yard door is shut in the lockdown");
        yield return Wait(12f, () => C.CaptureCount > n); Check(C.CaptureCount == n + 1, $"F6 staying in the red light = caught after {took + 1f:F1}s"); yield return 3f; Line("  black: " + Black); yield return WakeUp(); Check(Home && e.State == WatchingEye.Mode.Patrol, $"F6 woke up at {L}, eye {e.State}"); yield return 2.5f; Check(!e.DoorShut, "F6 door is open again");
        // escape behind a wall
        P.Teleport(W(-10f, -21.8f), Quaternion.identity); yield return 0.3f; e.Alarm(); yield return 0.5f; Check(e.State == WatchingEye.Mode.Lockdown && e.DoorShut, "F6 wrong terminal code locks the yard"); n = C.CaptureCount;
        yield return Wait(30f, () => e.State == WatchingEye.Mode.Patrol || C.CaptureCount > n); Check(e.State == WatchingEye.Mode.Patrol && C.CaptureCount == n, $"F6 hidden behind a wall: over after {took:F1}s, captures +{C.CaptureCount - n}"); if (C.IsCapturing) yield return WakeUp();
        // deaf
        P.Teleport(W(0, -7.5f), Quaternion.identity); NoiseSystem.Emit(W(0, -12f), 30f, NoiseKind.Alarm); yield return 1f; Check(e.State == WatchingEye.Mode.Patrol && e.Level < 0.05f, "F6 deaf: a loud noise changes nothing");
        // signal lamp
        var d = root.GetComponentInChildren<EyeDecoy>(); d.Interact(null); yield return 6f; float ang = Vector3.Angle(e.LookDirection, W(12.8f, -10.6f) + Vector3.up - e.EyePosition); Check(e.State == WatchingEye.Mode.Decoyed && ang < 8f && !d.CanInteract(null), $"F6 signal lamp: eye {e.State}, off by {ang:F0} deg");
        // sneak through the yard while it looks away: to the far post and back
        n = C.CaptureCount; P.Teleport(W(0, -10.6f), Quaternion.identity); yield return 0.2f; yield return Go(30f, false, null, Path(-10.5f, -22.5f)); Check(C.CaptureCount == n, $"F6 crossed the yard in {took:F1}s during the decoy, arrived {L}, eye {e.State}");
        // blind
        e.ResetThreat(); Prog.SetFlag((string)typeof(WatchingEye).GetField("blindFlag", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(e)); yield return 0.5f;
        Check(e.State == WatchingEye.Mode.Blind, "F6 cameras looped = blind"); P.Teleport(e.EyePosition + e.transform.forward * 0.5f - Vector3.up * (e.EyePosition.y - root.position.y - 0.05f), Quaternion.identity); yield return 4f; Check(e.Level == 0f && !e.InLight, "F6 blind eye sees nothing");
    }
    // ---------------------------------------------------------------- 5
    static IEnumerator Floor5()
    {
        float X = 4f; foreach (float x in new[] { 4f, 3f, -3f, -4f, 3.5f, -3.5f, 2.2f, -2.4f }) if (!Physics.CheckCapsule(W(x, -15.4f) + Vector3.up * 0.6f, W(x, -10.8f) + Vector3.up * 0.6f, 0.4f, ~(1 << P.gameObject.layer), QueryTriggerInteraction.Ignore)) { X = x; break; }
        foreach (var c in Physics.OverlapSphere(W(4f, -14.6f) + Vector3.up * 0.6f, 0.5f, ~0, QueryTriggerInteraction.Ignore)) Line($"  at 4,-14.6: {c.name} ({c.transform.parent?.name})"); Line("  free strip x=" + X);
        var v = root.GetComponentInChildren<CreepingVine>(); int n = C.CaptureCount; yield return 2f;
        yield return Go(20f, true, null, Vec(0, -15f), Vec(0, -11f), Vec(0, -16f), Vec(0, -11f)); Check(v.Level == 0f, $"F5 running on the stone path: level {v.Level:F2}, soil={v.OnSoil}");
        yield return Go(20f, false, _ => { if (v.Holding) stop = true; return false; }, Vec(0, -15.2f), Vec(X, -15.2f), Vec(X, -11f), Vec(X, -15.2f), Vec(X, -11f), Vec(X, -15.2f), Vec(X, -11f), Vec(X, -15.2f), Vec(X, -11f)); Check(v.Holding, $"F5 walking on the soil is grabbed ({took:F1}s), label '{C.ThreatLabel}'");
        if (v.Holding)
        {
            Vector3 at = L; Pad(new Vector2(0, 1)); yield return 0.5f; Check((L - at).magnitude < 0.3f, "F5 held: cannot walk away"); Line("  hint: " + C.ThreatHint);
            for (int i = 0; i < 12 && v.Holding; i++) { Pad(Vector2.zero, false, true); yield return 0.12f; Pad(Vector2.zero); yield return 0.12f; }
            Check(!v.Holding && v.Hiding && C.CaptureCount == n, $"F5 torn free after {v.Pulls} pulls of the real button");
            at = L; float tr = 0f; yield return Go(4f, false, _ => { if (Time.time > tr) { tr = Time.time + 0.6f; Line($"  trace {L} move={P.Input.Move} v={P.CurrentSpeed:F2} rooted={P.Rooted} hold={v.Holding} grounded={P.IsGrounded} st={GameStateManager.Instance.State}"); } return false; }, Vec(L.x, L.z > -13 ? -15f : -11f)); Check(took < 4f, $"F5 can walk again: {took:F1}s, from {at} to {L}, rooted={P.Rooted} state={GameStateManager.Instance.State}");
        }
        yield return Wait(8f, () => !v.Hiding);
        yield return Go(20f, true, _ => { if (v.Holding) stop = true; return false; }, Vec(X, -15.2f), Vec(X, -11f), Vec(X, -15.2f), Vec(X, -11f), Vec(X, -15.2f), Vec(X, -11f)); Check(v.Holding, $"F5 running on soil is grabbed ({took:F1}s)");
        yield return Wait(10f, () => C.CaptureCount > n); Check(C.CaptureCount == n + 1, $"F5 doing nothing = pulled down after {took:F1}s"); yield return 3f; Line("  black: " + Black); yield return WakeUp(); Check(Home && !P.Rooted && !P.GetComponent<PlayerInteractor>().Suspended, $"F5 woke up at {L}, free to move"); n = C.CaptureCount;
        yield return 2.5f;
        // the valves: stone path, then crouching with breaks
        P.Teleport(W(0, -17.5f), Quaternion.identity); yield return 0.3f; Crouch(true); float top = 0f; bool rest = false;
        yield return Go(60f, false, _ => { top = Mathf.Max(top, v.Level); if (v.Level > 0.7f) rest = true; if (v.Level < 0.35f) rest = false; return rest; }, Path(12.4f, -21.5f)); Check(C.CaptureCount == n && Vector2.Distance(new Vector2(L.x, L.z), Vec(12.4f, -21.5f)) < 2.5f, $"F5 valves reached crouching in {took:F1}s, highest level {top:F2}, at {L}"); Crouch(false);
        // steam
        var steam = (SteamCloud)typeof(CreepingVine).GetField("steam", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(v); steam.Burst(3f); yield return 0.3f; Check(v.Hiding && v.Level == 0f, "F5 steam drives it back");
        P.Teleport(W(X, -11f), Quaternion.identity); yield return Go(9f, true, null, Vec(X, -15.2f), Vec(X, -11f), Vec(X, -15.2f), Vec(X, -11f)); Check(v.Level == 0f && !v.Holding, $"F5 running on soil after steam: level {v.Level:F2}");
    }
    static Vector2 Vec(float x, float z) => new Vector2(x, z);
    // ---------------------------------------------------------------- 4
    static IEnumerator Floor4()
    {
        var f = root.GetComponentInChildren<LiveFloor>(); var grid = root.GetComponentInChildren<PowerGrid>(true); int n = C.CaptureCount; yield return 1f; Check(f.Charged, $"F4 floor is live, capacity {grid.Capacity}");
        // careful: from mat to mat, never onto a strip that is live or about to be
        bool Risky(Vector3 dir)
        {
            int here = f.StripAt(P.transform.position), next = f.StripAt(P.transform.position + dir * 1.1f);
            return here < 0 && next >= 0 && Soon(next) || here >= 0 && next >= 0 && next != here && f.StateOf(next) == LiveFloor.StripState.Live && f.StateOf(here) == LiveFloor.StripState.Dead;
        }
        bool Soon(int s) => f.StateOf(s) != LiveFloor.StripState.Dead;
        P.Teleport(W(0, -10.8f), Quaternion.identity); yield return 0.3f; int hits = f.Strikes;
        yield return Go(60f, false, Risky, Vec(0, -16f), Vec(-2f, -21.2f), Vec(-9f, -21.6f), Vec(-14.7f, -20.5f)); Check(L.x < -14f && C.CaptureCount == n, $"F4 careful crossing to the boiler door: {took:F1}s, strikes {f.Strikes - hits}, at {L}");
        hits = f.Strikes; n = C.CaptureCount; yield return Go(60f, false, Risky, Vec(-9f, -21.6f), Vec(-2f, -21.2f), Vec(0f, -16f), Vec(0f, -10.8f)); Check(L.z > -12f && C.CaptureCount == n, $"F4 careful way back, against the wave: {took:F1}s, strikes {f.Strikes - hits}, at {L}");
        // careless: straight, twice
        f.ResetThreat(); hits = f.Strikes; P.Teleport(W(0, -10.8f), Quaternion.identity); yield return 2.2f; yield return Go(30f, false, null, Vec(0.5f, -29f), Vec(3f, -12f), Vec(3f, -29f), Vec(3f, -12f)); Line($"  careless: strikes {f.Strikes - hits} in {took:F1}s, dose {f.Dose:F2}, label '{C.ThreatLabel}'"); Check(f.Strikes > hits, "F4 careless walking is struck");
        // standing still
        if (C.IsCapturing) yield return WakeUp(); n = C.CaptureCount; f.ResetThreat(); P.Teleport(W(3f, -20f), Quaternion.identity); hits = f.Strikes; Vector3 at = L; yield return Wait(8f, () => f.Strikes > hits); yield return 0.6f; Check(f.Strikes > hits && (L - at).magnitude > 0.8f, $"F4 strike throws back {(L - at).magnitude:F1} m, dose {f.Dose:F2}");
        yield return Wait(25f, () => C.CaptureCount > n); Check(C.CaptureCount == n + 1, $"F4 third strike = caught ({took:F1}s)"); yield return 3f; Line("  black: " + Black); yield return WakeUp(); Check(Home && f.Dose == 0f, $"F4 woke up at {L}");
    }
    /// <summary>The breaker: a dead floor and enough time for the third generator. And: the danger stays on its own floor.</summary>
    static IEnumerator Floor4b()
    {
        var f = root.GetComponentInChildren<LiveFloor>(); var grid = root.GetComponentInChildren<PowerGrid>(true); int hits = f.Strikes; yield return 0.5f;
        P.Teleport(W(3f, -20f), Quaternion.identity); yield return Wait(8f, () => f.Strikes > hits); yield return 0.3f; string on4 = C.ThreatLabel; var home = root;
        FloorManager.Instance.SetCurrentFloor(3); root = FloorManager.Instance.Current.root.transform; P.Teleport(W(0, -5.6f), Quaternion.identity); yield return 0.3f; Check(on4 != "" && C.Threat == 0f && f.Level == 0f, $"danger stays on its floor: '{on4}' on 4, threat {C.Threat:F2} on 3");
        FloorManager.Instance.SetCurrentFloor(4); root = home;
        // power off
        var br = root.GetComponentInChildren<MainBreaker>(true).transform.position - root.position; Line($"  breaker at {br}"); P.Teleport(W(3f, -20f), Quaternion.identity); grid.PullMainBreaker(); yield return 0.3f; hits = f.Strikes; yield return 4.5f; Check(!f.Charged && f.Strikes == hits, $"F4 breaker down: floor dead, {grid.SecondsLeft:F0}s left"); yield return Wait(40f, () => grid.Bus == PowerGrid.BusState.Running);
        foreach (var d in root.GetComponentsInChildren<SlidingDoor>(true)) d.Open(); yield return 1.5f;
        P.Teleport(W(12.4f, -8.6f), Quaternion.identity); yield return 0.3f; grid.PullMainBreaker(); hits = f.Strikes; var path = new[] { Vec(12f, -10.6f), Vec(2f, -12f), Vec(-2f, -21.2f), Vec(-9f, -21.6f), Vec(-14.7f, -20.5f), Vec(-17.4f, -20.5f) }; float tr = 0f; Line("  route " + string.Join(" ", path.Select(q => q.ToString("F1"))));
        yield return Go(26f, false, _ => { if (Time.time > tr) { tr = Time.time + 2f; Line($"  trace {L}"); } return false; }, path); Check(grid.SecondsLeft > 4f, $"F4 service door to the boiler room, walking: {took:F1}s, {grid.SecondsLeft:F0}s left, strikes {f.Strikes - hits}, at {L}");
    }
    // ---------------------------------------------------------------- 3
    static IEnumerator Floor3()
    {
        Prog.ClearFlag("F3_DECIDED"); var r = root.GetComponentInChildren<RollCall>(); int n = C.CaptureCount; yield return 1f; Vector3 b = r.Bunk.position - root.position; Line($"  bunk spot {b}; guards on floor: {root.GetComponentsInChildren<GuardAI>(true).Length}");
        P.Teleport(W(5f, -16.5f), Quaternion.identity); var w = root.GetComponentInChildren<WardWatch>(); var kaan = w.Witnesses.First(x => x.name.Contains("Kaan")); yield return 0.3f;
        P.Teleport(kaan.transform.position + kaan.transform.forward * 1.8f, Quaternion.identity); yield return 0.6f; w.ReportSuspicious(P.transform.position, "MARA", "eşya karıştırırken"); yield return 0.2f; Check(r.Running, $"F3 seen by the informant = roll call, {r.SecondsLeft:F0}s, '{C.ThreatLabel}' / '{C.ThreatHint}'");
        if (!r.Running) r.Begin();
        foreach (var (x, z, what) in new[] { (12.5f, -21.5f, "dining hall"), (5f, -31.5f, "laundry"), (0f, -11f, "corridor") })
        {
            P.Teleport(W(x, z), Quaternion.identity); yield return 0.2f; if (!r.Running) r.Begin(); yield return 0.1f; float had = r.SecondsLeft;
            yield return Go(40f, false, _ => { if (!r.Running) stop = true; return false; }, Path(b.x, b.z)); bool walked = C.CaptureCount == n && !r.Running; Line($"  {what}: walking {took:F1}s of {had:F0}s -> {(walked ? "in time" : "too late")}");
            Check(what != "corridor" || walked, $"F3 {what} -> bunk"); if (C.IsCapturing) { yield return WakeUp(); n = C.CaptureCount; }
        }
        P.Teleport(W(5f, -31.5f), Quaternion.identity); yield return 0.2f; r.Begin(); yield return 0.1f; float limit = r.SecondsLeft; yield return Go(40f, true, _ => { if (!r.Running) stop = true; return false; }, Path(b.x, b.z)); Check(!r.Running && C.CaptureCount == n, $"F3 shortest count ({limit:F0}s) can be made running from the far corner: {took:F1}s");
        if (C.IsCapturing) yield return WakeUp(); n = C.CaptureCount;
        r.Begin(); P.Teleport(W(0f, -12f), Quaternion.identity); yield return Wait(30f, () => C.CaptureCount > n); Check(C.CaptureCount == n + 1, $"F3 missing at the count = caught ({took:F1}s)"); yield return 3f; Line("  black: " + Black); yield return WakeUp(); Check(Home && !r.Running, $"F3 woke up at {L}");
        r.Begin(); Prog.SetFlag("F3_DECIDED"); yield return 0.5f; Check(!r.Running && !r.Begin(), "F3 decision made: no more counts");
    }
    // ---------------------------------------------------------------- 2
    static IEnumerator Floor2()
    {
        var a = root.GetComponentsInChildren<GuardAI>().First(); var inv = InventoryManager.Instance; int n = C.CaptureCount; yield return 0.5f;
        P.Teleport(W(0, -16.5f), Quaternion.identity); Vector3 s0 = a.transform.position; yield return 7f; Check((a.transform.position - s0).magnitude > 2f, $"F2 patrols: {(a.transform.position - s0).magnitude:F1} m, {a.State}");
        // blind: stand still in front of it
        P.Teleport(a.transform.position + a.transform.forward * 5f, Quaternion.identity); yield return 1.2f; Check(a.State == GuardState.Patrol && a.Suspicion < 0.1f, $"F2 standing still in front of it: {a.State}, suspicion {a.Suspicion:F2}, dist {a.DistanceToPlayer:F1}");
        // crouched walk 4 m beside it
        a.ResetGuard(W(0, -16.5f)); yield return 0.3f; yield return 7f; P.Teleport(a.transform.position - a.transform.forward * 4f, Quaternion.identity); Crouch(true); yield return 0.2f; float top = 0f; Vector3 p0 = L;
        yield return Go(3f, false, _ => { top = Mathf.Max(top, a.Suspicion); return false; }, Vec(p0.x - 3f, p0.z), Vec(p0.x, p0.z)); Check(a.State != GuardState.Chase && C.CaptureCount == n, $"F2 crouching 4 m away: suspicion {top:F2}, {a.State}"); Crouch(false); if (C.IsCapturing) yield return WakeUp(); n = C.CaptureCount;
        // running: hunted and caught
        inv.AddClue(((ArchivistBehaviour)a.GetComponent<ArchivistBehaviour>()) == null ? null : Papers(a)[0].clue); Prog.SetFlag(Papers(a)[0].flag); int clues = inv.Clues.Count; a.ResetGuard(W(0, -16.5f)); yield return 0.3f; P.Teleport(a.transform.position + a.transform.forward * 7f, Quaternion.identity); yield return 0.2f; p0 = L;
        yield return Go(12f, true, _ => { if (a.State == GuardState.Chase) stop = true; return false; }, Vec(p0.x + 3f, p0.z), Vec(p0.x, p0.z), Vec(p0.x + 3f, p0.z), Vec(p0.x, p0.z), Vec(p0.x + 3f, p0.z), Vec(p0.x, p0.z)); Check(a.State == GuardState.Chase, $"F2 running near it = hunted after {took:F1}s, '{C.ThreatLabel}' / '{C.ThreatHint}'");
        yield return Go(20f, false, null, Vec(p0.x + 3f, p0.z), Vec(p0.x, p0.z), Vec(p0.x + 3f, p0.z), Vec(p0.x, p0.z), Vec(p0.x + 3f, p0.z), Vec(p0.x, p0.z)); Check(C.CaptureCount == n + 1, $"F2 caught {took:F1}s later"); yield return 3f; Line("  black: " + Black);
        Check(inv.Clues.Count == clues - 1 && !Prog.HasFlag(Papers(a)[0].flag), "F2 the last paper is gone"); yield return WakeUp(); Check(Home, $"F2 woke up at {L}");
        var paper = root.GetComponentsInChildren<InspectableObject>(true).First(o => (string)typeof(InspectableObject).GetField("flagToSet", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o) == Papers(a)[0].flag); paper.Interact(null); yield return 0.3f; InspectPanel.Instance.Close(); Check(inv.Clues.Count == clues && Prog.HasFlag(Papers(a)[0].flag), "F2 the paper can be read again at its place");
        // radio
        a.ResetGuard(W(0, -5.6f)); yield return 3f; var lure = root.GetComponentsInChildren<NoiseLure>(true).First(); float best = 99f; Vector3 rad = lure.transform.position; for (int i = 0; i < 40 && best > 25f; i++) { best = Vector3.Distance(a.transform.position, rad); yield return 0.5f; } lure.Interact(null);
        float d0 = Vector3.Distance(a.transform.position, rad), min = d0; yield return Wait(25f, () => { min = Mathf.Min(min, Vector3.Distance(a.transform.position, rad)); return min < 3f; }); Check(min < 4f, $"F2 radio pulls it: {d0:F1} m -> {min:F1} m in {took:F1}s");
    }
    static ArchivistBehaviour.Paper[] Papers(GuardAI a) => (ArchivistBehaviour.Paper[])typeof(ArchivistBehaviour).GetField("papers", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(a.GetComponent<ArchivistBehaviour>());
    // ---------------------------------------------------------------- 1
    static IEnumerator Floor1()
    {
        var g = root.GetComponentsInChildren<GuardAI>(true).First(x => x.GetComponent<StalkerBehaviour>() != null); int n = C.CaptureCount; string F(string f) => (string)typeof(StalkerBehaviour).GetField(f, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g.GetComponent<StalkerBehaviour>()); Prog.ClearFlag(F("sleepFlag")); Prog.SetFlag(F("wakeFlag")); yield return 1f; Line($"  active={g.isActiveAndEnabled} state={g.State} at {g.transform.position - root.position}");
        var st = g.GetComponent<StalkerBehaviour>(); var lit = typeof(StalkerBehaviour).GetMethod("LitZone", BindingFlags.NonPublic | BindingFlags.Instance); Vector3 at = Vector3.zero; bool found = false;
        for (int i = 0; i < 48 && !found; i++) { Vector3 q = g.transform.position + Quaternion.Euler(0, i * 15f, 0) * Vector3.forward * (i < 24 ? 7f : 4.5f); if ((int)lit.Invoke(st, new object[] { q }) < 0 && NavMesh.SamplePosition(q, out var h, 0.5f, NavMesh.AllAreas) && !NavMesh.Raycast(g.transform.position, h.position, out _, NavMesh.AllAreas)) { at = h.position; found = true; } }
        var cam = UnityEngine.Object.FindFirstObjectByType<TheDescent.CameraSystem.PlayerCameraRig>(); void Face(Vector3 dir) { var q = Quaternion.LookRotation(dir); P.Teleport(P.transform.position, q); cam.SetYaw(q.eulerAngles.y); }
        P.Teleport(at + Vector3.up * 0.05f, Quaternion.identity); Face(g.transform.position - at); yield return 0.6f; Face(g.transform.position - at); yield return 0.6f;
        Line($"  dark spot found={found} {L}, camera to shadow {Vector3.Angle(Camera.main.transform.forward, g.transform.position - P.transform.position):F0} deg"); Vector3 a = g.transform.position; yield return 1.5f; Check((g.transform.position - a).magnitude < 0.2f && g.State == GuardState.Frozen, $"F1 watched = stands: {g.State}, '{C.ThreatLabel}' / '{C.ThreatHint}'");
        n = C.CaptureCount; Face(P.transform.position - g.transform.position); yield return Wait(20f, () => C.CaptureCount > n); Check(C.CaptureCount == n + 1, $"F1 back turned = caught after {took:F1}s, label '{C.ThreatLabel}'"); yield return 3f; Line("  black: " + Black); yield return WakeUp(); Check(Home, $"F1 woke up at {L}");
    }
}
