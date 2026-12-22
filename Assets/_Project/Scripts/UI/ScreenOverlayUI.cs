using System.Collections;
using TheDescent.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// Full-screen end states: Game Over (with restart) and the chapter / ending card.
    /// </summary>
    public class ScreenOverlayUI : MonoBehaviour
    {
        public static ScreenOverlayUI Instance { get; private set; }

        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;

        public void Configure(CanvasGroup group, TMP_Text title, TMP_Text body, Button restart, Button quit)
        {
            panel = group; titleLabel = title; bodyLabel = body; restartButton = restart; quitButton = quit;
        }

        private void Awake()
        {
            Instance = this;
            panel.alpha = 0f;
            panel.blocksRaycasts = false;
            panel.interactable = false;
        }

        private void Start()
        {
            restartButton.onClick.AddListener(OnPrimary);
            quitButton.onClick.AddListener(MainMenu.ReturnToMenu);
        }

        private bool endingShown;

        // Game over: back to the last save. Ending: there is nothing after it yet, so the button returns to the menu.
        private void OnPrimary()
        {
            if (endingShown) MainMenu.ReturnToMenu();
            else MainMenu.LoadLastSave();
        }

        private void SetButtons(bool ending)
        {
            endingShown = ending;
            restartButton.GetComponentInChildren<TMP_Text>().text = ending ? "Ana menü" : "Son kayıttan devam";
            quitButton.GetComponentInChildren<TMP_Text>().text = ending ? "Oyundan çık" : "Ana menü";
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(ending ? PauseMenu.Quit : MainMenu.ReturnToMenu);
        }

        public void ShowGameOver(string reason)
        {
            titleLabel.text = "<color=#C2412D>KAYIT SİLİNDİ</color>";
            bodyLabel.text = reason;
            SetButtons(false);
            StartCoroutine(FadeIn(GameState.GameOver));
        }

        public void ShowEnding(string title, string body)
        {
            titleLabel.text = title;
            bodyLabel.text = body;
            SetButtons(true);
            StartCoroutine(FadeIn(GameState.Ending));
        }

        private IEnumerator FadeIn(GameState state)
        {
            GameStateManager.Instance.SetState(state);
            panel.blocksRaycasts = true;
            panel.interactable = true;
            MenuFocus.Select(restartButton);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 0.8f)
            {
                panel.alpha = t;
                yield return null;
            }
            panel.alpha = 1f;
        }
    }
}
