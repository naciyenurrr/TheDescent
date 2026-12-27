using TheDescent.Audio;
using TheDescent.Player;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Broken glass on the floor: every step on it carries much farther than a step on concrete.
    /// Crouching keeps it quiet, walking around it is free. The patches are visible, so it is a choice, not a trick.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class NoiseTrap : MonoBehaviour
    {
        [SerializeField] private float walkRadius = 10f;
        [SerializeField] private float crouchRadius = 2.5f;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] clips;

        private FootstepAudio walker;

        public void Configure(AudioSource audio, AudioClip[] crunches) { source = audio; clips = crunches; }

        private void OnTriggerEnter(Collider other)
        {
            if (walker != null || !other.CompareTag("Player")) return;
            walker = other.GetComponent<FootstepAudio>();
            if (walker != null) walker.Stepped += Crunch;
        }

        private void OnTriggerExit(Collider other) { if (other.CompareTag("Player")) Release(); }
        private void OnDisable() => Release();

        private void Release()
        {
            if (walker != null) walker.Stepped -= Crunch;
            walker = null;
        }

        private void Crunch()
        {
            bool quiet = PlayerController.Instance != null && PlayerController.Instance.IsCrouching;
            source.PlayOneShot(clips[Random.Range(0, clips.Length)], quiet ? 0.2f : 0.8f);
            NoiseSystem.Emit(walker.transform.position, quiet ? crouchRadius : walkRadius, NoiseKind.Object);
        }
    }
}
