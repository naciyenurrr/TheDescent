using TheDescent.Core;
using TheDescent.NPC;
using TheDescent.UI;
using UnityEngine;
using UnityEngine.Events;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// The consequence side of a floor guardian's question.
    /// The question itself is ordinary dialogue data; its answers raise story events:
    ///   correct answer -> sets the floor's unlock flag (done directly by the dialogue)
    ///   wrong answer   -> raises <see cref="wrongAnswerEvent"/>, handled here.
    ///
    /// Each wrong answer is a "strike": the guardian refuses to talk for a while and the
    /// alarm reaction (lights, sound) plays. Reaching <see cref="maxStrikes"/> ends the game.
    /// </summary>
    public class GuardianChallenge : MonoBehaviour
    {
        [SerializeField] private NPCDialogue guardian;
        [SerializeField] private string wrongAnswerEvent = "F7_WRONG_ANSWER";
        [SerializeField] private string solvedFlag = "F7_REGISTERED";
        [SerializeField] private int maxStrikes = 3;
        [SerializeField] private float lockoutSeconds = 12f;

        [TextArea(2, 4)]
        [SerializeField] private string gameOverText = "Kayıt Memuru üçüncü yanlış kaydı onaylamadı.\nIşıklar söndüğünde odada yalnız değildin.";

        [Header("Reactions")]
        [SerializeField] private UnityEvent onWrongAnswer = new UnityEvent();
        [SerializeField] private UnityEvent onSolved = new UnityEvent();

        public UnityEvent OnWrongAnswer => onWrongAnswer;
        public UnityEvent OnSolved => onSolved;
        public int Strikes => ProgressionManager.Instance.GetCounter(StrikeCounterId);
        private string StrikeCounterId => wrongAnswerEvent + "_STRIKES";

        public void Configure(NPCDialogue npc, string wrongEvent, string solved)
        {
            guardian = npc; wrongAnswerEvent = wrongEvent; solvedFlag = solved;
        }

        private void OnEnable()
        {
            StoryEvents.Raised += OnStoryEvent;
            ProgressionManager.Instance.FlagChanged += OnFlagChanged;
        }

        private void OnDisable()
        {
            StoryEvents.Raised -= OnStoryEvent;
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.FlagChanged -= OnFlagChanged;
        }

        private void OnStoryEvent(string id)
        {
            if (id != wrongAnswerEvent) return;
            int strikes = ProgressionManager.Instance.IncrementCounter(StrikeCounterId);
            onWrongAnswer.Invoke();

            if (strikes >= maxStrikes)
            {
                ScreenOverlayUI.Instance.ShowGameOver(gameOverText);
                return;
            }
            guardian.LockFor(lockoutSeconds);
            HUDController.Notify($"KAYIT REDDEDİLDİ ({strikes}/{maxStrikes}). Memur seni bir süre dinlemeyecek.");
        }

        private void OnFlagChanged(string flag)
        {
            if (flag == solvedFlag) onSolved.Invoke();
        }
    }
}
