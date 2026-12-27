using UnityEngine;

namespace TheDescent.Audio
{
    /// <summary>
    /// Plays a footstep every <see cref="strideLength"/> metres walked on the ground.
    /// Distance-based (not timer-based), so steps stay in sync at any speed, for the player and NPCs.
    /// The AudioSource is 3D, so you hear NPCs walking from the right direction.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private float strideLength = 0.75f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.9f, 1.1f);
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        private AudioSource source;
        private Vector3 lastPosition;
        private float distance;
        private int lastClip = -1;

        public void Configure(AudioClip[] stepClips, float vol) { clips = stepClips; volume = vol; }

        /// <summary>Multiplier set by other components (e.g. 0.35 while crouching).</summary>
        public float VolumeScale { get; set; } = 1f;

        /// <summary>Lower while creeping (soft, dull), higher while running (hard heel).</summary>
        public float PitchScale { get; set; } = 1f;
        /// <summary>Raised on every footstep (the player's noise emitter listens to this).</summary>
        public event System.Action Stepped;

        /// <summary>Play one step sample immediately (landing, scuffs).</summary>
        public void PlayStep(float volumeMultiplier, float pitch)
        {
            AudioClip[] set = CurrentSet();
            if (set == null || set.Length == 0) return;
            source.pitch = pitch;
            source.PlayOneShot(set[Random.Range(0, set.Length)], volume * volumeMultiplier);
        }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            lastPosition = transform.position;
        }

        private void Update()
        {
            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            if (Mathf.Abs(delta.y) > 0.05f) return; // riding the elevator / falling: no steps
            delta.y = 0f;
            float d = delta.magnitude;
            if (d > 1f) return; // teleport
            distance += d;
            if (distance < strideLength) return;
            distance = 0f;
            AudioClip[] set = CurrentSet();
            if (set == null || set.Length == 0) return;

            int i = Random.Range(0, set.Length);
            if (i == lastClip) i = (i + 1) % set.Length; // avoid the same sample twice
            lastClip = i;
            source.pitch = Random.Range(pitchRange.x, pitchRange.y) * PitchScale;
            source.PlayOneShot(set[i], volume * VolumeScale);
            Stepped?.Invoke();
        }

        /// <summary>Metal, tile, soil and cloth floors have their own samples; concrete uses the walker's.</summary>
        private AudioClip[] CurrentSet() =>
            SurfaceAudio.Instance != null ? SurfaceAudio.Instance.StepsAt(transform.position) ?? clips : clips;
    }
}
