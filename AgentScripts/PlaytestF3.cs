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

/// <summary>Automated play-test of Floor 3 (Koğuş). Enter via a save placed on floor 3 (menu → Continue).</summary>
public static class PlaytestF3
{
    const float Y = -56f;
    const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;
    static PlayerController Player => PlayerController.Instance;
    static PlayerInteractor Interactor => Object.FindFirstObjectByType<PlayerInteractor>();
    static ProgressionManager P => ProgressionManager.Instance;
    static WardWatch Watch => WardWatch.Instance;
    static GuardAI Guard => GuardAI.All.FirstOrDefault(g => g.Config.displayName == "Nöbetçi");
    static NPCDialogue Npc(string name) => Object.FindObjectsByType<NPCDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .First(n => n.DisplayName == name && n.transform.position.y < -50f);
    static WardWitness Witness(string id) => Object.FindObjectsByType<WardWitness>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(w => w.Id == id);
    static T Named<T>(string n) where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(o => o.name == n && o.transform.position.y < -50f);

    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        var dm = DialogueManager.Instance;
        var seen = new List<string>();
        System.Action<string, DialogueNode, List<(DialogueChoice choice, bool available)>> log =
            (s, n, ch) => seen.Add($"{s}: {n.text.Substring(0, Mathf.Min(75, n.text.Length))}… [{string.Join(" / ", ch.Select(c => (c.available ? "" : "(x)") + c.choice.text.Substring(0, Mathf.Min(34, c.choice.text.Length))))}]");

        // Talk to an NPC, taking the choices whose text starts with the given prefixes in order (else: continue).
        void Talk(string npc, params string[] picks)
        {
            dm.NodeShown += log;
            Npc(npc).Interact(Interactor);
            int k = 0;
            for (int guard = 0; guard < 30 && dm.IsRunning; guard++)
            {
                DialogueNode node = Node(dm);
                if (node.choices.Count > 0)
                {
                    if (k >= picks.Length) { dm.Choose(node.choices.Last()); continue; }
                    var pick = node.choices.FirstOrDefault(c => c.text.StartsWith(picks[k]));
                    if (pick == null) { sb.AppendLine($"  !! no choice starting '{picks[k]}'"); dm.Choose(node.choices.Last()); k++; continue; }
                    k++;
                    dm.Choose(pick);
                }
                else dm.Continue();
            }
            dm.NodeShown -= log;
            seen.ForEach(s => sb.AppendLine("  " + s));
            seen.Clear();
        }

