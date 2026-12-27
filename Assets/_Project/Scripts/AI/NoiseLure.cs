using TheDescent.Interaction;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>A switch that makes a loudspeaker sound somewhere else. A guard who hunts by ear walks to the speaker, not to the player.</summary>
    public class NoiseLure : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Hoparlörü çal";
        [SerializeField] private string message;
        [SerializeField] private Transform speaker;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;
        [SerializeField] private float radius = 30f;
        [SerializeField] private float cooldown = 40f;

        private float readyAt;

        public Transform InteractionPoint => transform;
        public string Prompt => Time.time < readyAt ? $"Hoparlör ısınıyor… ({Mathf.CeilToInt(readyAt - Time.time)} sn)" : prompt;

        public void Configure(string promptText, string note, Transform at, AudioSource audio, AudioClip tone)
        {
            prompt = promptText; message = note; speaker = at; source = audio; clip = tone;
        }

        public bool CanInteract(PlayerInteractor interactor) => Time.time >= readyAt;

        public void Interact(PlayerInteractor interactor)
        {
            readyAt = Time.time + cooldown;
            source.PlayOneShot(clip);
            NoiseSystem.Emit(speaker.position, radius, NoiseKind.Object);
            HUDController.Notify(message);
        }
    }
}
