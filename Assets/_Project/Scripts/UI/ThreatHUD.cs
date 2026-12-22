using TheDescent.AI;
using TheDescent.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// Stealth feedback at the top of the screen: a detection bar (highest guard suspicion) with
    /// a one-word state, and a small posture/noise indicator so the player understands why
    /// crouching matters. Text only changes when the state changes (no per-frame string garbage).
    /// </summary>
    public class ThreatHUD : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text posture;

        private static readonly Color Calm = new Color(0.85f, 0.8f, 0.55f);
        private static readonly Color Alarm = new Color(0.9f, 0.25f, 0.18f);
        private int lastLabel = -1;
        private int lastPosture = -1;

        public void Configure(CanvasGroup g, Image bar, TMP_Text state, TMP_Text postureLabel)
        {
            group = g; fill = bar; label = state; posture = postureLabel;
        }

        private void LateUpdate()
        {
            CaptureManager cm = CaptureManager.Instance;
            float threat = cm != null ? cm.Threat : 0f;
            bool hunted = cm != null && cm.Hunted;
            bool anyGuards = GuardAI.All.Count > 0;

            float targetAlpha = anyGuards && (threat > 0.02f || hunted) ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.deltaTime * 3f);
            fill.fillAmount = hunted ? 1f : threat;
            fill.color = Color.Lerp(Calm, Alarm, hunted ? 1f : threat);

            string hint = Hint();
            int l = hunted ? 2 : threat > 0.35f ? hint != null ? 3 : 1 : 0;
            if (l != lastLabel)
            {
                lastLabel = l;
                label.text = l == 2 ? "FARK EDİLDİN — KAÇ" : l == 1 ? "ŞÜPHE" : l == 3 ? "YAKLAŞIYOR" : "";
            }

            PlayerController p = PlayerController.Instance;
            int pst = p == null || !anyGuards ? 0 : hint != null ? 4 : p.IsCrouching ? 1 : p.IsRunning ? 3 : 2;
            if (pst != lastPosture)
            {
                lastPosture = pst;
                posture.text = pst == 1 ? "eğiliyorsun · sessiz" : pst == 2 ? "yürüyorsun · [C] eğil" : pst == 3 ? "<color=#E0735A>koşuyorsun · çok gürültülü</color>" : pst == 4 ? hint : "";
            }
        }

        /// <summary>Advice from an enemy that crouching does not help against (the Shadow), otherwise null.</summary>
        private static string Hint()
        {
            for (int i = 0; i < GuardAI.All.Count; i++)
                if (GuardAI.All[i].HudHint != null) return GuardAI.All[i].HudHint;
            return null;
        }
    }
}
