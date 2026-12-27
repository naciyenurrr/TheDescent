using System;
using System.Collections;
using TheDescent.Core;
using TheDescent.Player;
using TMPro;
using UnityEngine;

namespace TheDescent.UI
{
    /// <summary>
    /// Onboarding for new players, in three parts:
    /// 1) An intro card at the very start: the goal of the floor and all controls (closes with E / Space).
    /// 2) Step-by-step tips in the corner that complete when the player actually does the thing
    ///    (look around, walk, read the paper, open the journal, try the hint key).
    /// 3) The hint key (H): shows where to go / what to do for the current objective.
    /// </summary>
    public class TutorialGuide : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform player;

        [Header("Intro card")]
        [SerializeField] private CanvasGroup introGroup;

        [Header("Step tips")]
        [SerializeField] private CanvasGroup tipGroup;
        [SerializeField] private TMP_Text tipLabel;

        [Header("Hint (H)")]
        [SerializeField] private CanvasGroup hintGroup;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private float hintSeconds = 12f;

        [Tooltip("Flag set when the player reads the first document (completes the 'interact' tip).")]
        [SerializeField] private string firstInteractFlag = "F7_READ_FORM";

        private class Tip
        {
            public string text;
            public Func<bool> done;
        }

        private Tip[] tips;
        private int tipIndex;
        private float lookAmount;
        private float walked;
        private Vector3 lastPlayerPos;
        private bool journalOpened;
        private bool hintUsed;
        private float tipShownAt;
        private bool introOpen;
        private float introOpenedAt;
        private bool tipActive;
        private Coroutine hintRoutine;

        public void Configure(PlayerInputReader reader, Transform playerTransform, CanvasGroup intro,
            CanvasGroup tipG, TMP_Text tipText, CanvasGroup hintG, TMP_Text hintText)
        {
            input = reader; player = playerTransform; introGroup = intro;
            tipGroup = tipG; tipLabel = tipText; hintGroup = hintG; hintLabel = hintText;
        }

        private void Awake()
        {
            const string key = "<color=#E0A33A>";
            const string end = "</color>";
            tips = new[]
            {
                new Tip { text = $"{key}Fareyi{end} oynatarak etrafına bak.", done = () => lookAmount > 120f },
                new Tip { text = $"{key}W A S D{end} ile yürü. Koşmak için {key}Shift{end} tuşunu basılı tut.", done = () => walked > 3f },
                new Tip { text = $"Masadaki beyaz kâğıda yaklaş. Ekranın altında {key}[E]{end} yazısı çıkınca {key}E{end} tuşuna bas.",
                          done = () => ProgressionManager.Instance.HasFlag(firstInteractFlag) },
                new Tip { text = $"Bulduğun her şey deftere yazılır. Defteri {key}Tab{end} ile aç, tekrar {key}Tab{end} ile kapat.", done = () => journalOpened },
                new Tip { text = $"Nereye gideceğini bilmiyorsan {key}H{end} tuşuna bas: hedefin için ipucu gösterir.",
                          done = () => hintUsed || Time.unscaledTime - tipShownAt > 15f },
            };
            SetGroup(introGroup, false);
            SetGroup(tipGroup, false);
            SetGroup(hintGroup, false);
        }

        private void Start()
        {
            input.JournalPressed += OnJournal;
            input.HintPressed += OnHint;
            input.DialogueContinuePressed += OnContinue;
            lastPlayerPos = player.position;
        }

        /// <summary>New game: show the intro card, then the step tips.</summary>
        public void Begin() => StartCoroutine(OpenIntroNextFrame());

        /// <summary>Continuing a save: the player has seen the tutorial already.</summary>
        public void Skip()
        {
            introOpen = false;
            tipActive = false;
            tipIndex = tips.Length;
            SetGroup(introGroup, false);
            SetGroup(tipGroup, false);
        }

        private void OnDestroy()
        {
            if (input == null) return;
            input.JournalPressed -= OnJournal;
            input.HintPressed -= OnHint;
            input.DialogueContinuePressed -= OnContinue;
        }

        private IEnumerator OpenIntroNextFrame()
        {
            yield return null; // let every manager finish Start first
            if (PerformanceMonitor.BenchmarkMode) yield break; // measuring: no intro card
            introOpen = true;
            introOpenedAt = Time.unscaledTime;
            SetGroup(introGroup, true);
            GameStateManager.Instance.SetState(GameState.Dialogue); // freezes the player, frees the cursor
        }

