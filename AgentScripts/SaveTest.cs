using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TheDescent.AI;
using TheDescent.Core;
using TheDescent.Elevator;
using TheDescent.Inventory;
using TheDescent.Player;
using TheDescent.UI;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Save / load / main-menu test. Stages run in order across separate script runs (play mode persists).</summary>
public static class SaveTest
{
    const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;
    static ProgressionManager P => ProgressionManager.Instance;
    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, NP).GetValue(o);
    static CanvasGroup Group(string name) => Field<CanvasGroup>(MainMenu.Instance, name);
    static Button Btn(string name) => Field<Button>(MainMenu.Instance, name);

    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        switch (stage)
        {
            case "wipe":
                SaveManager.DeleteSave();
                sb.AppendLine($"deleted; HasSave={SaveManager.HasSave} path={SaveManager.SavePath}");
                break;

            case "menu":
                sb.AppendLine($"state={GameStateManager.Instance.State} menuAlpha={Group("menu").alpha} continueInteractable={Btn("continueButton").interactable} " +
                              $"info='{Field<TMPro.TMP_Text>(MainMenu.Instance, "continueInfo").text}' error='{Field<TMPro.TMP_Text>(MainMenu.Instance, "errorLabel").text}' HasSave={SaveManager.HasSave} timeScale={Time.timeScale} cursor={Cursor.lockState}");
                break;

            case "newgame":
                Btn("newGameButton").onClick.Invoke();
                sb.AppendLine($"after New: state={GameStateManager.Instance.State} confirmAlpha={Group("confirm").alpha} menuAlpha={Group("menu").alpha}");
                if (Group("confirm").alpha > 0.5f) { Btn("confirmYes").onClick.Invoke(); sb.AppendLine($"confirmed: HasSave={SaveManager.HasSave}"); }
                break;

            case "intro":
            {
                var tut = Object.FindFirstObjectByType<TutorialGuide>();
                bool open = Field<bool>(tut, "introOpen");
                sb.AppendLine($"introOpen={open} state={GameStateManager.Instance.State} autosave={SaveManager.Instance.AutosaveEnabled}");
                typeof(TutorialGuide).GetField("introOpenedAt", NP).SetValue(tut, -10f);
                if (open) typeof(TutorialGuide).GetMethod("OnContinue", NP).Invoke(tut, null);
                sb.AppendLine($"after continue: state={GameStateManager.Instance.State}");
                break;
            }

            case "status":
                sb.AppendLine($"saves={SaveManager.Instance.SaveCount} HasSave={SaveManager.HasSave} err={SaveManager.Instance.LastError}");
                break;

            case "snapshot":
            {
                var d = SaveManager.Read(out string err);
                sb.AppendLine($"file: err={err} floor={d?.floor} name={d?.floorName} flags={d?.flags.Count} clues={d?.clues.Count} captures={d?.captures} tutorialDone={d?.tutorialDone} objective='{d?.objective}' play={d?.playSeconds:F0}s");
                sb.AppendLine("live:  flags=" + P.Flags.Count() + " clues=" + InventoryManager.Instance.Clues.Count + " captures=" + CaptureManager.Instance.CaptureCount + " objective='" + ObjectiveManager.Instance.CurrentObjective + "'");
                sb.AppendLine("flags: " + string.Join(",", P.Flags.OrderBy(f => f)));
                break;
            }

            case "pausemenu":
            {
                // Esc → pause → "Kaydet ve ana menü"
                var pm = Object.FindFirstObjectByType<PauseMenu>();
                typeof(PauseMenu).GetMethod("Toggle", NP).Invoke(pm, null);
                sb.AppendLine($"paused: state={GameStateManager.Instance.State}");
                Field<Button>(pm, "mainMenuButton").onClick.Invoke();
                sb.AppendLine("ReturnToMenu invoked (scene reloads next frame)");
                break;
            }

            case "continue":
                Btn("continueButton").onClick.Invoke();
                sb.AppendLine($"continue pressed: state={GameStateManager.Instance.State} loadingAlpha={Group("loading").alpha}");
                break;

            case "verify":
            {
                var el = ElevatorController.Instance;
                var fm = FloorManager.Instance;
                var pl = PlayerController.Instance;
                sb.AppendLine($"state={GameStateManager.Instance.State} floor={fm.Current.data.floorNumber} elevatorFloor={el.CurrentFloor} elevatorState={el.State} unlocked6={el.IsFloorUnlocked(6)}");
                sb.AppendLine($"player={pl.transform.position} flags={P.Flags.Count()} clues={InventoryManager.Instance.Clues.Count} captures={CaptureManager.Instance.CaptureCount} objective='{ObjectiveManager.Instance.CurrentObjective}' loadingAlpha={Group("loading").alpha}");
                var door = Object.FindObjectsByType<SlidingDoor>(FindObjectsSortMode.None).FirstOrDefault();
                if (door != null) sb.AppendLine($"archive door: {door.name} panelLocal={Field<Transform>(door, "panel")?.localPosition}");
                var rot = Object.FindFirstObjectByType<Rotator>();
                if (rot != null) sb.AppendLine($"searchlight enabled={rot.enabled} dps={Field<Vector3>(rot, "degreesPerSecond")}");
                var tut = Object.FindFirstObjectByType<TutorialGuide>();
                sb.AppendLine($"tutorial introOpen={Field<bool>(tut, "introOpen")} tipActive={Field<bool>(tut, "tipActive")} autosave={SaveManager.Instance.AutosaveEnabled}");
                sb.AppendLine("active floors: " + string.Join(",", fm.Floors.Where(f => f.root != null && f.root.activeSelf).Select(f => f.data.floorNumber)));
                break;
            }

            case "corrupt":
                File.WriteAllText(SaveManager.SavePath, "{ this is not json");
                sb.AppendLine("main save corrupted; backup exists=" + File.Exists(SaveManager.SavePath + ".bak"));
                break;

            case "reload":
                MainMenu.ReturnToMenu();
                sb.AppendLine("reloading to menu");
                break;
        }
        return sb.ToString();
    }
}
