using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using TheDescent.AI;
using TheDescent.CameraSystem;
using TheDescent.Core;
using TheDescent.Dialogue;
using TheDescent.Elevator;
using TheDescent.Interaction;
using TheDescent.Inventory;
using TheDescent.NPC;
using TheDescent.Player;
using TheDescent.Puzzles;
using TheDescent.UI;
using UnityEngine;

/// <summary>Automated play-test of Floor 4 (Makine Katı). Enter via a save placed on floor 4 (menu → Continue).</summary>
public static class PlaytestF4
{
    const float Y = -42f;
    const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;
    static PlayerController Player => PlayerController.Instance;
    static PlayerInteractor Interactor => Object.FindFirstObjectByType<PlayerInteractor>();
    static ProgressionManager P => ProgressionManager.Instance;
    static PowerGrid Grid => Object.FindFirstObjectByType<PowerGrid>();
    static GuardAI Kazanci => GuardAI.All.FirstOrDefault(g => g.Config.displayName == "Kazancı");
    static NPCDialogue Bekir => Object.FindObjectsByType<NPCDialogue>(FindObjectsSortMode.None).First(n => n.DisplayName.Contains("Bekir"));
    static PowerSwitch Switch(int i) => Object.FindObjectsByType<PowerSwitch>(FindObjectsSortMode.None).First(s => s.name == "Switch_" + i);

    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        var dm = DialogueManager.Instance;
        var seen = new List<string>();
        System.Action<string, DialogueNode, List<(DialogueChoice choice, bool available)>> log =
            (s, n, ch) => seen.Add($"{s}: {n.text.Substring(0, Mathf.Min(70, n.text.Length))}… [{string.Join(" / ", ch.Select(c => (c.available ? "" : "(x)") + c.choice.text.Substring(0, Mathf.Min(30, c.choice.text.Length))))}]");

