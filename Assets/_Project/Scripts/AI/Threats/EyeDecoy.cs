using TheDescent.Interaction;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>A switch in the control room that flashes a signal lamp in the far corner of the yard. The Eye is deaf, but it has to look at a light.</summary>
    public class EyeDecoy : MonoBehaviour, IInteractable
    {
        [SerializeField] private WatchingEye eye;
        [SerializeField] private Light lamp;
        [SerializeField] private Transform spot;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;
        [SerializeField] private float seconds = 24f, cooldown = 45f;

        private float readyAt, flashUntil, brightness;

        public Transform InteractionPoint => transform;
        public string Prompt => Time.time < readyAt ? $"Lamba soğuyor… ({Mathf.CeilToInt(readyAt - Time.time)} sn)" : "Avludaki işaret lambasını yak";
        public bool CanInteract(PlayerInteractor interactor) => Time.time >= readyAt;

        public void Configure(WatchingEye watcher, Light signal, Transform lookAt, AudioSource audio, AudioClip click)
        {
            eye = watcher; lamp = signal; spot = lookAt; source = audio; clip = click;
        }

        private void Awake() { brightness = lamp.intensity; lamp.intensity = 0f; }

        public void Interact(PlayerInteractor interactor)
        {
            source.PlayOneShot(clip);
            if (!eye.LookAt(spot.position, seconds)) { HUDController.Notify("Göz şu an başka bir şeye bakmıyor."); return; }
            readyAt = Time.time + cooldown; flashUntil = Time.time + seconds;
            HUDController.Notify($"Avlunun kuzeydoğu köşesinde bir lamba çakıyor. Göz {seconds:0} saniye ona bakacak.");
        }

        private void Update() => lamp.intensity = Time.time < flashUntil && Mathf.Repeat(Time.time, 0.8f) < 0.45f ? brightness : 0f;
    }
}
