using System.Collections;
using TheDescent.Core;
using TheDescent.Interaction;
using TheDescent.Inventory;
using TMPro;
using UnityEngine;

namespace TheDescent.UI
{
    /// <summary>
    /// The in-game HUD: floor title, current objective, interaction prompt and short notifications.
    /// Fully event-driven: it only updates text when something actually changes.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [SerializeField] private CanvasGroup root;
        [SerializeField] private TMP_Text floorLabel;
        [SerializeField] private TMP_Text objectiveLabel;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private CanvasGroup promptGroup;
        [SerializeField] private TMP_Text notificationLabel;
        [SerializeField] private CanvasGroup notificationGroup;
        [SerializeField] private TMP_Text floorTitleCard;
        [SerializeField] private CanvasGroup floorTitleGroup;
        [SerializeField] private PlayerInteractor interactor;

        [SerializeField] private float notificationSeconds = 3.5f;

        private static readonly System.Globalization.CultureInfo TurkishCulture = new System.Globalization.CultureInfo("tr-TR");
        private Coroutine notificationRoutine;
        private string lastPrompt;
        private float nextPromptRefresh;
        private Coroutine titleRoutine;

        public void Configure(CanvasGroup rootGroup, TMP_Text floor, TMP_Text objective, TMP_Text prompt, CanvasGroup promptG,
            TMP_Text note, CanvasGroup noteG, TMP_Text titleCard, CanvasGroup titleG, PlayerInteractor playerInteractor)
        {
            root = rootGroup; floorLabel = floor; objectiveLabel = objective; promptLabel = prompt; promptGroup = promptG;
            notificationLabel = note; notificationGroup = noteG; floorTitleCard = titleCard; floorTitleGroup = titleG;
            interactor = playerInteractor;
        }

        /// <summary>Show a short message from anywhere (e.g. "Elevator locked").</summary>
        public static void Notify(string message)
        {
            if (Instance != null) Instance.ShowNotification(message);
            else Debug.Log(message);
        }

        private void Awake()
        {
            Instance = this;
            promptGroup.alpha = 0f;
            notificationGroup.alpha = 0f;
            floorTitleGroup.alpha = 0f;
        }

        private void Start()
        {
            // Subscribe in Start: all managers have finished Awake by now.
            interactor.FocusChanged += OnFocusChanged;
            ObjectiveManager.Instance.ObjectiveChanged += OnObjectiveChanged;
            FloorManager.Instance.FloorChanged += OnFloorChanged;
            InventoryManager.Instance.ClueAdded += OnClueAdded;
            GameStateManager.Instance.StateChanged += OnStateChanged;

            OnObjectiveChanged(ObjectiveManager.Instance.CurrentObjective);
            if (FloorManager.Instance.Current != null) OnFloorChanged(FloorManager.Instance.Current);
        }

        private void OnDestroy()
        {
            if (interactor != null) interactor.FocusChanged -= OnFocusChanged;
            if (ObjectiveManager.Instance != null) ObjectiveManager.Instance.ObjectiveChanged -= OnObjectiveChanged;
            if (FloorManager.Instance != null) FloorManager.Instance.FloorChanged -= OnFloorChanged;
            if (InventoryManager.Instance != null) InventoryManager.Instance.ClueAdded -= OnClueAdded;
            if (GameStateManager.Instance != null) GameStateManager.Instance.StateChanged -= OnStateChanged;
        }

        private void OnFocusChanged(IInteractable target)
        {
            if (target == null)
            {
                promptGroup.alpha = 0f;
                return;
            }
            lastPrompt = target.Prompt;
            promptLabel.text = $"<color=#E0A33A>[E]</color>  {lastPrompt}";
            promptGroup.alpha = 1f;
        }

        private void LateUpdate()
        {
            // Prompt text can change while focused (e.g. a lock expires), so refresh while visible.
            // Checked 4x per second and only rebuilt when the text really changed (no per-frame garbage).
            if (promptGroup.alpha <= 0f || interactor.Focused == null || Time.unscaledTime < nextPromptRefresh) return;
            nextPromptRefresh = Time.unscaledTime + 0.25f;
            string p = interactor.Focused.Prompt;
            if (p == lastPrompt) return;
            lastPrompt = p;
            promptLabel.text = $"<color=#E0A33A>[E]</color>  {p}";
        }

        private void OnObjectiveChanged(string text)
        {
            objectiveLabel.text = string.IsNullOrEmpty(text) ? string.Empty : $"<size=70%><color=#8A9099>HEDEF</color>   <color=#E0A33A>[H]</color><color=#8A9099> ipucu</color></size>\n{text}";
        }

        private void OnFloorChanged(FloorEntry floor)
        {
            floorLabel.text = $"KAT {floor.data.floorNumber}  <color=#8A9099>·</color>  {floor.data.displayName.ToUpper(TurkishCulture)}";
            if (titleRoutine != null) StopCoroutine(titleRoutine);
            floorTitleCard.text = $"<size=55%><color=#8A9099>KAT {floor.data.floorNumber}</color></size>\n{floor.data.displayName}\n<size=40%><color=#8A9099>{floor.data.subtitle}</color></size>";
            titleRoutine = StartCoroutine(FadeTitle());
        }

        private void OnClueAdded(ClueData clue)
        {
            string head = clue.secret ? "<color=#C58AE0>Gizli kayıt</color>" : "Yeni ipucu";
            string link = DeductionManager.Instance != null && DeductionManager.Instance.HasOpenLink(clue)
                ? "\n<size=80%><color=#7CC6E0>Bunu bildiğin başka bir şeyle bağlayabilirsin.</color></size>" : "";
            ShowNotification($"{head}: <color=#E0A33A>{clue.title}</color>   <size=80%><color=#8A9099>[Tab] Defter</color></size>{link}");
        }

        private void OnStateChanged(GameState previous, GameState current)
        {
            // Hide the HUD while menus or dialogue cover the screen.
            // The title screen hides it completely.
            root.alpha = current == GameState.Playing || current == GameState.Cutscene ? 1f : current == GameState.MainMenu ? 0f : 0.25f;
        }

        private void ShowNotification(string message)
        {
            if (notificationRoutine != null) StopCoroutine(notificationRoutine);
            notificationLabel.text = message;
            notificationRoutine = StartCoroutine(FadeGroup(notificationGroup, notificationSeconds));
        }

        private IEnumerator FadeTitle()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            yield return FadeGroup(floorTitleGroup, 3.5f);
        }

        private static IEnumerator FadeGroup(CanvasGroup group, float hold)
        {
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime * 4f) { group.alpha = t; yield return null; }
            group.alpha = 1f;
            yield return new WaitForSecondsRealtime(hold);
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime * 1.5f) { group.alpha = t; yield return null; }
            group.alpha = 0f;
        }
    }
}
