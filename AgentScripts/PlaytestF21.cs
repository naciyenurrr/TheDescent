using System.Collections.Generic;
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

/// <summary>Automated play-test of Floor 2 (Arşiv) and Floor 1 (Temel). Enter via a save placed on floor 2 or 1.</summary>
public static class PlaytestF21
{
    const float Y2 = -70f, Y1 = -84f;
    const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;
    static PlayerController Player => PlayerController.Instance;
    static PlayerInteractor Interactor => Object.FindFirstObjectByType<PlayerInteractor>();
    static ProgressionManager P => ProgressionManager.Instance;
    static GuardAI Hunter(int i) => GuardAI.All.First(g => g.name == "Avci_" + i);
    static T Named<T>(string n) where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(o => o.name == n);
    static T One<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();

    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        var dm = DialogueManager.Instance;
        var seen = new List<string>();
        var shown = new List<DialogueChoice>();
        System.Action<string, DialogueNode, List<(DialogueChoice choice, bool available)>> log =
            (s, n, ch) => { shown.Clear(); shown.AddRange(ch.Where(c => c.available).Select(c => c.choice)); } ;
        log += (s, n, ch) => seen.Add($"{s}: {n.text.Substring(0, Mathf.Min(80, n.text.Length))}… [{string.Join(" / ", ch.Select(c => (c.available ? "" : "(x)") + c.choice.text.Substring(0, Mathf.Min(40, c.choice.text.Length))))}]");

        void Talk(NPCDialogue npc, params string[] picks)
        {
            dm.NodeShown += log;
            npc.Interact(Interactor);
            int k = 0;
            for (int guard = 0; guard < 30 && dm.IsRunning; guard++)
            {
                DialogueNode node = Node(dm);
                if (node.choices.Count > 0)
                {
                    if (k >= picks.Length) { dm.Choose(node.choices.Last()); continue; }
                    var pick = shown.FirstOrDefault(c => c.text.Contains(picks[k]));
                    if (pick == null) { sb.AppendLine($"  !! no choice containing '{picks[k]}'"); dm.Choose(node.choices.Last()); k++; continue; }
                    k++;
                    dm.Choose(pick);
                }
                else dm.Continue();
            }
            dm.NodeShown -= log;
            seen.ForEach(s => sb.AppendLine("  " + s));
            seen.Clear();
        }
        string Hunters() => string.Join(" | ", new[] { 1, 2 }.Select(i => { var h = Hunter(i); return $"Avci_{i} {h.State} susp={h.Suspicion:F2} dist={h.DistanceToPlayer:F1} sees={h.CanSeePlayerNow}"; }));
        var term = One<AccessCodeTerminal>();
        var seq = One<ShutdownSequence>();