        private void OnContinue()
        {
            // Ignore presses in the first moment (e.g. the click that focused the window).
            if (!introOpen || Time.unscaledTime - introOpenedAt < 0.6f) return;
            introOpen = false;
            SetGroup(introGroup, false);
            GameStateManager.Instance.SetState(GameState.Playing);
            if (SaveManager.Instance != null) SaveManager.Instance.MarkTutorialDone();
            tipIndex = 0;
            ShowTip();
        }

        private void OnJournal() => journalOpened = true;

        // Hints open in steps: the first press only nudges, the next ones say more. A new objective starts over.
        private int hintLevel = -1;
        private string hintObjective;

        private void OnHint()
        {
            if (introOpen || !GameStateManager.Instance.IsPlaying) return;
            hintUsed = true;
            string objective = ObjectiveManager.Instance.CurrentObjective;
            var levels = ObjectiveManager.Instance.CurrentHints;
            bool visible = hintGroup.alpha > 0f;
            if (objective != hintObjective) { hintObjective = objective; hintLevel = -1; visible = false; }

            // Hidden: show the level reached so far. Visible: one step further, or close after the last one.
            if (visible && hintLevel >= levels.Count - 1) { HideHint(); return; }
            if (visible || hintLevel < 0) hintLevel++;
            hintLevel = Mathf.Clamp(hintLevel, 0, Mathf.Max(0, levels.Count - 1));

            string hint = levels.Count > 0 ? levels[hintLevel] : "Bu hedef için ipucu yok. Etrafı incele ve insanlarla konuş.";
            string more = hintLevel < levels.Count - 1 ? "<color=#E0A33A>[H]</color> daha açık ipucu" : "<color=#E0A33A>[H]</color> kapat";
            string name = hintLevel == 0 ? "İPUCU" : hintLevel == 1 ? "YOL TARİFİ" : "ÇÖZÜM";
            hintLabel.text = $"<size=75%><color=#E0A33A>{name}</color>  <color=#8A9099>{Mathf.Min(hintLevel + 1, Mathf.Max(1, levels.Count))}/{Mathf.Max(1, levels.Count)}   {objective}</color></size>\n{hint}\n<size=70%><color=#8A9099>{more}</color></size>";
            if (hintRoutine != null) StopCoroutine(hintRoutine);
            hintRoutine = StartCoroutine(ShowHintFor(hintSeconds + 3f * hintLevel));
        }

        private IEnumerator ShowHintFor(float seconds)
        {
            SetGroup(hintGroup, true);
            yield return new WaitForSecondsRealtime(seconds);
            HideHint();
        }

        private void HideHint()
        {
            if (hintRoutine != null) StopCoroutine(hintRoutine);
            hintRoutine = null;
            SetGroup(hintGroup, false);
        }

        private void Update()
        {
            if (hintRoutine != null && !GameStateManager.Instance.IsPlaying) HideHint(); // never on top of the journal, a document or a menu
            if (introOpen || !tipActive || tipIndex >= tips.Length) return;

            bool playing = GameStateManager.Instance.IsPlaying;
            tipGroup.alpha = playing ? 1f : 0f; // hide tips behind dialogue, documents and menus
            if (!playing) return;

            lookAmount += input.Look.magnitude;
            Vector3 p = player.position;
            walked += new Vector2(p.x - lastPlayerPos.x, p.z - lastPlayerPos.z).magnitude;
            lastPlayerPos = p;

            if (tips[tipIndex].done())
            {
                tipIndex++;
                ShowTip();
            }
        }

        private void ShowTip()
        {
            // Skip steps the player already did on their own (e.g. read the paper before the tip came up).
            while (tipIndex < tips.Length && tipIndex > 0 && tips[tipIndex].done()) tipIndex++;
            if (tipIndex >= tips.Length)
            {
                tipActive = false;
                SetGroup(tipGroup, false);
                return;
            }
            tipActive = true;
            tipShownAt = Time.unscaledTime;
            tipLabel.text = $"<size=70%><color=#8A9099>REHBER  {tipIndex + 1}/{tips.Length}</color></size>\n{tips[tipIndex].text}";
            SetGroup(tipGroup, true);
        }

        private static void SetGroup(CanvasGroup g, bool visible)
        {
            g.alpha = visible ? 1f : 0f;
            g.blocksRaycasts = false;
            g.interactable = false;
        }
    }
}
