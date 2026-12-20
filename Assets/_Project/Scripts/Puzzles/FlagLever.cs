using TheDescent.Core;
using TheDescent.Interaction;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>A one-way lever: pulling it sets a progression flag (and stays pulled after a load).</summary>
    public class FlagLever : MonoBehaviour, IInteractable
    {
        [SerializeField] private string flag;
        [SerializeField] private string prompt = "Kolu çek";
        [SerializeField] private string donePrompt = "Kol çekili";
        [SerializeField] private string message;
        [SerializeField] private Transform handle;
        [SerializeField] private float pulledAngle = 70f;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;

        private bool Pulled => ProgressionManager.Instance != null && ProgressionManager.Instance.HasFlag(flag);
        public string Prompt => Pulled ? donePrompt : prompt;
        public Transform InteractionPoint => transform;

        public void Configure(string flagId, string promptText, string doneText, string notify, Transform handleTransform, AudioSource audio, AudioClip sound)
        {
            flag = flagId; prompt = promptText; donePrompt = doneText; message = notify; handle = handleTransform; source = audio; clip = sound;
        }

        private void Start()
        {
            ShowHandle();
            ProgressionManager.Instance.Restored += ShowHandle;
            ProgressionManager.Instance.FlagChanged += OnFlag;
        }

        private void OnFlag(string id) { if (id == flag) ShowHandle(); }

        private void OnDestroy()
        {
            if (ProgressionManager.Instance == null) return;
            ProgressionManager.Instance.Restored -= ShowHandle;
            ProgressionManager.Instance.FlagChanged -= OnFlag;
        }
        private void ShowHandle() { if (handle != null) handle.localRotation = Quaternion.Euler(0f, 0f, Pulled ? pulledAngle : 0f); }

        public bool CanInteract(PlayerInteractor interactor) => !Pulled;

        public void Interact(PlayerInteractor interactor)
        {
            if (Pulled) return;
            ProgressionManager.Instance.SetFlag(flag);
            if (source != null && clip != null) source.PlayOneShot(clip);
            if (!string.IsNullOrEmpty(message)) HUDController.Notify(message);
            ShowHandle();
        }
    }
}