        switch (stage)
        {
            case "start":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"floor={FloorManager.Instance.Current.data.displayName} elevator={el.CurrentFloor}/{el.State} unlocked4={el.IsFloorUnlocked(4)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                sb.AppendLine($"active roots: {string.Join(",", FloorManager.Instance.Floors.Where(f => f.root.activeSelf).Select(f => f.data.floorNumber))}");
                break;
            }
            case "lockedlift":
            {
                var el = ElevatorController.Instance;
                Player.Teleport(new Vector3(0f, Y + 0.05f, 0.2f), Quaternion.identity);
                Object.FindFirstObjectByType<ElevatorCabinPanel>().Interact(Interactor);
                sb.AppendLine($"press while locked: elevator={el.State} floor={el.CurrentFloor}");
                Player.Teleport(new Vector3(0f, Y, -5.6f), Quaternion.Euler(0, 180, 0));
                break;
            }
            case "bekir1":
            {
                Player.Teleport(new Vector3(8.6f, Y, -2.0f), Quaternion.Euler(0, 70, 0));
                dm.NodeShown += log;
                Bekir.Interact(Interactor);
                dm.Choose(Node(dm).choices[0]);    // why doesn't the elevator go down
                dm.Continue();                     // lift → plan
                dm.Choose(Node(dm).choices[0]);    // thirty seconds?
                while (dm.IsRunning) dm.Continue();
                dm.NodeShown -= log;
                seen.ForEach(s => sb.AppendLine("  " + s));
                sb.AppendLine($"MET={P.HasFlag("F4_MET_BEKIR")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "clues":
            {
                foreach (string n in new[] { "BekirLog_Interact", "LoadChart_Interact", "BreakerSeq_Interact" })
                { Object.FindObjectsByType<InspectableObject>(FindObjectsSortMode.None).First(o => o.name == n).Interact(Interactor); ForceClose(); }
                sb.AppendLine($"log={Has("F4_BEKIR_LOG")} chart={Has("F4_LOAD_CHART")} seq={Has("F4_BREAKER_SEQ")} clues={InventoryManager.Instance.Clues.Count}");
                break;
            }
            case "grid":
                sb.AppendLine(GridState());
                break;
            case "overload":
            {
                Player.Teleport(new Vector3(12.8f, Y, -2f), Quaternion.Euler(0, 90, 0));
                Switch(PowerGrid.Lift).Interact(Interactor);
                sb.AppendLine("asked for the elevator (6) on 4 units:");
                sb.AppendLine(GridState());
                break;
            }
            case "boiler":
            {
                Switch(PowerGrid.Door).Interact(Interactor);
                Switch(PowerGrid.Vent).Interact(Interactor);
                sb.AppendLine($"door+vent on: BOILER_OPEN={P.HasFlag("F4_BOILER_OPEN")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                sb.AppendLine(GridState());
                break;
            }
            case "crankfull":
            {
                Player.Teleport(new Vector3(-17.6f, Y, -17.4f), Quaternion.Euler(0, 270, 0));
                var crank = Object.FindFirstObjectByType<GeneratorCrank>();
                sb.AppendLine($"crank prompt='{crank.Prompt}' can={crank.CanInteract(Interactor)}");
                crank.Interact(Interactor);
                sb.AppendLine($"after crank on a live bus: G3={Grid.G3Online}");
                break;
            }
            case "mask":
            {
                // Footstep 3 m from Kazancı while the generators hum: should go unheard.
                GuardAI k = Kazanci;
                Vector3 pos = k.transform.position + k.transform.right * 3f; pos.y = Y;
                Player.Teleport(pos, Quaternion.identity);
                float before = k.Suspicion; var st = k.State;
                NoiseSystem.Emit(pos, 5f, NoiseKind.Footstep);
                sb.AppendLine($"walk step @3m with hum: hearingScale={k.FootstepHearingScale:F2} state {st}->{k.State} susp {before:F2}->{k.Suspicion:F2} (expect: not heard)");
                Player.Teleport(new Vector3(9.6f, Y, 2.0f), Quaternion.Euler(0, 0, 0));
                break;
            }
            case "silentstep":
            case "maskstep":
            {
                // A walking footstep (radius 5) emitted 3.5 m behind Kazancı; the player stays where they are.
                GuardAI k = Kazanci;
                Vector3 pos = k.transform.position - k.transform.forward * 3.5f;
                NoiseSystem.Emit(pos, 5f, NoiseKind.Footstep);
                sb.AppendLine($"{stage}: step emitted 3.5 m behind, hearingScale={k.FootstepHearingScale:F2}, loudness×hearing×scale={(1f - 3.5f / 5f) * k.Config.hearing * k.FootstepHearingScale:F2} vs threshold {k.Config.hearingThreshold:F2}; state now {k.State}");
                break;
            }
            case "guard":
                sb.AppendLine($"kazanci state={Kazanci.State} susp={Kazanci.Suspicion:F2}");
                break;
            case "route":
            {
                // Walking route the player must cover inside the 30 s window: breaker → service door → boiler room crank.
                Vector3[] pts = { new Vector3(9.6f, Y, 2.0f), new Vector3(12f, Y, -10.6f), new Vector3(-17.6f, Y, -17.4f) };
                float total = 0f; bool ok = true;
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    var path = new UnityEngine.AI.NavMeshPath();
                    UnityEngine.AI.NavMesh.SamplePosition(pts[i], out var ha, 2f, UnityEngine.AI.NavMesh.AllAreas);
                    UnityEngine.AI.NavMesh.SamplePosition(pts[i + 1], out var hb, 2f, UnityEngine.AI.NavMesh.AllAreas);
                    bool seg = UnityEngine.AI.NavMesh.CalculatePath(ha.position, hb.position, UnityEngine.AI.NavMesh.AllAreas, path);
                    sb.AppendLine($"  seg {i}: {ha.position}→{hb.position} calc={seg} status={path.status} end={(path.corners.Length > 0 ? path.corners[path.corners.Length - 1] : Vector3.zero)}");
                    ok &= seg && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                    for (int c = 1; c < path.corners.Length; c++) total += Vector3.Distance(path.corners[c - 1], path.corners[c]);
                }
                sb.AppendLine($"route complete={ok} length={total:F1} m → walk {total / 2.4f:F1} s, crouch {total / 1.3f:F1} s, run {total / 5.2f:F1} s (window 30 s)");
                break;
            }
            case "breakerrun":
            {
                Player.Teleport(new Vector3(9.6f, Y, 2.0f), Quaternion.Euler(0, 0, 0));
                Object.FindFirstObjectByType<MainBreaker>().Interact(Interactor);
                Player.Teleport(new Vector3(-17.6f, Y, -17.4f), Quaternion.Euler(0, 270, 0));   // already slipped out to the boiler room
                sb.AppendLine(GridState());
                break;
            }
            case "breaker":
            {
                Player.Teleport(new Vector3(9.6f, Y, 2.0f), Quaternion.Euler(0, 0, 0));
                var br = Object.FindFirstObjectByType<MainBreaker>();
                sb.AppendLine($"breaker prompt='{br.Prompt}'");
                br.Interact(Interactor);
                sb.AppendLine(GridState());
                break;
            }
            case "silence":
            {
                GuardAI k = Kazanci;
                sb.AppendLine($"after spin-down: hearingScale={k.FootstepHearingScale:F2} sightScale={k.SightScale:F2} kazanci={k.State} dest→breaker? dist to breaker={Vector3.Distance(k.transform.position, Object.FindFirstObjectByType<MainBreaker>().transform.position):F1}");
                sb.AppendLine(GridState());
                break;
            }
            case "crank":
            {
                Player.Teleport(new Vector3(-17.6f, Y, -17.4f), Quaternion.Euler(0, 270, 0));
                var crank = Object.FindFirstObjectByType<GeneratorCrank>();
                sb.AppendLine($"crank prompt='{crank.Prompt}' can={crank.CanInteract(Interactor)}");
                crank.Interact(Interactor);
                sb.AppendLine($"G3={Grid.G3Online} flag={P.HasFlag("F4_G3_ONLINE")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                sb.AppendLine(GridState());
                break;
            }
            case "rearm":
            {
                sb.AppendLine(GridState());
                break;
            }
            case "lift":
            {
                Player.Teleport(new Vector3(12.8f, Y, -2f), Quaternion.Euler(0, 90, 0));
                foreach (int i in new[] { PowerGrid.Lights, PowerGrid.Door, PowerGrid.Vent })
                    if (Grid.IsOn(i)) Switch(i).Interact(Interactor);
                Switch(PowerGrid.Lift).Interact(Interactor);
                sb.AppendLine($"LIFT_POWERED={P.HasFlag("F4_LIFT_POWERED")} unlocked4={ElevatorController.Instance.IsFloorUnlocked(4)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                var sodium = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name.StartsWith("Sodium_")).ToList();
                sb.AppendLine($"sodium lights on={sodium.Count(l => l.enabled)}/{sodium.Count} kazanci sight={Kazanci.SightScale:F2} doorStillOpen={Object.FindObjectsByType<SlidingDoor>(FindObjectsSortMode.None).First(d => d.name == "BoilerDoor").IsOpen}");
                sb.AppendLine(GridState());
                break;
            }
            case "cycle":
            {
                Player.Teleport(new Vector3(-19f, Y, -25.6f), Quaternion.Euler(0, 180, 0));
                foreach (string n in new[] { "Diagram_Interact", "EnergyLedger_Interact" })
                { Object.FindObjectsByType<InspectableObject>(FindObjectsSortMode.None).First(o => o.name == n).Interact(Interactor); ForceClose(); }
                sb.AppendLine($"READ_CYCLE={P.HasFlag("F4_READ_CYCLE")} diagram={Has("F4_CYCLE_DIAGRAM")} ledger={Has("F4_ENERGY_LEDGER")}");
                break;
            }
            case "truth":
            {
                Player.Teleport(new Vector3(8.6f, Y, -2.0f), Quaternion.Euler(0, 70, 0));
                dm.NodeShown += log;
                Bekir.Interact(Interactor);
                var ask = Node(dm).choices.First(c => c.nextNodeId == "truth");
                dm.Choose(ask);
                while (dm.IsRunning) dm.Continue();
                dm.NodeShown -= log;
                seen.ForEach(s => sb.AppendLine("  " + s));
                sb.AppendLine($"BEKIR_TRUTH={P.HasFlag("F4_BEKIR_TRUTH")}");
                break;
            }
            case "call":
            {
                Player.Teleport(new Vector3(0f, Y, -5.0f), Quaternion.Euler(0, 0, 0));
                var call = Object.FindObjectsByType<ElevatorCallPanel>(FindObjectsSortMode.None)
                    .OrderBy(c => Vector3.Distance(c.transform.position, Player.transform.position)).First();
                sb.AppendLine($"call panel '{call.name}' can={call.CanInteract(Interactor)} prompt='{call.Prompt}'");
                call.Interact(Interactor);
                sb.AppendLine($"after call: elevator={ElevatorController.Instance.State}");
                break;
            }
            case "board":
                Player.Teleport(new Vector3(0f, Y + 0.05f, 0.2f), Quaternion.identity);
                sb.AppendLine($"elevator={ElevatorController.Instance.State}");
                break;
            case "press":
            {
                var el = ElevatorController.Instance;
                var panel = Object.FindFirstObjectByType<ElevatorCabinPanel>();
                sb.AppendLine($"inside={el.PlayerInside} prompt='{panel.Prompt}' can={panel.CanInteract(Interactor)}");
                panel.Interact(Interactor);
                sb.AppendLine($"after press: elevator={el.State}");
                break;
            }
            case "check3":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"elevator={el.State} floor={el.CurrentFloor} playerY={Player.transform.position.y:F2} ARRIVED_F3={P.HasFlag("ARRIVED_F3")} game={GameStateManager.Instance.State} floorMgr={FloorManager.Instance.Current.data.displayName}");
                break;
            }
            case "gridsync":
            {
                var door = Object.FindObjectsByType<SlidingDoor>(FindObjectsSortMode.None).First(d => d.name == "BoilerDoor");
                sb.AppendLine($"after load: door open={door.IsOpen} steam={Grid.BoilerBlocked} objective='{ObjectiveManager.Instance.CurrentObjective}' clues={InventoryManager.Instance.Clues.Count}");
                sb.AppendLine(GridState());
                break;
            }
        }

        GuardAI kz = Kazanci;
        sb.AppendLine($"[{stage}] t={Time.time:F1} game={GameStateManager.Instance.State} floor={FloorManager.Instance.Current.data.floorNumber} player={Player.transform.position} " +
                      (kz != null ? $"kazanci={kz.State} susp={kz.Suspicion:F2} pos={kz.transform.position} dist={kz.DistanceToPlayer:F1} captures={CaptureManager.Instance.CaptureCount}" : "no kazanci"));
        return sb.ToString();
    }

