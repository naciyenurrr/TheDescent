using System.Linq;
using System.Reflection;
using System.Text;
using TheDescent.AI;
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

/// <summary>Automated play-test of Floor 6 (run after PlaytestF7 has ridden the elevator down).</summary>
public static class PlaytestF6
{
    const float Y = -14f;
    static PlayerController Player => PlayerController.Instance;
    static PlayerInteractor Interactor => Object.FindFirstObjectByType<PlayerInteractor>();
    static ProgressionManager P => ProgressionManager.Instance;
    static GuardAI Gozcu => GuardAI.All.First(g => g.Config.displayName == "Gözcü");

    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        var dm = DialogueManager.Instance;
        string last = "";
        System.Action<string, DialogueNode, System.Collections.Generic.List<(DialogueChoice choice, bool available)>> log = (s, n, ch) => last = $"{s}: {n.text} [{ch.Count}]";

        switch (stage)
        {
            case "lockedlift":
            {
                var el = ElevatorController.Instance;
                Player.Teleport(new Vector3(0f, Y + 0.05f, 0.2f), Quaternion.identity);
                Object.FindFirstObjectByType<ElevatorCabinPanel>().Interact(Interactor);
                sb.AppendLine($"press while locked: elevator={el.State} floor={el.CurrentFloor} unlocked6={el.IsFloorUnlocked(6)}");
                Player.Teleport(new Vector3(0f, Y, -5.6f), Quaternion.Euler(0, 180, 0));
                break;
            }
            case "teo":
            {
                Player.Teleport(new Vector3(-4.2f, Y, 4.3f), Quaternion.Euler(0, 180, 0));
                var teo = Object.FindObjectsByType<NPCDialogue>(FindObjectsSortMode.None).First(n => n.DisplayName.StartsWith("Teo"));
                dm.NodeShown += log;
                teo.Interact(Interactor);
                sb.AppendLine("teo -> " + last);
                dm.Choose(Node(dm).choices[1]); sb.AppendLine("  gozcu -> " + last);
                dm.Continue(); sb.AppendLine("  -> " + last);
                dm.Continue(); sb.AppendLine("  -> " + last);
                dm.Continue();
                dm.NodeShown -= log;
                sb.AppendLine($"MET_TEO={P.HasFlag("F6_MET_TEO")} teoList={Has("F6_TEO_LIST")} state={GameStateManager.Instance.State} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "hear":
            {
                // Put the player 3 m from Gözcü and emit the noises a crouched / walking / running step makes.
                GuardAI g = Gozcu;
                Vector3 pos = g.transform.position + g.transform.right * 3f; pos.y = Y;
                Player.Teleport(pos, Quaternion.identity);
                NoiseSystem.Emit(pos, 1.6f, NoiseKind.Footstep);
                sb.AppendLine($"crouch step @3m: state={g.State} susp={g.Suspicion:F2} (expected: not heard)");
                NoiseSystem.Emit(pos, 5f, NoiseKind.Footstep);
                sb.AppendLine($"walk step @3m queued: susp={g.Suspicion:F2}");
                break;
            }
            case "run":
            {
                GuardAI g = Gozcu;
                for (int i = 0; i < 3; i++) NoiseSystem.Emit(Player.transform.position, 12f, NoiseKind.Footstep);
                sb.AppendLine($"3 running steps queued: state={g.State} susp={g.Suspicion:F2}");
                break;
            }
            case "codes":
            {
                foreach (var plate in Object.FindObjectsByType<InspectableObject>(FindObjectsSortMode.None).Where(o => o.name == "Plate_Interact"))
                {
                    plate.Interact(Interactor);
                    ForceClose();
                }
                var log2 = Object.FindObjectsByType<InspectableObject>(FindObjectsSortMode.None).First(o => o.name == "MaintenanceLog");
                log2.Interact(Interactor); ForceClose();
                sb.AppendLine($"codes: K1={Has("F6_CAM_K1")} K2={Has("F6_CAM_K2")} K3={Has("F6_CAM_K3")} K4={Has("F6_CAM_K4")} log={Has("F6_MAINT_LOG")} clues={InventoryManager.Instance.Clues.Count}");
                break;
            }
            case "wrong":
            {
                Player.Teleport(new Vector3(11.0f, Y, -3.6f), Quaternion.Euler(0, 90, 0));
                var term = Object.FindFirstObjectByType<CameraLoopTerminal>();
                term.Interact(Interactor);
                Type("418");
                sb.AppendLine($"after K1 code: alarms={term.AlarmCount} looped={term.LoopedCount} keypadOpen={KeypadUI.IsOpen} canInteract={term.CanInteract(Interactor)}");
                sb.AppendLine("feedback: " + Field<TMPro.TMP_Text>(KeypadUI.Instance, "feedback").text.Replace("\n", " | "));
                break;
            }
            case "right":
            {
                var term = Object.FindFirstObjectByType<CameraLoopTerminal>();
                typeof(CameraLoopTerminal).GetField("lockedUntil", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(term, 0f);
                term.Interact(Interactor);
                Type("123"); // unknown code → alarm
                sb.AppendLine($"unknown code: alarms={term.AlarmCount}");
                typeof(CameraLoopTerminal).GetField("lockedUntil", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(term, 0f);
                if (!KeypadUI.IsOpen) term.Interact(Interactor);
                foreach (string c in new[] { "952", "207", "952", "663" }) Type(c);
                sb.AppendLine("feedback: " + Field<TMPro.TMP_Text>(KeypadUI.Instance, "feedback").text.Replace("\n", " | "));
                KeypadUI.Instance.Close();
                sb.AppendLine($"LOOP_SET={P.HasFlag("F6_LOOP_SET")} looped={term.LoopedCount}/{term.RequiredCount} unlocked6={ElevatorController.Instance.IsFloorUnlocked(6)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "afterloop":
            {
                var door = Object.FindFirstObjectByType<SlidingDoor>();
                var rot = Object.FindFirstObjectByType<Rotator>();
                sb.AppendLine($"door open={door.IsOpen} panelLocalZ={door.transform.Find("Panel").localPosition.z:F2} searchlight rotating={rot.enabled}");
                break;
            }
            case "confront":
            {
                var teo = Object.FindObjectsByType<NPCDialogue>(FindObjectsSortMode.None).First(n => n.DisplayName.StartsWith("Teo"));
                // Talk before the loop is set would pick 'Confront'; after the loop it picks 'AfterLoop'. Report which.
                dm.NodeShown += log;
                teo.Interact(Interactor);
                sb.AppendLine("teo now -> " + last);
                var node = Node(dm);
                if (node != null && node.choices.Count > 0) { dm.Choose(node.choices[0]); sb.AppendLine("  log choice -> " + last); dm.Continue(); sb.AppendLine("  -> " + last); dm.Continue(); sb.AppendLine("  -> " + last); }
                while (dm.IsRunning) dm.Continue();
                dm.NodeShown -= log;
                sb.AppendLine($"TEO_TRUTH={P.HasFlag("F6_TEO_TRUTH")} state={GameStateManager.Instance.State}");
                break;
            }
            case "archive":
            {
                Player.Teleport(new Vector3(-8f, Y, -2.8f), Quaternion.identity);
                var tape = Object.FindObjectsByType<InspectableObject>(FindObjectsSortMode.None).First(o => o.name == "Tape39");
                tape.Interact(Interactor); ForceClose();
                sb.AppendLine($"SAW_TAPES={P.HasFlag("F6_SAW_TAPES")} tape39={Has("F6_TAPE_39")} objective='{ObjectiveManager.Instance.CurrentObjective}' state={GameStateManager.Instance.State}");
                break;
            }
            case "descend":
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
            case "check5":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"elevator={el.State} floor={el.CurrentFloor} playerY={Player.transform.position.y:F2} ARRIVED_F5={P.HasFlag("ARRIVED_F5")} game={GameStateManager.Instance.State} floorMgr={FloorManager.Instance.Current.data.displayName}");
                break;
            }
        }

        GuardAI gz = GuardAI.All.FirstOrDefault(g => g.Config.displayName == "Gözcü");
        sb.AppendLine($"[{stage}] t={Time.time:F1} game={GameStateManager.Instance.State} floor={FloorManager.Instance.Current.data.floorNumber} player={Player.transform.position} " +
                      (gz != null ? $"gozcu={gz.State} susp={gz.Suspicion:F2} pos={gz.transform.position} dist={gz.DistanceToPlayer:F1} captures={CaptureManager.Instance.CaptureCount}" : "no gozcu"));
        return sb.ToString();
    }

    static bool Has(string clueId) => InventoryManager.Instance.Clues.Any(c => c.id == clueId);

    static void Type(string code)
    {
        foreach (char ch in code) KeypadUI.Instance.Type(ch - '0');
        KeypadUI.Instance.Submit();
    }

    static void ForceClose()
    {
        InspectPanel.Instance.GetType().GetField("openedAt", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(InspectPanel.Instance, -10f);
        InspectPanel.Instance.Close();
    }

    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);

    static DialogueNode Node(DialogueManager dm) =>
        (DialogueNode)typeof(DialogueManager).GetField("currentNode", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(dm);
}
