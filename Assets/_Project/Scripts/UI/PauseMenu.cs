using TheDescent.Core;
using TheDescent.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// ESC pause menu: Resume, Restart, Quit. Pausing sets timeScale to 0 through the GameStateManager.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private PlayerInputReader input;

        public void Configure(CanvasGroup group, Button resume, Button restart, Button quit, Button settings, PlayerInputReader reader)
        {
            panel = group; resumeButton = resume; restartButton = restart; quitButton = quit; settingsButton = settings; input = reader;
        }

        private void Start()
        {
            input.PausePressed += Toggle;
            resumeButton.onClick.AddListener(Resume);
            restartButton.onClick.AddListener(Restart);
            quitButton.onClick.AddListener(Quit);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(MainMenu.ReturnToMenu);
            SetVisible(false);
        }

        private void OnDestroy() { if (input != null) input.PausePressed -= Toggle; }

        private void Toggle()
        {
            GameStateManager gsm = GameStateManager.Instance;
            if (SettingsMenu.Instance != null && SettingsMenu.Instance.IsOpen) { SettingsMenu.Instance.Close(); return; }
            if (MainMenu.Instance != null && MainMenu.Instance.CloseSubPanel()) return;
            if (KeypadUI.IsOpen) return; // the keypad closes itself on Esc
            if (gsm.State == GameState.Paused) Resume();
            else if (gsm.State == GameState.Playing || gsm.State == GameState.Dialogue)
            {
                gsm.SetState(GameState.Paused);
                SetVisible(true);
                MenuFocus.Select(resumeButton);
            }
        }

        public void Resume()
        {
            if (GameStateManager.Instance.State != GameState.Paused) return;
            SetVisible(false);
            MenuFocus.Clear();
            GameStateManager.Instance.RestorePreviousState();
        }

        /// <summary>Back to the last autosave (a new game if there is none).</summary>
        public static void Restart() => MainMenu.LoadLastSave();

        [SerializeField] private Button mainMenuButton;
        public void SetMainMenuButton(Button b) => mainMenuButton = b;

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OpenSettings()
        {
            if (SettingsMenu.Instance == null) return;
            SetVisible(false);
            SettingsMenu.Instance.Open(() => { SetVisible(true); MenuFocus.Select(settingsButton); });
        }

        private void SetVisible(bool visible)
        {
            panel.alpha = visible ? 1f : 0f;
            panel.blocksRaycasts = visible;
            panel.interactable = visible;
        }
    }
}
