using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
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

/// <summary>Automated play-test of Floor 5 (Bahçe). Enter via a save placed on floor 5 (menu → Continue).</summary>
public static class PlaytestF5
{
    const float Y = -28f;
    const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;
    static PlayerController Player => PlayerController.Instance;
    static PlayerInteractor Interactor => Object.FindFirstObjectByType<PlayerInteractor>();
    static ProgressionManager P => ProgressionManager.Instance;
    static ValveManifold Man => Object.FindFirstObjectByType<ValveManifold>();
    static NPCDialogue Selin => Object.FindObjectsByType<NPCDialogue>(FindObjectsSortMode.None).First(n => n.DisplayName.Contains("Selin"));

    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        var dm = DialogueManager.Instance;
        var seen = new List<string>();
        System.Action<string, DialogueNode, List<(DialogueChoice choice, bool available)>> log =
            (s, n, ch) => { lastVisible = ch.Select(c => c.choice).ToList(); seen.Add($"{s}: {n.text.Substring(0, Mathf.Min(70, n.text.Length))}… [{string.Join(" / ", ch.Select(c => (c.available ? "" : "(x)") + c.choice.text.Substring(0, Mathf.Min(28, c.choice.text.Length))))}]"); };

        switch (stage)
        {
            case "start":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"floor={FloorManager.Instance.Current.data.displayName} elevator={el.CurrentFloor}/{el.State} unlocked5={el.IsFloorUnlocked(5)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                sb.AppendLine($"manifold pressure={Man.Pressure} solved={Man.Solved} valves={string.Join(",", Man.Valves.Select(v => v.Label + (v.IsOpen ? "1" : "0")))}");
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
            case "selin1":
            {
                Player.Teleport(new Vector3(0.2f, Y, -14.2f), Quaternion.Euler(0, 240, 0));
                dm.NodeShown += log;
                Selin.Interact(Interactor);
                dm.Choose(Node(dm).choices[1]);     // "Buradan nasıl aşağı inerim?"
                dm.Continue();                      // down → offer
                dm.Choose(Node(dm).choices[1]);     // refuse
                while (dm.IsRunning) dm.Continue();
                dm.NodeShown -= log;
                seen.ForEach(s => sb.AppendLine("  " + s));
                sb.AppendLine($"MET={P.HasFlag("F5_MET_SELIN")} REFUSED={P.HasFlag("F5_REFUSED_PILL")} TOOK={P.HasFlag("F5_TOOK_PILL")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "selin2":
            {
                dm.NodeShown += log;
                Selin.Interact(Interactor);
                var pill = Node(dm).choices.FirstOrDefault(c => c.text.StartsWith("Hapı"));
                sb.AppendLine($"second talk choices={Node(dm).choices.Count} pillOffered={pill != null}");
                if (pill != null) dm.Choose(pill);
                while (dm.IsRunning) dm.Continue();
                // Third talk: the pill choice must be gone.
                Selin.Interact(Interactor);
                sb.AppendLine($"third talk pill still offered={Visible(dm).Any(c => c.text.StartsWith("Hapı"))}");
                while (dm.IsRunning) { var n = Node(dm); if (n.choices.Count > 0) dm.Choose(n.choices.Last()); else dm.Continue(); }
                dm.NodeShown -= log;
                seen.ForEach(s => sb.AppendLine("  " + s));
                sb.AppendLine($"TOOK={P.HasFlag("F5_TOOK_PILL")} pillClue={Has("F5_PILL")}");
                break;
            }
            case "clues":
            {
                foreach (string n in new[] { "Label_Interact", "Calendar_Interact", "PumpPlate", "Ledger_Interact", "PatientFile_Interact" })
                    foreach (var o in Object.FindObjectsByType<InspectableObject>(FindObjectsSortMode.None).Where(o => o.name == n))
                    { o.Interact(Interactor); ForceClose(); }
                sb.AppendLine($"labels A-D={Has("F5_LABEL_A")},{Has("F5_LABEL_B")},{Has("F5_LABEL_C")},{Has("F5_LABEL_D")} calendar={Has("F5_CALENDAR")} plate={Has("F5_PUMP_PLATE")} ledger={Has("F5_DOSE_LEDGER")} file={Has("F5_PATIENT_41")} clues={InventoryManager.Instance.Clues.Count}");
                break;
            }
            case "goto":
            {
                // Stand in front of the manifold (local x 12.9, z -23), facing the valves (+x).
                Player.Teleport(new Vector3(12.6f, Y, -22.6f), Quaternion.Euler(0, 90, 0));
                Player.GetComponent<PlayerCameraRig>().SetYaw(90f);
                break;
            }
            case "wrong":
            {
                var m = Man;
                m.Valves[0].Interact(Interactor); m.Valves[1].Interact(Interactor);   // A + B = 5 bar, but B is not today's line
                sb.AppendLine($"A+B open: pressure={m.Pressure} matches={m.Matches()}");
                Vector3 before = Player.transform.position;
                Object.FindFirstObjectByType<PumpLever>().Interact(Interactor);
                sb.AppendLine($"after pump: solved={m.Solved} bursts={m.BurstCount} counter={P.GetCounter("F5_BURSTS")} blocked={m.Blocked} valves={string.Join(",", m.Valves.Select(v => v.IsOpen ? 1 : 0))}");
                sb.AppendLine($"valve canInteract={m.Valves[0].CanInteract(Interactor)} prompt='{m.Valves[0].Prompt}' lever can={Object.FindFirstObjectByType<PumpLever>().CanInteract(Interactor)}");
                sb.AppendLine($"player pushed {before} -> {Player.transform.position}");
                break;
            }
            case "puff":
                Object.FindFirstObjectByType<SteamCloud>().Burst(12f);
                break;
            case "steamstate":
            {
                var m = Man;
                var steam = Object.FindFirstObjectByType<SteamCloud>();
                var puff = steam.transform.GetChild(0).GetComponent<Renderer>();
                sb.AppendLine($"blocked={m.Blocked} puffVisible={puff.enabled} blocker={steam.GetComponent<Collider>().enabled} readout='{m.GetComponentInChildren<TMPro.TextMeshPro>(true)}'");
                break;
            }
            case "right":
            {
                var m = Man;
                var steam = Object.FindFirstObjectByType<SteamCloud>();
                typeof(SteamCloud).GetField("startedAt", NP).SetValue(steam, -100f);  // skip the 12 s wait
                sb.AppendLine($"steam cleared: blocked={m.Blocked} valveCan={m.Valves[0].CanInteract(Interactor)}");
                Player.Teleport(new Vector3(12.6f, Y, -22.6f), Quaternion.Euler(0, 90, 0));
                m.Valves[0].Interact(Interactor); m.Valves[2].Interact(Interactor); m.Valves[3].Interact(Interactor);
                sb.AppendLine($"A+C+D open: pressure={m.Pressure} matches={m.Matches()}");
                Object.FindFirstObjectByType<PumpLever>().Interact(Interactor);
                sb.AppendLine($"after pump: PRESSURE_OK={P.HasFlag("F5_PRESSURE_OK")} solved={m.Solved} valveCan={m.Valves[0].CanInteract(Interactor)} prompt='{m.Valves[0].Prompt}' objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "door":
            {
                var door = Object.FindObjectsByType<SlidingDoor>(FindObjectsSortMode.None).First(d => d.name == "HydraulicDoor");
                sb.AppendLine($"hydraulic door open={door.IsOpen} panelLocalY={door.transform.Find("Panel").localPosition.y:F2}");
                break;
            }
            case "records":
            {
                Player.Teleport(new Vector3(-8.5f, Y, 4.6f), Quaternion.Euler(0, 270, 0));
                foreach (string n in new[] { "Protocol_Interact", "Letter_Interact" })
                { Object.FindObjectsByType<InspectableObject>(FindObjectsSortMode.None).First(o => o.name == n).Interact(Interactor); ForceClose(); }
                sb.AppendLine($"READ_PROTOCOL={P.HasFlag("F5_READ_PROTOCOL")} protocol={Has("F5_PROTOCOL")} letter={Has("F5_SELIN_LETTER")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "confront":
            {
                Player.Teleport(new Vector3(0.2f, Y, -14.2f), Quaternion.Euler(0, 240, 0));
                dm.NodeShown += log;
                Selin.Interact(Interactor);
                var avail = Visible(dm);
                sb.AppendLine($"confront opening choices: {string.Join(" | ", avail.Select(c => c.text.Substring(0, Mathf.Min(30, c.text.Length))))}");
                dm.Choose(Node(dm).choices[0]);     // protocol
                dm.Choose(Node(dm).choices[0]);     // ledger
                while (dm.IsRunning) dm.Continue();
                dm.NodeShown -= log;
                seen.ForEach(s => sb.AppendLine("  " + s));
                sb.AppendLine($"YIELDED={P.HasFlag("F5_SELIN_YIELDED")} unlocked5={ElevatorController.Instance.IsFloorUnlocked(5)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "call":
            {
                Player.Teleport(new Vector3(0f, Y, -5.0f), Quaternion.Euler(0, 0, 0));
                var call = Object.FindObjectsByType<ElevatorCallPanel>(FindObjectsSortMode.None)
                    .OrderBy(c => Vector3.Distance(c.transform.position, Player.transform.position)).First();
                sb.AppendLine($"call panel '{call.name}' y={call.transform.position.y:F1} can={call.CanInteract(Interactor)} prompt='{call.Prompt}'");
                call.Interact(Interactor);
                sb.AppendLine($"after call: elevator={ElevatorController.Instance.State}");
                break;
            }
            case "board":
            {
                var el = ElevatorController.Instance;
                Player.Teleport(new Vector3(0f, Y + 0.05f, 0.2f), Quaternion.identity);
                sb.AppendLine($"elevator={el.State} floor={el.CurrentFloor}");
                break;
            }
            case "press":
            {
                var el = ElevatorController.Instance;
                var panel = Object.FindFirstObjectByType<ElevatorCabinPanel>();
                sb.AppendLine($"inside={el.PlayerInside} prompt='{panel.Prompt}' can={panel.CanInteract(Interactor)}");
                panel.Interact(Interactor);
                sb.AppendLine($"after press: elevator={el.State}");
                break;
            }
            case "check4":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"elevator={el.State} floor={el.CurrentFloor} playerY={Player.transform.position.y:F2} ARRIVED_F4={P.HasFlag("ARRIVED_F4")} game={GameStateManager.Instance.State} floorMgr={FloorManager.Instance.Current.data.displayName}");
                break;
            }
            case "manifoldsync":
            {
                var m = Man;
                var door = Object.FindObjectsByType<SlidingDoor>(FindObjectsSortMode.None).First(d => d.name == "HydraulicDoor");
                sb.AppendLine($"after load: solved={m.Solved} pressure={m.Pressure} valves={string.Join(",", m.Valves.Select(v => v.IsOpen ? 1 : 0))} door open={door.IsOpen} panelY={door.transform.Find("Panel").localPosition.y:F2} objective='{ObjectiveManager.Instance.CurrentObjective}' TOOK={P.HasFlag("F5_TOOK_PILL")} clues={InventoryManager.Instance.Clues.Count}");
                break;
            }
        }

        sb.AppendLine($"[{stage}] t={Time.time:F1} game={GameStateManager.Instance.State} floor={FloorManager.Instance.Current.data.floorNumber} player={Player.transform.position}");
        return sb.ToString();
    }

    static bool Has(string clueId) => InventoryManager.Instance.Clues.Any(c => c.id == clueId);

    static List<DialogueChoice> lastVisible = new List<DialogueChoice>();
    static List<DialogueChoice> Visible(DialogueManager dm) => lastVisible;

    static void ForceClose()
    {
        InspectPanel.Instance.GetType().GetField("openedAt", NP).SetValue(InspectPanel.Instance, -10f);
        InspectPanel.Instance.Close();
    }

    static DialogueNode Node(DialogueManager dm) =>
        (DialogueNode)typeof(DialogueManager).GetField("currentNode", NP).GetValue(dm);
}
