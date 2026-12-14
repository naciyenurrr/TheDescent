using System.Linq;
using System.Text;
using TheDescent.Core;
using TheDescent.Dialogue;
using TheDescent.Elevator;
using TheDescent.Interaction;
using TheDescent.Inventory;
using TheDescent.NPC;
using TheDescent.Player;
using TheDescent.UI;
using UnityEngine;

/// <summary>
/// Automated play-test of the Floor 7 loop, run in stages while the game is in Play mode.
/// Stage "focus": teleport in front of the intake form and report what the interactor focuses.
/// Stage "loop" : drive the whole puzzle through the real components and report every flag.
/// Stage "ride" : call the elevator, board, descend. Stage "check": report after arrival.
/// </summary>
public static class PlaytestF7
{
    static PlayerController Player => Object.FindFirstObjectByType<PlayerController>();
    static PlayerInteractor Interactor => Object.FindFirstObjectByType<PlayerInteractor>();
    static ProgressionManager P => ProgressionManager.Instance;

    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        switch (stage)
        {
            case "focus":
                Player.Teleport(new Vector3(-13.9f, 0f, -3.1f), Quaternion.Euler(0, 90, 0));
                sb.AppendLine("teleported next to the intake form; focused (from previous scan) = " + Interactor.Focused?.Prompt);
                break;

            case "focus2":
                sb.AppendLine("focused = " + (Interactor.Focused == null ? "NONE" : Interactor.Focused.Prompt));
                break;

            case "loop":
            {
                var form = Object.FindObjectsByType<InspectableObject>(FindObjectsSortMode.None).First(o => o.name == "IntakeForm_Interact");
                form.Interact(Interactor);
                sb.AppendLine($"after form: state={GameStateManager.Instance.State} READ_FORM={P.HasFlag("F7_READ_FORM")} clues={InventoryManager.Instance.Clues.Count} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                InspectPanel.Instance.GetType().GetField("openedAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(InspectPanel.Instance, -10f);
                InspectPanel.Instance.Close();
                sb.AppendLine($"after close: state={GameStateManager.Instance.State}");

                // Mara: with the form she should pick the 'WithForm' conversation.
                var mara = Object.FindObjectsByType<NPCDialogue>(FindObjectsSortMode.None).First(n => n.DisplayName == "17");
                var dm = DialogueManager.Instance;
                string lastText = "";
                dm.NodeShown += (s, n, ch) => lastText = $"{s}: {n.text} [{ch.Count} choices]";
                mara.Interact(Interactor);
                sb.AppendLine("mara start -> " + lastText);
                var node = CurrentNode(dm);
                dm.Choose(node.choices[2]); // "Memur'u nasıl geçerim?"
                sb.AppendLine("  -> " + lastText);
                dm.Continue();
                sb.AppendLine("  -> " + lastText);
                dm.Continue();
                sb.AppendLine($"mara done: running={dm.IsRunning} WARNED={P.HasFlag("F7_MARA_WARNED")} clues={InventoryManager.Instance.Clues.Count} objective='{ObjectiveManager.Instance.CurrentObjective}'");

                // Registrar: wrong answer first.
                var reg = Object.FindObjectsByType<NPCDialogue>(FindObjectsSortMode.None).First(n => n.DisplayName == "Kayıt Memuru");
                reg.Interact(Interactor);
                dm.Continue(); // to the question
                node = CurrentNode(dm);
                sb.AppendLine("registrar question -> " + lastText);
                dm.Choose(node.choices[0]); // "Ada" (wrong)
                sb.AppendLine("  wrong -> " + lastText);
                dm.Continue();
                sb.AppendLine($"after wrong: strikes={P.GetCounter("F7_WRONG_ANSWER_STRIKES")} locked={reg.IsLocked} prompt='{reg.Prompt}' unlocked={ElevatorController.Instance.IsFloorUnlocked(7)}");
                reg.Interact(Interactor);
                sb.AppendLine($"talk while locked -> running={dm.IsRunning}");

                reg.LockFor(0f);
                reg.Interact(Interactor);
                dm.Continue();
                node = CurrentNode(dm);
                dm.Choose(node.choices[2]); // "Ben Denek 41'im"
                sb.AppendLine("  right -> " + lastText);
                dm.Continue();
                sb.AppendLine("  -> " + lastText);
                dm.Continue();
                sb.AppendLine($"registered={P.HasFlag("F7_REGISTERED")} elevatorUnlocked={ElevatorController.Instance.IsFloorUnlocked(7)} state={GameStateManager.Instance.State} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }

            case "ride":
            {
                var el = ElevatorController.Instance;
                el.Call(7);
                sb.AppendLine($"called: state={el.State}");
                Player.Teleport(new Vector3(0f, 0.05f, 0.2f), Quaternion.Euler(0, 0, 0));
                break;
            }

            case "board":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"inside={el.PlayerInside} doorsOpen={el.Stops[0].doors.IsOpen}");
                var panel = Object.FindFirstObjectByType<ElevatorCabinPanel>();
                sb.AppendLine($"cabin panel canInteract={panel.CanInteract(Interactor)} prompt='{panel.Prompt}'");
                panel.Interact(Interactor);
                sb.AppendLine($"after press: elevator={el.State} game={GameStateManager.Instance.State}");
                break;
            }

            case "check":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"elevator={el.State} floor={el.CurrentFloor} cabinY={el.Cabin.position.y:F2} playerY={Player.transform.position.y:F2} parent={(Player.transform.parent ? Player.transform.parent.name : "none")}");
                sb.AppendLine($"ARRIVED_F6={P.HasFlag("ARRIVED_F6")} game={GameStateManager.Instance.State} floorMgr={FloorManager.Instance.Current.data.displayName}");
                break;
            }
        }
        return sb.ToString();
    }

    static DialogueNode CurrentNode(DialogueManager dm) =>
        (DialogueNode)typeof(DialogueManager).GetField("currentNode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(dm);
}
