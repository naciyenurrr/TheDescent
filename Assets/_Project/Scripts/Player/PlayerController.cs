using System;
using TheDescent.Core;
using UnityEngine;

namespace TheDescent.Player
{
    /// <summary>
    /// Third-person movement on a CharacterController: camera-relative walking, running,
    /// crouching (quieter, slower, lower), jumping, gravity, and separate acceleration and braking
    /// so the body has weight but still stops promptly.
    /// Other systems read its state (speed, crouch, grounded) or listen to <see cref="Landed"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("References")]
        [SerializeField] private PlayerInputReader input;
        [Tooltip("Usually the main camera. Movement is relative to its forward direction.")]
        [SerializeField] private Transform cameraTransform;

        [Header("Speeds (m/s)")]
        [SerializeField] private float walkSpeed = 2.4f;
        [SerializeField] private float runSpeed = 5.2f;
        [SerializeField] private float crouchSpeed = 1.3f;
        [Tooltip("Speeding up (m/s²) — lower = heavier start.")]
        [SerializeField] private float acceleration = 14f;
        [Tooltip("Slowing down (m/s²) — higher than acceleration so the player stops where intended.")]
        [SerializeField] private float deceleration = 22f;
        [Tooltip("Degrees per second the body turns towards the movement direction.")]
        [SerializeField] private float turnSpeed = 720f;

        [Header("Crouch")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.15f;
        [SerializeField] private float crouchTransitionSpeed = 6f;

        [Header("Jump & gravity")]
        [SerializeField] private bool jumpEnabled = true;
        [SerializeField] private float jumpHeight = 0.9f;
        [SerializeField] private float gravity = -20f;
        [Tooltip("Small downward force that keeps the controller glued to stairs/slopes.")]
        [SerializeField] private float groundedStickForce = -2f;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private bool wasGrounded = true;
        private float lowestAirVelocity;
        private float crouchBlend;
        private readonly Collider[] headroomHits = new Collider[4];

        public float CurrentSpeed => horizontalVelocity.magnitude;
        public bool IsRunning => !IsCrouching && CurrentSpeed > walkSpeed + 0.2f;
        public bool IsGrounded => controller.isGrounded;
        public bool IsCrouching { get; private set; }
        /// <summary>0 standing .. 1 fully crouched (smoothed, for camera and animation).</summary>
        public float CrouchBlend => crouchBlend;
        public float RunSpeed => runSpeed;
        public float WalkSpeed => walkSpeed;

        /// <summary>Held by something (the vine on floor 5): the player can look around but not walk or jump.</summary>
        public bool Rooted { get; set; }
        private Vector3 shove;
        private float shoveLeft, shoveSeconds = 1f;

        /// <summary>Throws the player in a direction for a moment (an electric strike). Walls still stop the body.</summary>
        public void Shove(Vector3 velocity, float seconds)
        {
            shove = velocity; shoveLeft = shoveSeconds = seconds;
            horizontalVelocity = Vector3.zero;
        }

        /// <summary>Raised on touching the ground after a fall. Argument: impact speed (m/s).</summary>
        public event Action<float> Landed;

        public Transform CameraTransform { get => cameraTransform; set => cameraTransform = value; }
        public PlayerInputReader Input { get => input; set => input = value; }

        private void Awake()
        {
            Instance = this;
            controller = GetComponent<CharacterController>();
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            standingHeight = controller.height;
        }

        private void OnEnable() { if (input != null) input.CrouchPressed += ToggleCrouch; }
        private void OnDisable() { if (input != null) input.CrouchPressed -= ToggleCrouch; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void ToggleCrouch()
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying) return;
            if (IsCrouching && !HasHeadroom()) return; // can't stand up under a pipe
            IsCrouching = !IsCrouching;
        }

        /// <summary>Is there room above us to stand up?</summary>
        private bool HasHeadroom()
        {
            Vector3 bottom = transform.position + Vector3.up * (controller.radius + 0.05f);
            Vector3 top = transform.position + Vector3.up * (standingHeight - controller.radius);
            int n = Physics.OverlapCapsuleNonAlloc(bottom + Vector3.up * crouchHeight * 0.5f, top, controller.radius * 0.9f,
                headroomHits, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore);
            return n == 0;
        }

        private void Update()
        {
            bool canControl = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            if (Rooted || shoveLeft > 0f) canControl = false;
            Vector2 moveInput = canControl ? input.Move : Vector2.zero;

            // 1. Camera-relative direction (flattened so looking down doesn't slow us).
            Vector3 camForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 camRight = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            Vector3 desiredDirection = camForward * moveInput.y + camRight * moveInput.x;
            if (desiredDirection.sqrMagnitude > 1f) desiredDirection.Normalize();

            // Sprinting stands the player up (if there is room).
            if (canControl && IsCrouching && input.SprintHeld && moveInput.sqrMagnitude > 0.1f && HasHeadroom()) IsCrouching = false;

            // 2. Accelerate / brake towards the target speed.
            float targetSpeed = IsCrouching ? crouchSpeed : (canControl && input.SprintHeld ? runSpeed : walkSpeed);
            Vector3 targetVelocity = desiredDirection * targetSpeed;
            bool braking = targetVelocity.sqrMagnitude < horizontalVelocity.sqrMagnitude;
            float rate = braking ? deceleration : acceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * Time.deltaTime);

            // 3. Turn the body to face where we are going.
            if (desiredDirection.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }

            // 4. Crouch height (capsule shrinks from the top, feet stay on the floor).
            crouchBlend = Mathf.MoveTowards(crouchBlend, IsCrouching ? 1f : 0f, crouchTransitionSpeed * Time.deltaTime);
            float h = Mathf.Lerp(standingHeight, crouchHeight, crouchBlend);
            if (!Mathf.Approximately(controller.height, h))
            {
                controller.height = h;
                controller.center = new Vector3(0f, h * 0.5f, 0f);
            }

            // 5. Gravity, jump, landing.
            bool grounded = controller.isGrounded;
            if (grounded)
            {
                if (!wasGrounded && lowestAirVelocity < -4f) Landed?.Invoke(-lowestAirVelocity);
                lowestAirVelocity = 0f;
                if (verticalVelocity < 0f) verticalVelocity = groundedStickForce;
                if (canControl && jumpEnabled && !IsCrouching && input.JumpPressedThisFrame)
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity); // v = sqrt(2gh)
            }
            else lowestAirVelocity = Mathf.Min(lowestAirVelocity, verticalVelocity);
            wasGrounded = grounded;
            verticalVelocity += gravity * Time.deltaTime;

            // 6. Move with collision.
            Vector3 motion = (horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime;
            if (shoveLeft > 0f)
            {
                motion += shove * (shoveLeft / shoveSeconds * Time.deltaTime);
                shoveLeft -= Time.deltaTime;
            }
            controller.Move(motion);
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            shoveLeft = 0f;
            lowestAirVelocity = 0f;
            wasGrounded = true;
        }

        public void SetRiding(bool riding)
        {
            controller.enabled = !riding;
            enabled = !riding;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

        /// <summary>Stand up immediately (respawn, cutscenes).</summary>
        public void ResetPosture()
        {
            IsCrouching = false;
            crouchBlend = 0f;
            controller.height = standingHeight;
            controller.center = new Vector3(0f, standingHeight * 0.5f, 0f);
        }
    }
}
