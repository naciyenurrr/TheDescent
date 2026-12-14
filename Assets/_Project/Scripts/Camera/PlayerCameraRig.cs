using TheDescent.Core;
using TheDescent.Player;
using UnityEngine;

namespace TheDescent.CameraSystem
{
    /// <summary>
    /// Mouse look for the third-person camera.
    ///
    /// The Cinemachine camera follows a small invisible "CameraTarget" object at shoulder height.
    /// This script only rotates that target (yaw = left/right, pitch = up/down).
    /// Cinemachine's Third Person Follow then places the real camera behind it and pushes it
    /// forward whenever a wall is in the way, so the camera never clips through geometry.
    ///
    /// The target is NOT rotated by the player's body, so the camera stays steady
    /// while the character turns to walk in another direction.
    /// </summary>
    public class PlayerCameraRig : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [Tooltip("Child of the player at shoulder height that Cinemachine follows.")]
        [SerializeField] private Transform cameraTarget;

        [Header("Sensitivity")]
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private bool invertY;

        [Header("Pitch limits (degrees)")]
        [SerializeField] private float minPitch = -35f;
        [SerializeField] private float maxPitch = 60f;

        [Header("Crouch")]
        [Tooltip("How far the camera target drops when fully crouched.")]
        [SerializeField] private float crouchDrop = 0.55f;
        [SerializeField] private TheDescent.Player.PlayerController player;

        private float yaw;
        private float baseTargetHeight;
        private float pitch = 10f;

        public float Sensitivity { get => mouseSensitivity; set => mouseSensitivity = value; }
        public void Configure(PlayerInputReader reader, Transform target) { input = reader; cameraTarget = target; }

        private void Start()
        {
            yaw = transform.eulerAngles.y;
            baseTargetHeight = cameraTarget.localPosition.y;
            if (player == null) player = GetComponent<TheDescent.Player.PlayerController>();
        }

        // LateUpdate: runs after the player has moved this frame, so the camera never lags a frame behind.
        private void LateUpdate()
        {
            bool canLook = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying
                           || GameStateManager.Instance.State == GameState.Cutscene;
            if (canLook)
            {
                Vector2 look = input.Look;
                yaw += look.x * mouseSensitivity;
                pitch += (invertY ? look.y : -look.y) * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            // World-space rotation so the body's rotation does not drag the camera around.
            cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0f);

            // Lower the shoulder point while crouching (CrouchBlend is already smoothed).
            if (player != null)
            {
                Vector3 lp = cameraTarget.localPosition;
                lp.y = baseTargetHeight - crouchDrop * player.CrouchBlend;
                cameraTarget.localPosition = lp;
            }
        }

        /// <summary>Points the camera in a direction instantly (after teleporting / cutscenes).</summary>
        public void SetYaw(float newYaw) => yaw = newYaw;
    }
}
