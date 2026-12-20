using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>A hand wheel on the Floor 1 manifold: toggles its line open/closed.</summary>
    public class ShutdownValve : MonoBehaviour, IInteractable
    {
        [SerializeField] private string label = "A";
        [SerializeField] private Transform wheel;
        [SerializeField] private Renderer indicator;
        [SerializeField] private Material openMat, closedMat;
        [SerializeField] private ShutdownSequence sequence;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;

        public bool IsOpen { get; private set; } = true;
        public string Label => label;
        public string Prompt => sequence != null && !sequence.CanTurnValves
            ? $"Vana {label}: {(IsOpen ? "AÇIK" : "KAPALI")}"
            : $"Vana {label} ({(IsOpen ? "açık" : "kapalı")}) — {(IsOpen ? "kapat" : "aç")}";
        public Transform InteractionPoint => transform;

        public void Configure(string l, Transform w, Renderer ind, Material open, Material closed, ShutdownSequence seq, AudioSource audio, AudioClip sound)
        {
            label = l; wheel = w; indicator = ind; openMat = open; closedMat = closed; sequence = seq; source = audio; clip = sound;
        }

        public bool CanInteract(PlayerInteractor interactor) => sequence == null || sequence.CanTurnValves;

        public void Interact(PlayerInteractor interactor)
        {
            SetOpen(!IsOpen, true);
            if (sequence != null) sequence.OnValveTurned();
        }

        public void SetOpen(bool open, bool sound)
        {
            IsOpen = open;
            if (wheel != null) wheel.localRotation = Quaternion.Euler(0f, 0f, open ? 0f : 90f);
            if (indicator != null) indicator.sharedMaterial = open ? openMat : closedMat;
            if (sound && source != null && clip != null) source.PlayOneShot(clip);
        }
    }
}
