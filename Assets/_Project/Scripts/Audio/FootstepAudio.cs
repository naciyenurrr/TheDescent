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
            if (clips == null || clips.Length == 0) return;

            int i = Random.Range(0, clips.Length);
            if (i == lastClip) i = (i + 1) % clips.Length; // avoid the same sample twice
            lastClip = i;
            source.pitch = Random.Range(pitchRange.x, pitchRange.y);
            source.PlayOneShot(clips[i], volume);
        }
    }
}
