using TheDescent.Core;
using UnityEngine;

namespace TheDescent.Player
{
    /// <summary>
    /// Third-person movement using Unity's CharacterController.
    ///
    /// How it works, every frame:
    /// 1. Read WASD and turn it into a direction relative to where the CAMERA looks
    ///    (pressing W always walks "into the screen").
    /// 2. Smoothly accelerate towards walk or run speed (no instant start/stop = feels natural).
    /// 3. Rotate the body towards the movement direction.
    /// 4. Apply gravity and jumping on the vertical axis.
    /// 5. CharacterController.Move handles collisions with walls, steps and slopes.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInputReader input;
        [Tooltip("Usually the main camera. Movement is relative to its forward direction.")]
        [SerializeField] private Transform cameraTransform;

        [Header("Speeds (m/s)")]
        [SerializeField] private float walkSpeed = 2.4f;
        [SerializeField] private float runSpeed = 5.2f;
        [Tooltip("How fast we reach the target speed. Higher = snappier.")]
        [SerializeField] private float acceleration = 12f;
        [Tooltip("Degrees per second the body turns towards the movement direction.")]
        [SerializeField] private float turnSpeed = 720f;

        [Header("Jump & gravity")]
        [SerializeField] private bool jumpEnabled = true;
        [SerializeField] private float jumpHeight = 0.9f;
        [SerializeField] private float gravity = -20f;
        [Tooltip("Small downward force that keeps the controller glued to stairs/slopes.")]
        [SerializeField] private float groundedStickForce = -2f;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;

        /// <summary>Current horizontal speed in m/s (used by footsteps / noise).</summary>
        public float CurrentSpeed => horizontalVelocity.magnitude;
        public bool IsRunning => CurrentSpeed > walkSpeed + 0.2f;
        public bool IsGrounded => controller.isGrounded;
        public float RunSpeed => runSpeed;

        public Transform CameraTransform { get => cameraTransform; set => cameraTransform = value; }
        public PlayerInputReader Input { get => input; set => input = value; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            bool canControl = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            Vector2 moveInput = canControl ? input.Move : Vector2.zero;

            // 1. Camera-relative direction (flattened so looking down doesn't slow us).
            Vector3 camForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 camRight = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            Vector3 desiredDirection = camForward * moveInput.y + camRight * moveInput.x;
            if (desiredDirection.sqrMagnitude > 1f) desiredDirection.Normalize();

            // 2. Accelerate towards the target speed.
            float targetSpeed = canControl && input.SprintHeld ? runSpeed : walkSpeed;
            Vector3 targetVelocity = desiredDirection * targetSpeed;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * targetSpeed * Time.deltaTime);

            // 3. Turn the body to face where we are going.
            if (desiredDirection.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }

            // 4. Gravity and jump.
            if (controller.isGrounded)
            {
                if (verticalVelocity < 0f) verticalVelocity = groundedStickForce;
                if (canControl && jumpEnabled && input.JumpPressedThisFrame)
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity); // v = sqrt(2gh)
            }
            verticalVelocity += gravity * Time.deltaTime;

            // 5. Move with collision.
            Vector3 motion = (horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime;
            controller.Move(motion);
        }

        /// <summary>Instantly moves the player (CharacterController must be disabled to teleport).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

        /// <summary>Freeze physics while riding the elevator (we are parented to the cabin).</summary>
        public void SetRiding(bool riding)
        {
            controller.enabled = !riding;
            enabled = !riding;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }
    }
}