        switch (stage)
        {
            // ---------------- Floor 2 ----------------
            case "start2":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"floor={FloorManager.Instance.Current.data.displayName} elevator={el.CurrentFloor}/{el.State} unlocked2={el.IsFloorUnlocked(2)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                sb.AppendLine($"active roots: {string.Join(",", FloorManager.Instance.Floors.Where(f => f.root.activeSelf).Select(f => f.data.floorNumber))}");
                sb.AppendLine(Hunters());
                break;
            }
            case "notice":
                Named<InspectableObject>("Notice_Interact").Interact(Interactor); ForceClose();
                sb.AppendLine($"notice={Has("F2_NOTICE")}");
                break;
            case "entry":
                Player.Teleport(new Vector3(0f, Y2, -11f), Quaternion.Euler(0, 180, 0));
                break;
            case "entry2":
                Player.Teleport(new Vector3(0f, Y2, -13.6f), Quaternion.Euler(0, 180, 0));
                break;
            case "entrycheck":
                sb.AppendLine($"IN_ARCHIVE={P.HasFlag("F2_IN_ARCHIVE")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            case "sample":
                Player.Teleport(new Vector3(-20.5f, Y2, -24.6f), Quaternion.Euler(0, 270, 0));
                Named<InspectableObject>("Transcript_Interact").Interact(Interactor); ForceClose();
                sb.AppendLine($"sample={Has("F2_SAMPLE")} READ={P.HasFlag("F2_READ_SAMPLE")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            case "hunters":
                sb.AppendLine(Hunters());
                break;
            case "spotted":
            {
                // stand 5 m in front of hunter 1, in plain view
                var h = Hunter(1);
                Vector3 p = h.transform.position + h.transform.forward * 5f; p.y = Y2;
                Player.Teleport(p, Quaternion.LookRotation(-h.transform.forward));
                sb.AppendLine($"placed at {p} in front of Avci_1 ({h.transform.position})");
                break;
            }
            case "hide":
                Player.Teleport(new Vector3(0f, Y2, -8f), Quaternion.Euler(0, 0, 0));
                break;
            case "termwrong":
            {
                Player.Teleport(new Vector3(16.4f, Y2, -23.3f), Quaternion.Euler(0, 90, 0));
                sb.AppendLine($"prompt='{term.Prompt}' can={term.CanInteract(Interactor)} codeLen={term.CodeLength} instr='{term.Instruction}'");
                string r = term.Submit("418", out bool alarm);
                sb.AppendLine($"submit 418 → alarm={alarm} '{r.Replace("\n", " ")}' stage={term.CurrentStage} alarms={term.AlarmCount}");
                Player.Teleport(new Vector3(0f, Y2, -8f), Quaternion.Euler(0, 0, 0));
                break;
            }
            case "termright":
            {
                Player.Teleport(new Vector3(16.4f, Y2, -23.3f), Quaternion.Euler(0, 90, 0));
                sb.AppendLine($"can={term.CanInteract(Interactor)}");
                foreach (string code in new[] { "952", "3142", "1403" })
                {
                    int len = term.CodeLength;
                    string r = term.Submit(code, out bool alarm);
                    sb.AppendLine($"  len={len} submit {code} → alarm={alarm} '{r.Replace("\n", " ")}' stage={term.CurrentStage}");
                }
                sb.AppendLine($"OFFICE_OPEN={P.HasFlag("F2_OFFICE_OPEN")} solved={term.Solved} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "office":
            {
                Transform panel = Named<Transform>("OfficeDoor").Find("Panel");
                sb.AppendLine($"door panel local z={panel.localPosition.z:F2} (open ≈ 2.05)");
                Player.Teleport(new Vector3(21.5f, Y2, -24.6f), Quaternion.Euler(0, 90, 0));
                Named<InspectableObject>("Docs_Interact").Interact(Interactor); ForceClose();
                Named<InspectableObject>("Kayit42_Interact").Interact(Interactor); ForceClose();
                sb.AppendLine($"docs={Has("F2_DOCS")} k42={Has("F2_KAYIT42")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "lever2":
            {
                var lever = Named<FlagLever>("ElevatorLockLever_F2");
                Player.Teleport(new Vector3(25.8f, Y2, -27.5f), Quaternion.Euler(0, 90, 0));
                sb.AppendLine($"prompt='{lever.Prompt}' can={lever.CanInteract(Interactor)}");
                lever.Interact(Interactor);
                sb.AppendLine($"UNLOCKED={P.HasFlag("F2_UNLOCKED")} elevatorUnlocked2={ElevatorController.Instance.IsFloorUnlocked(2)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "world2":
                sb.AppendLine($"officeDoorZ={Named<Transform>("OfficeDoor").Find("Panel").localPosition.z:F2} lever handle z={Named<FlagLever>("ElevatorLockLever_F2").transform.Find("Handle").localEulerAngles.z:F0} " +
                              $"stage={term.CurrentStage} solved={term.Solved} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;

            // ---------------- elevator ----------------
            case "call":
            {
                float y = Player.transform.position.y;
                Player.Teleport(new Vector3(0f, y, -5.0f), Quaternion.Euler(0, 0, 0));
                var call = Object.FindObjectsByType<ElevatorCallPanel>(FindObjectsSortMode.None)
                    .OrderBy(c => Vector3.Distance(c.transform.position, Player.transform.position)).First();
                sb.AppendLine($"call panel '{call.name}' can={call.CanInteract(Interactor)} prompt='{call.Prompt}'");
                call.Interact(Interactor);
                sb.AppendLine($"after call: elevator={ElevatorController.Instance.State}");
                break;
            }
            case "board":
            {
                float y = Player.transform.position.y;
                Player.Teleport(new Vector3(0f, y + 0.05f, 0.2f), Quaternion.identity);
                sb.AppendLine($"elevator={ElevatorController.Instance.State}");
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
            case "check1":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"elevator={el.State} floor={el.CurrentFloor} playerY={Player.transform.position.y:F2} ARRIVED_F1={P.HasFlag("ARRIVED_F1")} game={GameStateManager.Instance.State} floorMgr={FloorManager.Instance.Current.data.displayName} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }

            // ---------------- Floor 1 ----------------
            case "start1":
                sb.AppendLine($"floor={FloorManager.Instance.Current.data.displayName} objective='{ObjectiveManager.Instance.CurrentObjective}' records={P.HasFlag("F1_RECORDS")} shutdown={P.HasFlag("F1_SHUTDOWN")}");
                sb.AppendLine($"resultDoorZ={Named<Transform>("ResultDoor").Find("Panel").localPosition.z:F2} stairDoorX={Named<Transform>("StairDoor").Find("Panel").localPosition.x:F2}");
                break;
            case "early":
            {
                var b3 = Named<ShutdownBreaker>("Breaker_3");
                Player.Teleport(new Vector3(-0.7f, Y1, -29.6f), Quaternion.Euler(0, 180, 0));
                b3.Interact(Interactor);
                sb.AppendLine($"breaker before records: progress={seq.Progress} down={b3.IsDown} failures={seq.Failures}");
                break;
            }
            case "records":
            {
                var rec = One<RecordTerminal>();
                Player.Teleport(new Vector3(-20.5f, Y1, -27f), Quaternion.Euler(0, 270, 0));
                sb.AppendLine($"prompt='{rec.Prompt}' found={rec.CountFound()}");
                rec.Interact(Interactor); ForceClose();
                sb.AppendLine($"RECORDS={P.HasFlag("F1_RECORDS")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "wrongvalves":
            {
                var b3 = Named<ShutdownBreaker>("Breaker_3");
                Player.Teleport(new Vector3(-0.7f, Y1, -29.6f), Quaternion.Euler(0, 180, 0));
                sb.AppendLine($"valvesCorrect={seq.ValvesCorrect()} (all open)");
                b3.Interact(Interactor);
                sb.AppendLine($"breaker 3 → progress={seq.Progress} down={b3.IsDown} failures={seq.Failures}");
                break;
            }
            case "valves":
            {
                Player.Teleport(new Vector3(-1f, Y1, -24.8f), Quaternion.Euler(0, 180, 0));
                var vb = Named<ShutdownValve>("Valve_B");
                sb.AppendLine($"prompt='{vb.Prompt}'");
                vb.Interact(Interactor);
                sb.AppendLine($"B open={vb.IsOpen} wheelZ={vb.transform.Find("Wheel").localEulerAngles.z:F0} valvesCorrect={seq.ValvesCorrect()}");
                break;
            }
            case "wrongorder":
            {
                Player.Teleport(new Vector3(-0.7f, Y1, -29.6f), Quaternion.Euler(0, 180, 0));
                Named<ShutdownBreaker>("Breaker_3").Interact(Interactor);
                sb.AppendLine($"3 → progress={seq.Progress}");
                Named<ShutdownBreaker>("Breaker_2").Interact(Interactor);
                sb.AppendLine($"2 → progress={seq.Progress} failures={seq.Failures} anyDown={Object.FindObjectsByType<ShutdownBreaker>(FindObjectsSortMode.None).Any(b => b.IsDown)}");
                break;
            }
            case "rightorder":
            {
                Player.Teleport(new Vector3(-0.7f, Y1, -29.6f), Quaternion.Euler(0, 180, 0));
                foreach (int n in new[] { 3, 1, 4, 2 })
                {
                    var b = Named<ShutdownBreaker>("Breaker_" + n);
                    b.Interact(Interactor);
                    sb.AppendLine($"  {n} → progress={seq.Progress} down={b.IsDown} handleX={b.transform.Find("Handle").localEulerAngles.x:F0}");
                }
                sb.AppendLine($"SHUTDOWN={P.HasFlag("F1_SHUTDOWN")} objective='{ObjectiveManager.Instance.CurrentObjective}' valveB can={Named<ShutdownValve>("Valve_B").CanInteract(Interactor)}");
                break;
            }
            case "director":
            {
                Player.Teleport(new Vector3(21.6f, Y1, -27f), Quaternion.Euler(0, 90, 0));
                Talk(Named<NPCDialogue>("Director"), "Neden", "düşüneyim");
                sb.AppendLine($"TRUTH={P.HasFlag("F1_TRUTH")} truthClue={Has("F1_TRUTH")} DECIDED={P.HasFlag("F1_DECIDED")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "decidesurface":
                Player.Teleport(new Vector3(21.6f, Y1, -27f), Quaternion.Euler(0, 90, 0));
                Talk(Named<NPCDialogue>("Director"), "Döngüyü kırıyorum");
                sb.AppendLine($"SURFACE_OPEN={P.HasFlag("F1_SURFACE_OPEN")} DECIDED={P.HasFlag("F1_DECIDED")} E42={P.HasFlag("ENDING_42")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            case "decidetrap":
                // the extra answer unlocked by linking two clues in the journal
                P.SetFlag("DEDUCED_OFFER");
                Player.Teleport(new Vector3(21.6f, Y1, -27f), Quaternion.Euler(0, 90, 0));
                Talk(Named<NPCDialogue>("Director"), "Bu teklifi daha önce", "Yine de kabul");
                sb.AppendLine($"E42={P.HasFlag("ENDING_42")} DECIDED={P.HasFlag("F1_DECIDED")}");
                break;
            case "fall":
                Player.Teleport(new Vector3(30f, Y1 - 6f, -20f), Quaternion.identity);
                break;
            case "decide42":
                Player.Teleport(new Vector3(21.6f, Y1, -27f), Quaternion.Euler(0, 90, 0));
                Talk(Named<NPCDialogue>("Director"), "Teklifi kabul");
                sb.AppendLine($"E42={P.HasFlag("ENDING_42")} DECIDED={P.HasFlag("F1_DECIDED")}");
                break;
            case "directoroffer":
                // full first conversation, accepting the offer straight away
                Player.Teleport(new Vector3(21.6f, Y1, -27f), Quaternion.Euler(0, 90, 0));
                Talk(Named<NPCDialogue>("Director"), "Yalan", "Teklifi kabul");
                sb.AppendLine($"E42={P.HasFlag("ENDING_42")} TRUTH={P.HasFlag("F1_TRUTH")}");
                break;
            case "climb":
            {
                Player.Teleport(new Vector3(0f, Y1, -49f), Quaternion.Euler(0, 180, 0));
                var cc = Player.GetComponent<CharacterController>();
                Vector3 start = Player.transform.position;
                for (int i = 0; i < 400; i++) cc.Move(new Vector3(0f, -0.04f, -0.06f));
                sb.AppendLine($"stairDoorX={Named<Transform>("StairDoor").Find("Panel").localPosition.x:F2} from {start} → {Player.transform.position} (local y {Player.transform.position.y - Y1:F2})");
                break;
            }
            case "climbcheck":
                sb.AppendLine($"ENDING_SURFACE={P.HasFlag("ENDING_SURFACE")} game={GameStateManager.Instance.State}");
                break;
            case "end":
            {
                var ov = ScreenOverlayUI.Instance;
                var title = (TMPro.TMP_Text)ov.GetType().GetField("titleLabel", NP).GetValue(ov);
                sb.AppendLine($"game={GameStateManager.Instance.State} title='{title.text}'");
                break;
            }
        }

        sb.AppendLine($"[{stage}] t={Time.time:F1} game={GameStateManager.Instance.State} floor={FloorManager.Instance.Current.data.floorNumber} player={Player.transform.position} captures={CaptureManager.Instance.CaptureCount}");
        return sb.ToString();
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
