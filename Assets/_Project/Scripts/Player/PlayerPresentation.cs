using TheDescent.Animation;
using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.Player
{
    /// <summary>
    /// Connects gameplay state to the player's body language: crouch pose, a reach when
    /// interacting. Keeps PlayerController free of animation code.
    /// </summary>
    [DefaultExecutionOrder(-10)] // before the animator's LateUpdate
    public class PlayerPresentation : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private ProceduralHumanoidAnimator body;

        /// <summary>Set by the threat system while a guard is chasing.</summary>
        public static bool Hunted { get; set; }

        public void Configure(PlayerController controller, PlayerInteractor playerInteractor, ProceduralHumanoidAnimator animator)
        {
            player = controller; interactor = playerInteractor; body = animator;
        }

        private void OnEnable() { if (interactor != null) interactor.Interacted += OnInteracted; }
        private void OnDisable() { if (interactor != null) interactor.Interacted -= OnInteracted; }

        private void OnInteracted(IInteractable _) => body.Reach();

        private void LateUpdate()
        {
            body.Crouch = player.CrouchBlend;
            // Note: the NPC "alert" arm pose reads as odd on the player, so Hunted only drives HUD/audio.
        }
    }
}
