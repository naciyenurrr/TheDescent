using System;
using System.Collections;
using System.Globalization;
using TheDescent.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// Title screen and the game's boot flow. The game is one scene, so "returning to the menu" or
    /// "loading the last save" reloads the scene; <see cref="NextBoot"/> survives the reload and tells
    /// the fresh scene what to do: show the menu, start a new game, or continue the save.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public enum BootAction { ShowMenu, NewGame, Continue }

        /// <summary>What the next scene load should do. Static: survives SceneManager.LoadScene.</summary>
        public static BootAction NextBoot = BootAction.ShowMenu;

        public static MainMenu Instance { get; private set; }

        [SerializeField] private CanvasGroup menu;
        [SerializeField] private Button continueButton, newGameButton, settingsButton, creditsButton, quitButton;
        [SerializeField] private TMP_Text continueInfo;
        [SerializeField] private CanvasGroup confirm;
        [SerializeField] private Button confirmYes, confirmNo;
        [SerializeField] private CanvasGroup credits;
        [SerializeField] private Button creditsBack;
        [SerializeField] private CanvasGroup loading;
        [SerializeField] private TMP_Text loadingLabel;
        [SerializeField] private TMP_Text errorLabel;

        private SaveData pendingSave;

        public bool IsOpen => menu.alpha > 0.5f;

        public void Configure(CanvasGroup menuGroup, Button cont, Button newGame, Button settings, Button creditsBtn, Button quit,
            TMP_Text contInfo, CanvasGroup confirmGroup, Button yes, Button no, CanvasGroup creditsGroup, Button back,
            CanvasGroup loadingGroup, TMP_Text loadingText, TMP_Text error)
        {
            menu = menuGroup; continueButton = cont; newGameButton = newGame; settingsButton = settings; creditsButton = creditsBtn; quitButton = quit;
            continueInfo = contInfo; confirm = confirmGroup; confirmYes = yes; confirmNo = no; credits = creditsGroup; creditsBack = back;
            loading = loadingGroup; loadingLabel = loadingText; errorLabel = error;
        }

        private void Awake()
        {
            Instance = this;
            Show(menu, false); Show(confirm, false); Show(credits, false); Show(loading, false);
        }

        private void Start()
        {
            continueButton.onClick.AddListener(ContinueGame);
            newGameButton.onClick.AddListener(OnNewGamePressed);
            settingsButton.onClick.AddListener(OpenSettings);
            creditsButton.onClick.AddListener(() => { Show(menu, false); Show(credits, true); MenuFocus.Select(creditsBack); });
            creditsBack.onClick.AddListener(CloseCredits);
            quitButton.onClick.AddListener(PauseMenu.Quit);
            confirmYes.onClick.AddListener(() => { Show(confirm, false); StartNewGame(true); });
            confirmNo.onClick.AddListener(CloseConfirm);

            BootAction action = NextBoot;
            NextBoot = BootAction.ShowMenu;
            if (PerformanceMonitor.BenchmarkMode || PerformanceMonitor.PerfLogMode) action = BootAction.NewGame; // measuring: straight into the game
            StartCoroutine(Boot(action));
        }

        private IEnumerator Boot(BootAction action)
        {
            yield return null; // every system has run Start
            switch (action)
            {
                case BootAction.NewGame: StartNewGame(false); break;
                case BootAction.Continue: ContinueGame(); break;
                default: OpenMenu(); break;
            }
        }

        // ------------------------------------------------------------------ menu

        public void OpenMenu()
        {
            GameStateManager.Instance.SetState(GameState.MainMenu);
            string error = null;
            pendingSave = SaveManager.HasSave ? SaveManager.Read(out error) : null;
            bool canContinue = pendingSave != null;
            continueButton.interactable = canContinue;
            continueInfo.text = canContinue ? Describe(pendingSave) : (SaveManager.HasSave ? "" : "Kayıtlı oyun yok");
            errorLabel.text = SaveManager.HasSave && !canContinue ? error : "";
            Show(menu, true);
            MenuFocus.Select(canContinue ? continueButton : newGameButton);
        }

        private static string Describe(SaveData d)
        {
            string when = DateTime.TryParse(d.savedAtIso, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime t)
                ? t.ToString("d MMMM yyyy, HH:mm", CultureInfo.GetCultureInfo("tr-TR")) : "";
            TimeSpan played = TimeSpan.FromSeconds(d.playSeconds);
            string time = played.TotalHours >= 1 ? $"{(int)played.TotalHours} sa {played.Minutes} dk" : $"{Math.Max(1, played.Minutes)} dk";
            return $"Kat {d.floor} · {d.floorName}\n<size=80%><color=#8A9099>{when} · oynama süresi {time}</color></size>";
        }

        private void OnNewGamePressed()
        {
            if (SaveManager.HasSave) { Show(menu, false); Show(confirm, true); MenuFocus.Select(confirmNo); }
            else StartNewGame(true);
        }

        private void OpenSettings()
        {
            Show(menu, false);
            SettingsMenu.Instance.Open(() => { Show(menu, true); MenuFocus.Select(settingsButton); });
        }

        // Each panel gives the selection back to the button that opened it. Without this the keyboard kept pointing
        // at a hidden button, and the next arrow key + Enter could land on "Çıkış".
        private void CloseCredits() { Show(credits, false); Show(menu, true); MenuFocus.Select(creditsButton); }
        private void CloseConfirm() { Show(confirm, false); Show(menu, true); MenuFocus.Select(newGameButton); }

        /// <summary>Esc on the title screen: close the credits or the confirmation. False if neither is open.</summary>
        public bool CloseSubPanel()
        {
            if (credits.interactable) { CloseCredits(); return true; }
            if (confirm.interactable) { CloseConfirm(); return true; }
            return false;
        }

        // ------------------------------------------------------------------ start / continue

        /// <param name="deleteSave">True when chosen from the menu: the old save is replaced by this run.</param>
        private void StartNewGame(bool deleteSave)
        {
            if (deleteSave) SaveManager.DeleteSave();
            Show(menu, false);
            MenuFocus.Clear();
            GameStateManager.Instance.SetState(GameState.Playing);
            SaveManager.Instance.AutosaveEnabled = !PerformanceMonitor.BenchmarkMode && !PerformanceMonitor.PerfLogMode;
            var tutorial = FindFirstObjectByType<TutorialGuide>();
            if (tutorial != null) tutorial.Begin();
        }

        private void ContinueGame()
        {
            SaveData d = pendingSave ?? SaveManager.Read(out _);
            if (d == null) { OpenMenu(); return; }
            StartCoroutine(ContinueRoutine(d));
        }

        private IEnumerator ContinueRoutine(SaveData d)
        {
            Show(menu, false);
            MenuFocus.Clear();
            loadingLabel.text = ""; // the floor title card under it announces the floor as the card fades
            Show(loading, true);
            GameStateManager.Instance.SetState(GameState.Cutscene);
            yield return SaveManager.Instance.Restore(d);
            var tutorial = FindFirstObjectByType<TutorialGuide>();
            if (tutorial != null) tutorial.Skip();
            yield return new WaitForSecondsRealtime(0.6f); // let the loading card be read; lights settle
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 2f) { loading.alpha = a; yield return null; }
            Show(loading, false);
            if (GameStateManager.Instance.State == GameState.Cutscene) GameStateManager.Instance.SetState(GameState.Playing);
            SaveManager.Instance.AutosaveEnabled = true;
            HUDController.Notify("Kayıt yüklendi.");
        }

        // ------------------------------------------------------------------ scene-level actions (pause menu, game over, ending)

        /// <summary>Reload the scene and show the title screen. Saves first if the moment allows.</summary>
        public static void ReturnToMenu()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.AutosaveEnabled && GameStateManager.Instance.State == GameState.Paused)
                SaveManager.Instance.Save();
            Reload(BootAction.ShowMenu);
        }

        /// <summary>Reload the scene and continue from the save file (or start fresh if there is none).</summary>
        public static void LoadLastSave() => Reload(SaveManager.HasSave ? BootAction.Continue : BootAction.NewGame);

        private static void Reload(BootAction action)
        {
            NextBoot = action;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static void Show(CanvasGroup g, bool visible)
        {
            if (g == null) return;
            g.alpha = visible ? 1f : 0f;
            g.blocksRaycasts = visible;
            g.interactable = visible;
        }
    }
}
