using System;
using System.Collections.Generic;
using System.Text;
using TheDescent.AI;
using TheDescent.Core;
using TheDescent.Interaction;
using TheDescent.UI;
using UnityEngine;
using UnityEngine.Events;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// Floor 6 puzzle: put the cameras that watch the archive door into replay mode.
    /// The player types the 3-digit loop code written on each camera post.
    ///   • a code of a required camera → that camera loops (saved as a flag),
    ///   • the code of a camera that is not required (or broken) → ALARM,
    ///   • an unknown code → ALARM.
    /// An alarm locks the yard and wakes the Eye (<see cref="TheDescent.AI.WatchingEye.Alarm"/>).
    /// All required cameras looped → <see cref="solvedFlag"/>.
    /// </summary>
    public class CameraLoopTerminal : MonoBehaviour, IInteractable, IKeypadTerminal
    {
        [Serializable]
        public class CameraEntry
        {
            public string id;          // "K2"
            public string code;        // "952"
            public bool required;      // watches the archive door
            [TextArea] public string rejectReason; // shown when a non-required code is entered
        }

        [SerializeField] private List<CameraEntry> cameras = new List<CameraEntry>();
        [SerializeField] private string solvedFlag = "F6_LOOP_SET";
        [SerializeField] private string loopFlagPrefix = "F6_LOOP_";
        [SerializeField] private float alarmNoiseRadius = 45f;
        [SerializeField] private float lockoutSeconds = 8f;
        [SerializeField] private AudioSource alarmSource;
        [SerializeField] private UnityEvent onAlarm = new UnityEvent();

        private float lockedUntil;

        public UnityEvent OnAlarm => onAlarm;
        public string Prompt => Solved ? "Terminal: döngü aktif" : Time.time < lockedUntil ? "Terminal kilitli…" : "Terminali kullan";
        public Transform InteractionPoint => transform;
        public bool Solved => ProgressionManager.Instance.HasFlag(solvedFlag);
        public int AlarmCount { get; private set; }
        public IReadOnlyList<CameraEntry> Cameras => cameras;
        public int CodeLength => 3;
        public string Instruction => "Kamera direğindeki 3 haneli döngü kodunu gir.";

        public void Configure(List<CameraEntry> entries, string solved, AudioSource alarm)
        {
            cameras = entries; solvedFlag = solved; alarmSource = alarm;
        }

        public bool CanInteract(PlayerInteractor interactor) => Time.time >= lockedUntil;

        public void Interact(PlayerInteractor interactor)
        {
            KeypadUI.Instance.Open(this);
        }

        public bool IsLooped(CameraEntry c) => ProgressionManager.Instance.HasFlag(loopFlagPrefix + c.id);

        public int LoopedCount
        {
            get
            {
                int n = 0;
                foreach (CameraEntry c in cameras) if (c.required && IsLooped(c)) n++;
                return n;
            }
        }

        public int RequiredCount
        {
            get
            {
                int n = 0;
                foreach (CameraEntry c in cameras) if (c.required) n++;
                return n;
            }
        }

        /// <summary>Status lines for the terminal screen.</summary>
        public string StatusText()
        {
            var sb = new StringBuilder();
            sb.Append("DÖNGÜ MODU — ARŞİV KAPISI\n");
            sb.Append($"Döngüdeki kamera: {LoopedCount}/{RequiredCount}\n\n");
            foreach (CameraEntry c in cameras)
            {
                if (IsLooped(c)) sb.Append($"<color=#6FD49A>{c.id}  » TEKRAR</color>\n");
                else sb.Append($"<color=#C24A3A>{c.id}  ● CANLI</color>\n");
            }
            return sb.ToString();
        }

        /// <summary>Returns the feedback line. Sets <paramref name="alarm"/> when the entry raised the alarm.</summary>
        public string Submit(string code, out bool alarm)
        {
            alarm = false;
            if (Solved) return "Döngü zaten aktif.";
            foreach (CameraEntry c in cameras)
            {
                if (c.code != code) continue;
                if (!c.required)
                {
                    RaiseAlarm();
                    alarm = true;
                    return $"{c.id}: {c.rejectReason}\n<color=#E0735A>ALARM.</color>";
                }
                if (IsLooped(c)) return $"{c.id} zaten döngüde.";
                ProgressionManager.Instance.SetFlag(loopFlagPrefix + c.id);
                if (LoopedCount >= RequiredCount)
                {
                    ProgressionManager.Instance.SetFlag(solvedFlag);
                    return $"{c.id} döngüye alındı.\n<color=#6FD49A>ARŞİV KAPISI KAYIT DIŞI. Kilit açıldı.</color>";
                }
                return $"{c.id} döngüye alındı. ({LoopedCount}/{RequiredCount})";
            }
            RaiseAlarm();
            alarm = true;
            return "GEÇERSİZ KOD.\n<color=#E0735A>ALARM.</color>";
        }

        private void RaiseAlarm()
        {
            AlarmCount++;
            lockedUntil = Time.time + lockoutSeconds;
            if (alarmSource != null) alarmSource.Play();
            NoiseSystem.Emit(transform.position, alarmNoiseRadius, NoiseKind.Alarm);
            onAlarm.Invoke();
            HUDController.Notify("ALARM! Terminal kilitlendi. Avlu kapısı indi, Göz uyandı.");
        }
    }
}
