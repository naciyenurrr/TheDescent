using System.Collections;
using System.Collections.Generic;
using TheDescent.Dialogue;
using TheDescent.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// Draws the conversation the DialogueManager is playing.
    /// - Text appears letter by letter (typewriter); pressing Continue once shows it all.
    /// - Choices are buttons (mouse) and also keys 1-4.
    /// - Unavailable choices (missing clue) are greyed out. Their text is not shown: it would give the clue away.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text speakerLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private TMP_Text continueHint;
        [SerializeField] private List<Button> choiceButtons = new List<Button>();
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private float charactersPerSecond = 55f;

        private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR"); // i -> İ, ı -> I
        private DialogueManager manager;
        private readonly List<DialogueChoice> shownChoices = new List<DialogueChoice>();
        private Coroutine typing;
        private bool lineComplete;
        private bool hasChoices;
        private float shownAt;

        public void Configure(CanvasGroup group, TMP_Text speaker, TMP_Text body, TMP_Text hint, List<Button> buttons, PlayerInputReader reader)
        {
            panel = group; speakerLabel = speaker; bodyLabel = body; continueHint = hint; choiceButtons = buttons; input = reader;
        }

        private void Start()
        {
            manager = DialogueManager.Instance;
            manager.NodeShown += OnNodeShown;
            manager.DialogueEnded += OnEnded;
            input.DialogueContinuePressed += OnContinue;
            input.DialogueChoicePressed += OnChoiceKey;
            Hide();
        }

        private void OnDestroy()
        {
            if (manager != null)
            {
                manager.NodeShown -= OnNodeShown;
                manager.DialogueEnded -= OnEnded;
            }
            if (input != null)
            {
                input.DialogueContinuePressed -= OnContinue;
                input.DialogueChoicePressed -= OnChoiceKey;
            }
        }

        private void OnNodeShown(string speaker, DialogueNode node, List<(DialogueChoice choice, bool available)> choices)
        {
            panel.alpha = 1f;
            panel.blocksRaycasts = true;
            panel.interactable = true;
            speakerLabel.text = speaker.ToUpper(Turkish);
            shownAt = Time.unscaledTime;

            shownChoices.Clear();
            hasChoices = choices.Count > 0;
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                Button b = choiceButtons[i];
                b.gameObject.SetActive(false);
                b.onClick.RemoveAllListeners();
            }

            currentChoices = choices;
            if (typing != null) StopCoroutine(typing);
            typing = StartCoroutine(TypeLine(node.text, choices));
        }

        private IEnumerator TypeLine(string text, List<(DialogueChoice choice, bool available)> choices)
        {
            lineComplete = false;
            continueHint.text = string.Empty;
            bodyLabel.text = text;
            bodyLabel.maxVisibleCharacters = 0;
            bodyLabel.ForceMeshUpdate();
            int total = bodyLabel.textInfo.characterCount;
            float shown = 0f;
            while (bodyLabel.maxVisibleCharacters < total)
            {
                shown += charactersPerSecond * Time.unscaledDeltaTime;
                bodyLabel.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                yield return null;
            }
            FinishLine(choices);
        }

        /// <summary>Choices of the line currently on screen (needed when the player skips the typewriter).</summary>
        private List<(DialogueChoice choice, bool available)> currentChoices = new List<(DialogueChoice, bool)>();

        private void FinishLine(List<(DialogueChoice choice, bool available)> choices)
        {
            if (typing != null) { StopCoroutine(typing); typing = null; }
            bodyLabel.maxVisibleCharacters = 99999;
            lineComplete = true;

            if (!hasChoices)
            {
                continueHint.text = "<color=#E0A33A>[E]</color> devam";
                return;
            }

            continueHint.text = string.Empty;
            for (int i = 0; i < choices.Count && i < choiceButtons.Count; i++)
            {
                (DialogueChoice choice, bool available) = choices[i];
                Button b = choiceButtons[i];
                b.gameObject.SetActive(true);
                b.interactable = available;
                TMP_Text label = b.GetComponentInChildren<TMP_Text>();
                label.text = available
                    ? $"<color=#E0A33A>{i + 1}.</color>  {choice.text}"
                    : $"<color=#5A6068>{i + 1}.  ???  (bunu söylemek için bir ipucu eksik)</color>";
                shownChoices.Add(choice);
                DialogueChoice captured = choice;
                b.onClick.AddListener(() => Pick(captured));
            }
        }

        private void OnContinue()
        {
            if (!manager.IsRunning) return;
            if (Time.unscaledTime - shownAt < 0.15f) return; // ignore the same key press that opened the dialogue
            if (!lineComplete)
            {
                FinishLine(currentChoices);
                return;
            }
            if (!hasChoices) manager.Continue();
        }

        private void OnChoiceKey(int index)
        {
            if (!manager.IsRunning || !lineComplete || !hasChoices) return;
            if (index < 0 || index >= shownChoices.Count) return;
            if (!choiceButtons[index].interactable) return;
            Pick(shownChoices[index]);
        }

        private void Pick(DialogueChoice choice) => manager.Choose(choice);

        private void OnEnded() => Hide();

        private void Hide()
        {
            panel.alpha = 0f;
            panel.blocksRaycasts = false;
            panel.interactable = false;
        }
    }
}
