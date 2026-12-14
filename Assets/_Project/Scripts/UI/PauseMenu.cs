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
        [SerializeField] private PlayerInputReader input;

        public void Configure(CanvasGroup group, Button resume, Button restart, Button quit, PlayerInputReader reader)
        {
            panel = group; resumeButton = resume; restartButton = restart; quitButton = quit; input = reader;
        }

        private void Start()
        {
            input.PausePressed += Toggle;
            resumeButton.onClick.AddListener(Resume);
            restartButton.onClick.AddListener(Restart);
            quitButton.onClick.AddListener(Quit);
            SetVisible(false);
        }

        private void OnDestroy() { if (input != null) input.PausePressed -= Toggle; }

        private void Toggle()
        {
            GameStateManager gsm = GameStateManager.Instance;
            if (gsm.State == GameState.Paused) Resume();
            else if (gsm.State == GameState.Playing || gsm.State == GameState.Dialogue)
            {
                gsm.SetState(GameState.Paused);
                SetVisible(true);
            }
        }

        public void Resume()
        {
            if (GameStateManager.Instance.State != GameState.Paused) return;
            SetVisible(false);
            GameStateManager.Instance.RestorePreviousState();
        }

        public static void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetVisible(bool visible)
        {
            panel.alpha = visible ? 1f : 0f;
            panel.blocksRaycasts = visible;
            panel.interactable = visible;
        }
    }
}
