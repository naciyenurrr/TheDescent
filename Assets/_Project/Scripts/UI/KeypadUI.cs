using System.Collections;
using TheDescent.Core;
using TheDescent.Puzzles;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// Code entry screen for terminals. Works with the keyboard (digits, Backspace, Enter, Esc)
    /// and with the mouse (on-screen keypad). Shows the terminal's live status beside the keypad.
    /// </summary>
    public class KeypadUI : MonoBehaviour
    {
        public static KeypadUI Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.terminal != null;

        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text entry;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private Button[] digitButtons = new Button[10];
        [SerializeField] private Button clearButton, enterButton, closeButton;
        [SerializeField] private AudioSource clickSource;

        private IKeypadTerminal terminal;
        private int CodeLength => terminal != null ? terminal.CodeLength : 3;
        private string typed = "";
        private float openedAt;

        public void Configure(CanvasGroup g, TMP_Text statusText, TMP_Text entryText, TMP_Text feedbackText,
            Button[] digits, Button clear, Button enter, Button close, AudioSource click)
        {
            group = g; status = statusText; entry = entryText; feedback = feedbackText;
            digitButtons = digits; clearButton = clear; enterButton = enter; closeButton = close; clickSource = click;
        }

        private void Awake()
        {
            Instance = this;
            SetVisible(false);
        }

        private void Start()
        {
            for (int i = 0; i < digitButtons.Length; i++)
            {
                int d = i;
                digitButtons[i].onClick.AddListener(() => Type(d));
            }
            clearButton.onClick.AddListener(Backspace);
            enterButton.onClick.AddListener(Submit);
            closeButton.onClick.AddListener(Close);
        }

        public void Open(IKeypadTerminal t)
        {
            terminal = t;
            typed = "";
            openedAt = Time.unscaledTime;
            feedback.text = t.Solved ? "" : t.Instruction;
            Refresh();
            SetVisible(true);
            GameStateManager.Instance.SetState(GameState.Dialogue);
        }

        public void Close()
        {
            if (terminal == null) return;
            terminal = null;
            SetVisible(false);
            if (GameStateManager.Instance.State == GameState.Dialogue) GameStateManager.Instance.SetState(GameState.Playing);
        }

        private void Update()
        {
            if (terminal == null || Time.unscaledTime - openedAt < 0.15f) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            MenuFocus.Clear(); // Enter confirms the code; it must not also press the on-screen key clicked last
            for (int d = 0; d <= 9; d++)
            {
                if (kb[DigitKey(d)].wasPressedThisFrame || kb[(Key)((int)Key.Numpad0 + d)].wasPressedThisFrame) Type(d);
            }
            if (kb.backspaceKey.wasPressedThisFrame) Backspace();
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Submit();
            if (kb.escapeKey.wasPressedThisFrame) Close();
        }

        /// <summary>The Key enum lists the top row as 1..9, 0 (not 0..9), so 0 needs its own case.</summary>
        public static Key DigitKey(int digit) => digit == 0 ? Key.Digit0 : (Key)((int)Key.Digit1 + digit - 1);

        public void Type(int digit)
        {
            if (terminal == null || terminal.Solved || typed.Length >= CodeLength) return;
            typed += digit.ToString();
            Click();
            Refresh();
        }

        private void Backspace()
        {
            if (typed.Length == 0) return;
            typed = typed.Substring(0, typed.Length - 1);
            Click();
            Refresh();
        }

        public void Submit()
        {
            if (terminal == null || typed.Length < CodeLength) return;
            string result = terminal.Submit(typed, out bool alarm);
            typed = "";
            feedback.text = terminal.Solved || alarm ? result : result + "\n\n" + terminal.Instruction;
            Refresh();
            if (alarm) StartCoroutine(CloseAfter(1.6f)); // the player must get away from the terminal
        }

        private IEnumerator CloseAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Close();
        }

        private void Refresh()
        {
            status.text = terminal.StatusText();
            var sb = new System.Text.StringBuilder("KOD  ");
            for (int i = 0; i < CodeLength; i++) sb.Append(i < typed.Length ? typed[i] : '_').Append(' ');
            entry.text = sb.ToString();
        }

        private void Click()
        {
            if (clickSource != null) clickSource.Play();
        }

        private void SetVisible(bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }
    }
}
