using TheDescent.Core;
using TheDescent.Player;
using TMPro;
using UnityEngine;

namespace TheDescent.UI
{
    /// <summary>
    /// Full-screen "reading" panel for documents and inspected objects.
    /// Opening it pauses player control (Dialogue state); E / click closes it.
    /// </summary>
    public class InspectPanel : MonoBehaviour
    {
        public static InspectPanel Instance { get; private set; }

        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private PlayerInputReader input;

        private bool open;
        private float openedAt;

        public bool IsOpen => open;

        public void Configure(CanvasGroup group, TMP_Text title, TMP_Text body, PlayerInputReader reader)
        {
            panel = group; titleLabel = title; bodyLabel = body; input = reader;
        }

        private void Awake()
        {
            Instance = this;
            SetVisible(false);
        }

        private void Start() => input.DialogueContinuePressed += Close;
        private void OnDestroy() { if (input != null) input.DialogueContinuePressed -= Close; }

        public void Show(string title, string body)
        {
            titleLabel.text = title;
            bodyLabel.text = body;
            open = true;
            openedAt = Time.unscaledTime;
            SetVisible(true);
            GameStateManager.Instance.SetState(GameState.Dialogue);
        }

        public void Close()
        {
            if (!open || Time.unscaledTime - openedAt < 0.2f) return;
            open = false;
            SetVisible(false);
            if (GameStateManager.Instance.State == GameState.Dialogue)
                GameStateManager.Instance.SetState(GameState.Playing);
        }

        private void SetVisible(bool visible)
        {
            panel.alpha = visible ? 1f : 0f;
            panel.blocksRaycasts = visible;
            panel.interactable = visible;
        }
    }
}
