using System;
using System.Collections.Generic;
using System.Text;
using TheDescent.AI;
using TheDescent.Core;
using TheDescent.Interaction;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// Floor 2 puzzle: a multi-stage access code. Each stage asks for one piece the player learned on an
    /// earlier floor (camera loop code, breaker order, a date). A wrong entry sounds the alarm, radios every
    /// listed guard to the terminal and resets the sequence. All stages right → <see cref="solvedFlag"/>.
    /// </summary>
    public class AccessCodeTerminal : MonoBehaviour, IInteractable, IKeypadTerminal
    {
        [Serializable]
        public class Stage
        {
            public string label;       // "KAMERA"
            [TextArea] public string question;
            public string answer;      // "952"
        }

        [SerializeField] private List<Stage> stages = new List<Stage>();
        [SerializeField] private string solvedFlag = "F2_OFFICE_OPEN";
        [SerializeField] private GuardAI[] guards;
        [SerializeField] private float alarmNoiseRadius = 30f;
        [SerializeField] private float lockoutSeconds = 6f;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip alarmClip, okClip;

        private int stage;
        private float lockedUntil;

        public int AlarmCount { get; private set; }
        public int CurrentStage => stage;
        public bool Solved => ProgressionManager.Instance != null && ProgressionManager.Instance.HasFlag(solvedFlag);
        public int CodeLength => Solved ? 0 : stages[Mathf.Clamp(stage, 0, stages.Count - 1)].answer.Length;
        public string Instruction => Solved ? "" : stages[stage].question;
        public string Prompt => Solved ? "Ofis kapısı açık" : Time.time < lockedUntil ? "Terminal kilitli…" : "Erişim terminalini kullan";
        public Transform InteractionPoint => transform;

        public void Configure(List<Stage> s, string flag, GuardAI[] alertGuards, AudioSource audio, AudioClip alarm, AudioClip ok)
        {
            stages = s; solvedFlag = flag; guards = alertGuards; source = audio; alarmClip = alarm; okClip = ok;
        }

        public bool CanInteract(PlayerInteractor interactor) => !Solved && Time.time >= lockedUntil;

        public void Interact(PlayerInteractor interactor) => KeypadUI.Instance.Open(this);

        public string StatusText()
        {
            var sb = new StringBuilder("MÜDÜRLÜK — ÇOK AŞAMALI ERİŞİM\n\n");
            for (int i = 0; i < stages.Count; i++)
            {
                if (Solved || i < stage) sb.Append($"<color=#6FD49A>{i + 1}. {stages[i].label}  ✓</color>\n");
                else if (i == stage) sb.Append($"<color=#E8C170>{i + 1}. {stages[i].label}  ‹</color>\n");
                else sb.Append($"<color=#7A7F88>{i + 1}. {stages[i].label}</color>\n");
            }
            sb.Append("\n<size=80%>Hatalı giriş güvenliği uyarır.</size>");
            return sb.ToString();
        }

        public string Submit(string code, out bool alarm)
        {
            alarm = false;
            if (Solved) return "Erişim zaten verildi.";
            if (code == stages[stage].answer)
            {
                stage++;
                if (okClip != null && source != null) source.PlayOneShot(okClip);
                if (stage >= stages.Count)
                {
                    ProgressionManager.Instance.SetFlag(solvedFlag);
                    return "<color=#6FD49A>ERİŞİM ONAYLANDI. Ofis kapısı açılıyor.</color>";
                }
                return $"<color=#6FD49A>{stages[stage - 1].label} doğru.</color>";
            }
            stage = 0;
            alarm = true;
            AlarmCount++;
            lockedUntil = Time.time + lockoutSeconds;
            if (alarmClip != null && source != null) source.PlayOneShot(alarmClip);
            NoiseSystem.Emit(transform.position, alarmNoiseRadius, NoiseKind.Alarm);
            if (guards != null) foreach (GuardAI g in guards) if (g != null && g.isActiveAndEnabled) g.ReceiveAlert(transform.position);
            HUDController.Notify("ALARM! Kod sıfırlandı. Arşivci sesi duydu, terminale geliyor — uzaklaş.");
            return "HATALI KOD.\n<color=#E0735A>ALARM. Sıra baştan.</color>";
        }
    }
}
