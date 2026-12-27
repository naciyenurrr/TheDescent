using TheDescent.AI;
using TheDescent.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// Danger at the top of the screen: a bar for the strongest threat of this floor, what it is doing, and what helps
    /// against it. The enemies supply the words themselves (<see cref="CaptureManager.ThreatLabel"/>), because every
    /// floor is about something else. Text only changes when the words change.
    /// </summary>
    public class ThreatHUD : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text posture;

        private static readonly Color Calm = new Color(0.85f, 0.8f, 0.55f);
        private static readonly Color Alarm = new Color(0.9f, 0.25f, 0.18f);
        private string lastLabel, lastPosture;

        public void Configure(CanvasGroup g, Image bar, TMP_Text state, TMP_Text postureLabel)
        {
            group = g; fill = bar; label = state; posture = postureLabel;
        }

        private void LateUpdate()
        {
            CaptureManager cm = CaptureManager.Instance;
            if (cm == null) return;
            bool visible = cm.Threat > 0.02f || cm.Hunted;
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.deltaTime * 3f);
            if (!visible) return; // fades out with its last words
            fill.fillAmount = cm.ThreatFill;
            fill.color = Color.Lerp(Calm, Alarm, cm.Hunted ? 1f : cm.Threat);
            Show(label, cm.ThreatLabel, ref lastLabel);
            Show(posture, cm.ThreatHint ?? Posture(PlayerController.Instance), ref lastPosture);
        }

        private static void Show(TMP_Text target, string text, ref string last)
        {
            if (text == last) return;
            last = text;
            target.text = text;
        }

        /// <summary>For enemies with ears and eyes: how loud the player is right now.</summary>
        private static string Posture(PlayerController p) =>
            p == null ? "" : p.IsCrouching ? "eğiliyorsun · sessiz" : p.IsRunning ? "<color=#E0735A>koşuyorsun · çok gürültülü</color>" : "yürüyorsun · [C] eğil";
    }
}
