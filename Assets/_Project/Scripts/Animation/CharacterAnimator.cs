using UnityEngine;

namespace TheDescent.Animation
{
    /// <summary>
    /// Drives the Animator (AC_Humanoid) of one character.
    ///
    /// It measures how the character really moves and turns, so the same component works for the player
    /// (CharacterController) and for NPCs (NavMeshAgent). Speed feeds the idle / walk / run blend tree; above the
    /// recorded running speed the clip simply plays faster (Rate), which keeps the feet in step with the ground.
    /// Each character's slouch is added on top of the animated pose.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterAnimator : MonoBehaviour
    {
        // Speeds (m/s) the motion capture actors moved at, measured when the clips were made.
        public const float SlowWalkSpeed = 0.95f, WalkSpeed = 1.40f, RunSpeed = 3.31f, CrouchSpeed = 0.95f;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int RateId = Animator.StringToHash("Rate");
        private static readonly int TurnId = Animator.StringToHash("Turn");
        private static readonly int TurnLeftId = Animator.StringToHash("TurnLeft");
        private static readonly int LookId = Animator.StringToHash("LookAround");
        private static readonly int SitId = Animator.StringToHash("Sit");
        private static readonly int CrouchId = Animator.StringToHash("Crouch");
        private static readonly int CapturedId = Animator.StringToHash("Captured");
        private static readonly int TalkingId = Animator.StringToHash("Talking");
        private static readonly int AlertId = Animator.StringToHash("Alert");
        private static readonly int ReachId = Animator.StringToHash("Reach");

        [Tooltip("How quickly the Speed parameter follows the real speed.")]
        [SerializeField] private float blendSharpness = 10f;
        [Tooltip("Positive = hunched forward. Used to give characters different body language.")]
        [SerializeField] private float slouch;
        [Tooltip("Body height compared with the body the clips were made on: longer legs take longer steps.")]
        [SerializeField] private float strideScale = 1f;
        [SerializeField] private bool sitting;

        private Animator animator;
        private Transform spine;
        private Vector3 lastPosition;
        private float lastYaw, smoothedSpeed, smoothedTurn, idleTime, nextLook;
        private Quaternion spineBase, spineOut, headBase, headOut;

        public bool IsTalking { get; set; }
        public bool IsAlert { get; set; }
        /// <summary>0 standing .. 1 crouched. Set every frame by the owner (player controller).</summary>
        public float Crouch { get; set; }
        /// <summary>Hands raised: caught by a guard.</summary>
        public bool IsCaptured { get; set; }
        public bool IsSitting { get => sitting; set => sitting = value; }
        public float Slouch { get => slouch; set => slouch = value; }
        public float StrideScale { get => strideScale; set => strideScale = value; }
        /// <summary>The speed the blend tree receives (m/s).</summary>
        public float AnimatedSpeed => smoothedSpeed;
        public Transform Head { get; private set; }
        /// <summary>The character's right-hand direction, in the head bone's own space.</summary>
        public Vector3 HeadRight { get; private set; }

        /// <summary>Short right-arm reach: pressing a button, picking up a paper, opening a door.</summary>
        public void Reach() => animator.SetTrigger(ReachId);

        private void Awake()
        {
            animator = GetComponent<Animator>();
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            Head = animator.GetBoneTransform(HumanBodyBones.Head);
            HeadRight = Quaternion.Inverse(Head.rotation) * transform.right;
        }

        private void OnEnable()
        {
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;
            nextLook = Random.Range(3f, 12f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Horizontal speed from actual movement (ignores falling / elevator rides).
            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            delta.y = 0f;
            float speed = delta.magnitude / dt;
            if (speed > 20f) speed = 0f; // teleport
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-blendSharpness * dt));

            float yaw = transform.eulerAngles.y;
            smoothedTurn = Mathf.Lerp(smoothedTurn, Mathf.DeltaAngle(lastYaw, yaw) / dt, 1f - Mathf.Exp(-12f * dt));
            lastYaw = yaw;
            bool turning = smoothedSpeed < 0.25f && Mathf.Abs(smoothedTurn) > 45f;

            // Standing around for a while: look left and right now and then.
            idleTime = smoothedSpeed < 0.05f && !turning && !IsTalking && !IsAlert ? idleTime + dt : 0f;
            if (idleTime > nextLook)
            {
                animator.SetTrigger(LookId);
                idleTime = 0f;
                nextLook = Random.Range(8f, 20f);
            }

            bool crouched = Crouch > 0.5f;
            float natural = smoothedSpeed / strideScale, fastest = crouched ? CrouchSpeed : RunSpeed;
            animator.SetFloat(SpeedId, natural);
            animator.SetFloat(RateId, Mathf.Max(1f, natural / fastest));
            animator.SetBool(TurnId, turning);
            if (turning) animator.SetBool(TurnLeftId, smoothedTurn < 0f);
            animator.SetBool(SitId, sitting);
            animator.SetBool(CrouchId, crouched);
            animator.SetBool(CapturedId, IsCaptured);
            animator.SetBool(TalkingId, IsTalking);
            animator.SetBool(AlertId, IsAlert);
        }

        private void LateUpdate()
        {
            AddLean(spine, slouch, ref spineBase, ref spineOut);
            AddLean(Head, -slouch * 0.5f, ref headBase, ref headOut);
            TurnHead();
        }

        /// <summary>Point the character is looking at, or null. Set by <see cref="Gaze"/>.</summary>
        public Transform LookTarget { get; set; }
        private float lookYaw, lookPitch;

        /// <summary>Turns the head (never the body) towards <see cref="LookTarget"/>, within what a neck can do.</summary>
        private void TurnHead()
        {
            float yaw = 0f, pitch = 0f;
            if (LookTarget != null)
            {
                Vector3 to = transform.InverseTransformDirection(LookTarget.position - Head.position);
                float y = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(y) < 100f)
                {
                    yaw = Mathf.Clamp(y, -62f, 62f);
                    pitch = Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -22f, 22f);
                }
            }
            float k = 1f - Mathf.Exp(-5f * Time.deltaTime);
            lookYaw = Mathf.Lerp(lookYaw, yaw, k); lookPitch = Mathf.Lerp(lookPitch, pitch, k);
            if (Mathf.Abs(lookYaw) < 0.05f && Mathf.Abs(lookPitch) < 0.05f) return;
            Head.rotation = Quaternion.AngleAxis(lookYaw, transform.up) * Quaternion.AngleAxis(-lookPitch, transform.right) * Head.rotation;
            headOut = Head.localRotation; // so the next frame does not take this for a new animated pose
        }

        /// <summary>Adds a forward lean to the animated rotation. If the Animator did not write this frame (paused),
        /// the last animated rotation is reused, so the lean never adds up.</summary>
        private void AddLean(Transform joint, float degrees, ref Quaternion animated, ref Quaternion written)
        {
            if (joint.localRotation != written) animated = joint.localRotation;
            joint.localRotation = animated;
            joint.rotation = Quaternion.AngleAxis(degrees, transform.right) * joint.rotation;
            written = joint.localRotation;
        }
    }
}
