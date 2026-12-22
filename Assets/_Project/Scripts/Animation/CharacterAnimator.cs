using UnityEngine;

namespace TheDescent.Animation
{
    /// <summary>
    /// Drives the Animator (AC_Humanoid) of one character.
    ///
    /// It measures how fast the character really moves, so the same component works for the player
    /// (CharacterController) and for NPCs (NavMeshAgent): the Speed parameter feeds the idle / walk / run
    /// blend tree. Crouching, being caught, talking, alert and reaching are Animator states.
    /// Each character's slouch is added on top of the animated pose.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterAnimator : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int CrouchId = Animator.StringToHash("Crouch");
        private static readonly int CapturedId = Animator.StringToHash("Captured");
        private static readonly int TalkingId = Animator.StringToHash("Talking");
        private static readonly int AlertId = Animator.StringToHash("Alert");
        private static readonly int ReachId = Animator.StringToHash("Reach");

        [Tooltip("How quickly the Speed parameter follows the real speed.")]
        [SerializeField] private float blendSharpness = 8f;
        [Tooltip("Positive = hunched forward. Used to give characters different body language.")]
        [SerializeField] private float slouch;

        private Animator animator;
        private Transform spine, head;
        private Vector3 lastPosition;
        private float smoothedSpeed;
        private Quaternion spineBase, spineOut, headBase, headOut;

        public bool IsTalking { get; set; }
        public bool IsAlert { get; set; }
        /// <summary>0 standing .. 1 crouched. Set every frame by the owner (player controller).</summary>
        public float Crouch { get; set; }
        /// <summary>Hands raised, kneeling: caught by a guard.</summary>
        public bool IsCaptured { get; set; }
        public float Slouch { get => slouch; set => slouch = value; }
        /// <summary>The speed the blend tree receives (m/s).</summary>
        public float AnimatedSpeed => smoothedSpeed;

        /// <summary>Short right-arm reach: pressing a button, picking up a paper, opening a door.</summary>
        public void Reach() => animator.SetTrigger(ReachId);

        private void Awake()
        {
            animator = GetComponent<Animator>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Spine") spine = t;
                else if (t.name == "Head") head = t;
            }
        }

        private void OnEnable() => lastPosition = transform.position;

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

            animator.SetFloat(SpeedId, smoothedSpeed);
            animator.SetBool(CrouchId, Crouch > 0.5f);
            animator.SetBool(CapturedId, IsCaptured);
            animator.SetBool(TalkingId, IsTalking);
            animator.SetBool(AlertId, IsAlert);
        }

        private void LateUpdate()
        {
            AddLean(spine, slouch, ref spineBase, ref spineOut);
            AddLean(head, -slouch * 0.5f, ref headBase, ref headOut);
        }

        /// <summary>Adds a lean to the animated rotation. If the Animator did not write this frame (paused),
        /// the last animated rotation is reused, so the lean never adds up.</summary>
        private static void AddLean(Transform joint, float degrees, ref Quaternion animated, ref Quaternion written)
        {
            if (joint == null) return;
            if (joint.localRotation != written) animated = joint.localRotation;
            joint.localRotation = animated * Quaternion.Euler(degrees, 0f, 0f);
            written = joint.localRotation;
        }
    }
}
