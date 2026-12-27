using TheDescent.AI;
using TheDescent.Audio;
using UnityEngine;

namespace TheDescent.Player
{
    /// <summary>
    /// Turns the player's movement into noise that guards can hear:
    /// every footstep and every landing emits a noise whose radius depends on how the player moves.
    /// Crouching also makes the footsteps themselves quieter, so what the player hears matches
    /// what the guards hear.
    /// </summary>
    public class PlayerNoise : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private FootstepAudio footsteps;

        [Header("Noise radius (metres)")]
        [SerializeField] private float crouchStep = 1.6f;
        [SerializeField] private float walkStep = 5f;
        [SerializeField] private float runStep = 12f;
        [SerializeField] private float landing = 10f;

        [Header("Footstep volume")]
        [SerializeField] private float crouchVolume = 0.35f;
        [SerializeField] private float runVolume = 1.4f;

        /// <summary>Radius of the noise the player is making right now (for the HUD).</summary>
        public float CurrentStepRadius => player.IsCrouching ? crouchStep : player.IsRunning ? runStep : walkStep;

        public void Configure(PlayerController controller, FootstepAudio steps) { player = controller; footsteps = steps; }

        private void OnEnable()
        {
            if (footsteps != null) footsteps.Stepped += OnStep;
            if (player != null) player.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (footsteps != null) footsteps.Stepped -= OnStep;
            if (player != null) player.Landed -= OnLanded;
        }

        private void Update()
        {
            // Volume follows posture every frame (cheap: one float).
            footsteps.VolumeScale = player.IsCrouching ? crouchVolume : player.IsRunning ? runVolume : 1f;
            footsteps.PitchScale = player.IsCrouching ? 0.78f : player.IsRunning ? 1.12f : 1f;
        }

        private void OnStep() => NoiseSystem.Emit(transform.position, CurrentStepRadius, NoiseKind.Footstep);

        private void OnLanded(float impactSpeed)
        {
            float strength = Mathf.InverseLerp(4f, 12f, impactSpeed);
            footsteps.PlayStep(1.2f + strength, 0.75f);
            NoiseSystem.Emit(transform.position, landing * (0.6f + 0.6f * strength), NoiseKind.Landing);
        }
    }
}
