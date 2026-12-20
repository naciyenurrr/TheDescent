using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>A numbered breaker on the Floor 1 panel. Pulling it reports to the <see cref="ShutdownSequence"/>.</summary>
    public class ShutdownBreaker : MonoBehaviour, IInteractable
    {
        [SerializeField] private int number = 1;
        [SerializeField] private Transform handle;
        [SerializeField] private ShutdownSequence sequence;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;

        public int Number => number;
        public bool IsDown { get; private set; }
        public string Prompt => IsDown ? $"Kesici {number}: indirildi" : $"Kesici {number}'i indir";
        public Transform InteractionPoint => transform;

        public void Configure(int n, Transform h, ShutdownSequence seq, AudioSource audio, AudioClip sound)
        {
            number = n; handle = h; sequence = seq; source = audio; clip = sound;
        }

        public bool CanInteract(PlayerInteractor interactor) => !IsDown && sequence != null && !sequence.Solved;

        public void Interact(PlayerInteractor interactor)
        {
            if (source != null && clip != null) source.PlayOneShot(clip);
            sequence.OnBreaker(this);
        }

        public void SetDown(bool down)
        {
            IsDown = down;
            if (handle != null) handle.localRotation = Quaternion.Euler(down ? 150f : 30f, 0f, 0f);
        }
    }
}
