using System.Collections;
using TheDescent.AI;
using TheDescent.Core;
using TheDescent.Interaction;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// Optional puzzle: a number lock whose code is never written anywhere. A riddle on the lock says which facts the
    /// number is made of, and the player has to join them. A wrong number makes noise the guards can hear; three wrong
    /// numbers jam the lock for a while. It never blocks the way down.
    /// </summary>
    public class CodeLock : MonoBehaviour, IInteractable, IKeypadTerminal
    {
        [SerializeField] private string prompt = "Kilidi incele";
        [TextArea] [SerializeField] private string riddle;
        [SerializeField] private string answer;
        [SerializeField] private string solvedFlag;
        [SerializeField] private OpenableContainer container;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip wrongClip, rightClip;
        [SerializeField] private float noiseRadius = 7f;
        [SerializeField] private float jamSeconds = 20f;

        private int wrong;
        private float jammedUntil;

        public string Answer => answer;
        public bool Solved => ProgressionManager.Instance != null && ProgressionManager.Instance.HasFlag(solvedFlag);
        public int CodeLength => Solved ? 0 : answer.Length;
        public string Instruction => Solved ? "" : riddle;
        public Transform InteractionPoint => transform;
        public string Prompt => Solved ? (container != null ? container.Prompt : "Kilit açık")
                              : Time.time < jammedUntil ? $"Kilit sıkıştı… ({Mathf.CeilToInt(jammedUntil - Time.time)} sn)" : prompt;

        public void Configure(string promptText, string riddleText, string code, string flag, OpenableContainer opens,
                              AudioSource audio, AudioClip wrongSound, AudioClip rightSound)
        {
            prompt = promptText; riddle = riddleText; answer = code; solvedFlag = flag; container = opens;
            source = audio; wrongClip = wrongSound; rightClip = rightSound;
        }

        public bool CanInteract(PlayerInteractor interactor) =>
            Solved ? container != null && container.CanInteract(interactor) : Time.time >= jammedUntil;

        public void Interact(PlayerInteractor interactor)
        {
            if (Solved) { if (container != null) container.Interact(interactor); }
            else KeypadUI.Instance.Open(this);
        }

        public string StatusText() => Solved ? "<color=#7CE08A>AÇIK</color>"
            : $"SAYI KİLİDİ\n\n{answer.Length} hane\n\nHatalı deneme: <b>{wrong}</b>/3\n\n<size=80%>Her hata ses çıkarır.</size>";

        public string Submit(string code, out bool alarm)
        {
            alarm = false;
            if (Solved) return "";
            if (code == answer)
            {
                if (source != null) source.PlayOneShot(rightClip);
                ProgressionManager.Instance.SetFlag(solvedFlag);
                StartCoroutine(OpenAfterKeypad());
                return "<color=#7CE08A>Kilit açıldı.</color>";
            }
            wrong++;
            if (source != null) source.PlayOneShot(wrongClip, 0.6f);
            NoiseSystem.Emit(transform.position, noiseRadius, NoiseKind.Object);
            if (wrong < 3) return "<color=#E8705A>Yanlış.</color> Kilit yüksek sesle geri attı.";
            wrong = 0;
            jammedUntil = Time.time + jamSeconds;
            alarm = true;
            return "<color=#E8705A>Mekanizma sıkıştı.</color> Biraz beklemen gerek.";
        }

        private IEnumerator OpenAfterKeypad()
        {
            yield return new WaitForSecondsRealtime(0.9f);
            KeypadUI.Instance.Close();
            if (container != null && !container.IsOpen) container.Interact(null);
        }
    }
}