        switch (stage)
        {
            case "start":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"floor={FloorManager.Instance.Current.data.displayName} elevator={el.CurrentFloor}/{el.State} unlocked3={el.IsFloorUnlocked(3)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                sb.AppendLine($"active roots: {string.Join(",", FloorManager.Instance.Floors.Where(f => f.root.activeSelf).Select(f => f.data.floorNumber))}");
                break;
            }
            case "mara1":
                Player.Teleport(new Vector3(9.5f, Y, -14.4f), Quaternion.Euler(0, 180, 0));
                Talk("Mara", "Seni yukarıda", "Neden ben");
                sb.AppendLine($"MET={P.HasFlag("F3_MET_MARA")} account={Has("F3_MARA_ACCOUNT")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            case "marahub":
                Player.Teleport(new Vector3(9.5f, Y, -14.4f), Quaternion.Euler(0, 180, 0));
                Talk("Mara", "Sonra");
                break;
            case "kaan1":
                Player.Teleport(new Vector3(-6.6f, Y, -14.8f), Quaternion.Euler(0, 180, 0));
                Talk("Kaan", "Salı akşamı");
                sb.AppendLine($"kaanStatement={Has("F3_KAAN_STATEMENT")}");
                break;
            case "defne1":
                Player.Teleport(new Vector3(1.7f, Y, -27.8f), Quaternion.Euler(0, 180, 0));
                Talk("Defne", "Salı gecesi");
                sb.AppendLine($"defneStatement={Has("F3_DEFNE_STATEMENT")} trust={Watch.Trust("DEFNE")}");
                break;
            case "clues":
                foreach (string n in new[] { "Roster_Interact", "Seating_Interact", "ShiftLog_Interact", "Photo_Interact" })
                { Named<InspectableObject>(n).Interact(Interactor); ForceClose(); }
                sb.AppendLine($"roster={Has("F3_ROSTER")} seating={Has("F3_SEATING")} log={Has("F3_LAUNDRY_LOG")} photo={Has("F3_DEFNE_PHOTO")} clues={InventoryManager.Instance.Clues.Count}");
                break;
            case "defnephoto":
                Player.Teleport(new Vector3(1.7f, Y, -27.8f), Quaternion.Euler(0, 180, 0));
                Talk("Defne", "Yemekhanede");
                sb.AppendLine($"trust={Watch.Trust("DEFNE")} TRUST_DEFNE={P.HasFlag("F3_TRUST_DEFNE")}");
                Talk("Defne", "Salı gecesi");
                sb.AppendLine($"defneStatement={Has("F3_DEFNE_STATEMENT")}");
                break;
            case "kaanseen":
            {
                // Kaan looks straight at his own locker while the player opens it.
                var k = Witness("KAAN"); Freeze(k, -27f);
                Player.Teleport(new Vector3(-9.6f, Y, -11.4f), Quaternion.Euler(0, 0, 0));
                var search = Named<SuspiciousSearch>("Locker_KAAN");
                sb.AppendLine($"prompt='{search.Prompt}' kaanSees={k.SeesPlayer()}");
                search.Interact(Interactor); ForceClose();
                sb.AppendLine($"reports={P.GetCounter("F3_REPORTS")} guardAlert={Watch.GuardAlert} guard={Guard.State} letter={Has("F3_KAAN_LETTER")}");
                Player.Teleport(new Vector3(9.5f, Y, -14.4f), Quaternion.Euler(0, 180, 0));   // walk away to the dining hall
                break;
            }
            case "guard":
                sb.AppendLine($"guard={Guard.State} susp={Guard.Suspicion:F2} sightScale={Guard.SightScale:F2} pos={Guard.transform.position}");
                break;
            case "unseen":
            {
                var k = Witness("KAAN"); Freeze(k, 150f);   // looking away, at the corridor door
                Player.Teleport(new Vector3(-14.6f, Y, -11.4f), Quaternion.Euler(0, 0, 0));
                var search = Named<SuspiciousSearch>("Locker_MARA");
                int before = P.GetCounter("F3_REPORTS");
                sb.AppendLine($"prompt='{search.Prompt}' kaanSees={k.SeesPlayer()} maraSees={Witness("MARA").SeesPlayer()}");
                search.Interact(Interactor); ForceClose();
                sb.AppendLine($"reports {before}->{P.GetCounter("F3_REPORTS")} maraTrust={Watch.Trust("MARA")}");
                Unfreeze(k);
                break;
            }
            case "defneseen":
            {
                var d = Witness("DEFNE"); Freeze(d, 90f);
                Player.Teleport(new Vector3(6.1f, Y, -29.4f), Quaternion.Euler(0, 90, 0));
                var lint = Named<SuspiciousSearch>("Dryer2_Lint");
                int t0 = Watch.Trust("DEFNE");
                sb.AppendLine($"prompt='{lint.Prompt}' defneSees={d.SeesPlayer()}");
                lint.Interact(Interactor); ForceClose();
                sb.AppendLine($"key={Has("F3_HOOK_KEY")} defneTrust {t0}->{Watch.Trust("DEFNE")} TRUST_DEFNE={P.HasFlag("F3_TRUST_DEFNE")} reports={P.GetCounter("F3_REPORTS")}");
                Unfreeze(d);
                break;
            }
            case "accusewrong":
                Player.Teleport(new Vector3(9.5f, Y, -14.4f), Quaternion.Euler(0, 180, 0));
                Talk("Mara", "Muhbiri buldum", "Defne");
                sb.AppendLine($"maraTrust={Watch.Trust("MARA")} DISTRUST={P.HasFlag("F3_DISTRUST_MARA")} KNOWN={P.HasFlag("F3_INFORMANT_KNOWN")}");
                Talk("Mara", "Eşyalarını");
                sb.AppendLine($"after apology: maraTrust={Watch.Trust("MARA")} DISTRUST={P.HasFlag("F3_DISTRUST_MARA")}");
                break;
            case "accuseright":
                Player.Teleport(new Vector3(9.5f, Y, -14.4f), Quaternion.Euler(0, 180, 0));
                Talk("Mara", "Muhbiri buldum", "Kaan");
                sb.AppendLine($"KNOWN={P.HasFlag("F3_INFORMANT_KNOWN")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            case "spare":
                Player.Teleport(new Vector3(-6.6f, Y, -14.8f), Quaternion.Euler(0, 180, 0));
                Talk("Kaan", "Anahtar", "Kimseye");
                sb.AppendLine($"SPARED={P.HasFlag("F3_SPARED")} DECIDED={P.HasFlag("F3_DECIDED")} unlocked={ElevatorController.Instance.IsFloorUnlocked(3)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            case "handover":
                Player.Teleport(new Vector3(-6.6f, Y, -14.8f), Quaternion.Euler(0, 180, 0));
                Talk("Kaan", "Anahtar", "Seni nöbetçiye");
                break;
            case "world":
            {
                var grate = Named<SlidingDoor>("TunnelGrate"); var maint = Named<SlidingDoor>("MaintDoor");
                var kaan = Witness("KAAN").gameObject;
                var lever = Named<FlagLever>("ElevatorLockLever");
                sb.AppendLine($"grateOpen={grate.IsOpen} maintDoorOpen={maint.IsOpen} kaanActive={kaan.activeSelf} lever='{lever.Prompt}' handleZ={lever.transform.Find("Handle").localEulerAngles.z:F0} " +
                              $"HANDED={P.HasFlag("F3_HANDED_OVER")} SPARED={P.HasFlag("F3_SPARED")} OPEN={P.HasFlag("F3_ELEVATOR_OPEN")} unlocked={ElevatorController.Instance.IsFloorUnlocked(3)} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
            }
            case "tunnel":
            {
                // Free space along the tunnel for a crouched capsule (1.15 m) vs a standing one (1.8 m).
                var cc = Player.GetComponent<CharacterController>();
                float r = cc.radius;
                Vector3[] path = { new Vector3(-8.2f, 0, -30f), new Vector3(-12f, 0, -30f), new Vector3(-16f, 0, -30f), new Vector3(-19.2f, 0, -30f),
                                   new Vector3(-19.2f, 0, -24f), new Vector3(-19.2f, 0, -16f), new Vector3(-19.2f, 0, -8f), new Vector3(-19.2f, 0, -6f),
                                   new Vector3(-16f, 0, -6f), new Vector3(-12.5f, 0, -6f), new Vector3(-11.2f, 0, -6f), new Vector3(-9f, 0, -6f) };
                int mask = 1 << LayerMask.NameToLayer("Environment");
                var crouchFree = new List<bool>(); var standFree = new List<bool>();
                foreach (Vector3 lp in path)
                {
                    Vector3 p = lp + Vector3.up * Y;
                    crouchFree.Add(!Physics.CheckCapsule(p + Vector3.up * (r + 0.05f), p + Vector3.up * (1.15f - r), r * 0.95f, mask, QueryTriggerInteraction.Ignore));
                    standFree.Add(!Physics.CheckCapsule(p + Vector3.up * (r + 0.05f), p + Vector3.up * (1.8f - r), r * 0.95f, mask, QueryTriggerInteraction.Ignore));
                }
                sb.AppendLine("crouch free: " + string.Join("", crouchFree.Select(b => b ? "1" : "0")) + "   stand free: " + string.Join("", standFree.Select(b => b ? "1" : "0")));
                float len = 0; for (int i = 1; i < path.Length; i++) len += Vector3.Distance(path[i - 1], path[i]);
                sb.AppendLine($"tunnel length ≈ {len:F1} m → crouch-walk {len / 1.3f:F0} s");
                break;
            }
            case "lever":
                Player.Teleport(new Vector3(-8.2f, Y, -5.0f), Quaternion.Euler(0, 0, 0));
                Named<FlagLever>("ElevatorLockLever").Interact(Interactor);
                sb.AppendLine($"OPEN={P.HasFlag("F3_ELEVATOR_OPEN")} unlocked={ElevatorController.Instance.IsFloorUnlocked(3)}");
                break;
            case "reveal":
                Player.Teleport(new Vector3(9.5f, Y, -14.4f), Quaternion.Euler(0, 180, 0));
                Talk("Mara", "Ne sözü");
                sb.AppendLine($"PROMISE={P.HasFlag("F3_MARA_PROMISE")} date={Has("F3_MARA_DATE")} objective='{ObjectiveManager.Instance.CurrentObjective}'");
                break;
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
            case "check2":
            {
                var el = ElevatorController.Instance;
                sb.AppendLine($"elevator={el.State} floor={el.CurrentFloor} playerY={Player.transform.position.y:F2} ARRIVED_F2={P.HasFlag("ARRIVED_F2")} game={GameStateManager.Instance.State} floorMgr={FloorManager.Instance.Current.data.displayName}");
                break;
            }
        }

        GuardAI gd = Guard;
        sb.AppendLine($"[{stage}] t={Time.time:F1} game={GameStateManager.Instance.State} floor={FloorManager.Instance.Current.data.floorNumber} player={Player.transform.position} " +
                      (gd != null ? $"guard={gd.State} dist={gd.DistanceToPlayer:F1} captures={CaptureManager.Instance.CaptureCount}" : "no guard"));
        return sb.ToString();
    }

    // Stop a witness's look-around and point it somewhere (test only).
    static void Freeze(WardWitness w, float yaw)
    {
        typeof(WardWitness).GetField("sweepAngle", NP).SetValue(w, 0f);
        w.transform.rotation = Quaternion.Euler(0, yaw, 0);
    }
    static void Unfreeze(WardWitness w)
    {
        float sweep = w.Id == "DEFNE" ? 80f : w.Id == "KAAN" ? 65f : 0f;
        typeof(WardWitness).GetField("sweepAngle", NP).SetValue(w, sweep);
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