    static string GridState()
    {
        var g = Grid;
        var cons = string.Join(" ", Enumerable.Range(0, 4).Select(i => $"{g.GetConsumer(i).label}={(g.IsOn(i) ? (g.Powered(i) ? "ON" : "on(unpowered)") : "off")}"));
        var gens = string.Join(" ", Enumerable.Range(0, 3).Select(i => $"{g.GetGenerator(i).label}:{(g.GetGenerator(i).online ? "online" : "OFF")}@{g.GetGenerator(i).speed:F2}"));
        var k = Kazanci;
        return $"  bus={g.Bus} load={g.Load}/{g.Capacity} left={g.SecondsLeft:F0}s steam={g.BoilerBlocked} | {cons} | {gens} | blackouts={P.GetCounter("F4_BLACKOUTS")} | kazanci hear={k?.FootstepHearingScale:F2} sight={k?.SightScale:F2}";
    }

    static bool Has(string clueId) => InventoryManager.Instance.Clues.Any(c => c.id == clueId);

    static void ForceClose()
    {
        InspectPanel.Instance.GetType().GetField("openedAt", NP).SetValue(InspectPanel.Instance, -10f);
        InspectPanel.Instance.Close();
    }

    static DialogueNode Node(DialogueManager dm) =>
        (DialogueNode)typeof(DialogueManager).GetField("currentNode", NP).GetValue(dm);
}
