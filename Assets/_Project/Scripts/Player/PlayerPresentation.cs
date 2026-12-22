using TheDescent.Animation;
using TheDescent.Interaction;
using UnityEngine;
using UnityEngine.Rendering;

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

        [Header("Tight spots")]
        [Tooltip("With a wall behind the player the camera ends up inside the head. Closer than this the body is hidden (its shadow stays).")]
        [SerializeField] private float hideDistance = 1.0f;
        [Tooltip("Shown again beyond this distance. Larger than Hide Distance so the body does not flicker at the limit.")]
        [SerializeField] private float showDistance = 1.2f;

        private Renderer[] renderers;
        private Transform cameraTarget, cam;
        private bool hidden;

        /// <summary>Set by the threat system while a guard is chasing.</summary>
        public static bool Hunted { get; set; }

        public void Configure(PlayerController controller, PlayerInteractor playerInteractor, ProceduralHumanoidAnimator animator)
        {
            player = controller; interactor = playerInteractor; body = animator;
        }

        private void Start()
        {
            renderers = body.GetComponentsInChildren<Renderer>();
            cameraTarget = transform.Find("CameraTarget");
            if (Camera.main != null) cam = Camera.main.transform;
        }

        private void HideBodyWhenCameraIsInside()
        {
            if (cam == null || cameraTarget == null) return;
            float limit = hidden ? showDistance : hideDistance;
            bool hide = (cam.position - cameraTarget.position).sqrMagnitude < limit * limit;
            if (hide == hidden) return;
            hidden = hide;
            foreach (Renderer r in renderers) r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        private void OnEnable() { if (interactor != null) interactor.Interacted += OnInteracted; }
        private void OnDisable() { if (interactor != null) interactor.Interacted -= OnInteracted; }

        private void OnInteracted(IInteractable _) => body.Reach();

        private void LateUpdate()
        {
            body.Crouch = player.CrouchBlend;
            HideBodyWhenCameraIsInside();
            // Note: the NPC "alert" arm pose reads as odd on the player, so Hunted only drives HUD/audio.
        }
    }
}
