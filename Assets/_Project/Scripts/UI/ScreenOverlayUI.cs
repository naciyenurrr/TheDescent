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
            restartButton.onClick.AddListener(PauseMenu.Restart);
            quitButton.onClick.AddListener(PauseMenu.Quit);
        }

        public void ShowGameOver(string reason)
        {
            titleLabel.text = "<color=#C2412D>KAYIT SİLİNDİ</color>";
            bodyLabel.text = reason;
            StartCoroutine(FadeIn(GameState.GameOver));
        }

        public void ShowEnding(string title, string body)
        {
            titleLabel.text = title;
            bodyLabel.text = body;
            StartCoroutine(FadeIn(GameState.Ending));
        }

        private IEnumerator FadeIn(GameState state)
        {
            GameStateManager.Instance.SetState(state);
            panel.blocksRaycasts = true;
            panel.interactable = true;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 0.8f)
            {
                panel.alpha = t;
                yield return null;
            }
            panel.alpha = 1f;
        }
    }
}
