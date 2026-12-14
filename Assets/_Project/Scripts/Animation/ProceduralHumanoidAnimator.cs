using UnityEngine;

namespace TheDescent.Animation
{
    /// <summary>
    /// Animates the jointed Blender humanoid (CH_Humanoid.fbx) without animation clips.
    ///
    /// It measures how fast the character actually moves (position change per frame), so it works
    /// the same for the player (CharacterController) and NPCs (NavMeshAgent): faster movement means
    /// bigger and quicker leg/arm swings. Standing still plays a breathing idle.
    /// Gestures (talking, alert) are layered on top through simple flags.
    /// </summary>
    public class ProceduralHumanoidAnimator : MonoBehaviour
    {
        [Header("Joints (found automatically by name)")]
        [SerializeField] private Transform hips, spine, head;
        [SerializeField] private Transform upperArmL, upperArmR, forearmL, forearmR;
        [SerializeField] private Transform thighL, thighR, shinL, shinR;

        [Header("Gait")]
        [Tooltip("Steps per metre travelled. Keeps feet in sync with ground speed.")]
        [SerializeField] private float stepsPerMetre = 0.9f;
        [SerializeField] private float legSwing = 32f;
        [SerializeField] private float armSwing = 26f;
        [SerializeField] private float runSpeedReference = 5f;
        [Tooltip("How quickly the pose blends between idle / walk / run.")]
        [SerializeField] private float blendSharpness = 8f;

        [Header("Idle")]
        [SerializeField] private float breathRate = 0.35f;
        [SerializeField] private float breathAmount = 1.5f;

        [Header("Posture")]
        [Tooltip("Positive = hunched forward. Used to give characters different body language.")]
        [SerializeField] private float slouch;

        public bool IsTalking { get; set; }
        public bool IsAlert { get; set; }
        /// <summary>0 standing .. 1 crouched. Set every frame by the owner (player controller).</summary>
        public float Crouch { get; set; }
        /// <summary>Hands raised, kneeling: caught by a guard.</summary>
        public bool IsCaptured { get; set; }

        private float reachTimer;
        private float captureBlend;
        private const float ReachDuration = 0.6f;

        /// <summary>Short right-arm reach: pressing a button, picking up a paper, opening a door.</summary>
        public void Reach() => reachTimer = ReachDuration;
        public float Slouch { get => slouch; set => slouch = value; }

        private Vector3 lastPosition;
        private float smoothedSpeed;
        private float phase;
        private float idleSeed;
        private Vector3 hipsRestLocal;

        private void Awake()
        {
            AutoAssign();
            lastPosition = transform.position;
            idleSeed = Random.value * 10f;
            if (hips != null) hipsRestLocal = hips.localPosition;
        }

        /// <summary>Finds the joint transforms by the names used in Blender.</summary>
        public void AutoAssign()
        {
            hips = hips != null ? hips : Find("Hips");
            spine = spine != null ? spine : Find("Spine");
            head = head != null ? head : Find("Head");
            upperArmL = upperArmL != null ? upperArmL : Find("UpperArm_L");
            upperArmR = upperArmR != null ? upperArmR : Find("UpperArm_R");
            forearmL = forearmL != null ? forearmL : Find("Forearm_L");
            forearmR = forearmR != null ? forearmR : Find("Forearm_R");
            thighL = thighL != null ? thighL : Find("Thigh_L");
            thighR = thighR != null ? thighR : Find("Thigh_R");
            shinL = shinL != null ? shinL : Find("Shin_L");
            shinR = shinR != null ? shinR : Find("Shin_R");
        }

        private Transform Find(string jointName)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == jointName) return t;
            return null;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Horizontal speed from actual movement (ignores falling / elevator rides).
            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            delta.y = 0f;
            float rawSpeed = delta.magnitude / dt;
            if (rawSpeed > 20f) rawSpeed = 0f; // teleport guard
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, rawSpeed, 1f - Mathf.Exp(-blendSharpness * dt));

            float moveBlend = Mathf.Clamp01(smoothedSpeed / 1.2f);                 // 0 idle .. 1 walking
            float runBlend = Mathf.Clamp01((smoothedSpeed - 2.5f) / (runSpeedReference - 2.5f)); // walk .. run

            phase += smoothedSpeed * stepsPerMetre * Mathf.PI * dt;
            float s = Mathf.Sin(phase);
            float c = Mathf.Cos(phase);

            float leg = legSwing * moveBlend * (1f + 0.5f * runBlend);
            float arm = armSwing * moveBlend * (1f + 0.7f * runBlend);

            captureBlend = Mathf.MoveTowards(captureBlend, IsCaptured ? 1f : 0f, dt * 3f);
            float crouch = Mathf.Max(Crouch, captureBlend * 0.8f);
            if (crouch > 0f) leg *= 1f - 0.4f * crouch; // shorter steps when crouched

            // Legs swing in opposite directions; knees bend on the back-swing.
            // Crouch: thighs forward (negative X), shins back (positive X).
            SetRot(thighL, s * leg - 55f * crouch, 0, 0);
            SetRot(thighR, -s * leg - 55f * crouch, 0, 0);
            SetRot(shinL, Mathf.Max(0f, -c) * leg * 1.2f + 95f * crouch, 0, 0);
            SetRot(shinR, Mathf.Max(0f, c) * leg * 1.2f + 95f * crouch, 0, 0);

            // Idle breathing.
            float t = Time.time + idleSeed;
            float breath = Mathf.Sin(t * breathRate * Mathf.PI * 2f) * breathAmount * (1f - moveBlend);

            // Arms swing opposite to legs; talking adds a slow hand gesture, alert raises the arms.
            float talk = IsTalking ? Mathf.Sin(t * 2.3f) * 12f : 0f;
            float alertLift = IsAlert ? -25f : 0f;
            // Reach: a quick arc forward and back (sin over the timer).
            float reach = 0f;
            if (reachTimer > 0f)
            {
                reachTimer -= dt;
                reach = Mathf.Sin((1f - reachTimer / ReachDuration) * Mathf.PI);
            }
            float handsUp = captureBlend;
            SetRot(upperArmL, Mathf.Lerp(-s * arm + alertLift, -165f, handsUp), 0, 4f + breath + 10f * handsUp);
            SetRot(upperArmR, Mathf.Lerp(s * arm + alertLift + talk - 75f * reach, -165f, handsUp), 0, -4f - breath - 10f * handsUp);
            SetRot(forearmL, Mathf.Lerp(-(15f + 25f * runBlend + (IsAlert ? 40f : 0f)), -10f, handsUp), 0, 0);
            SetRot(forearmR, Mathf.Lerp(-(15f + 25f * runBlend + (IsAlert ? 40f : 0f) + Mathf.Abs(talk) * 2f) + 10f * reach, -10f, handsUp), 0, 0);

            // Torso: lean into running, bob with each step, slouch for personality.
            float lean = 4f * moveBlend + 8f * runBlend + slouch + 18f * crouch - 10f * handsUp;
            SetRot(spine, lean + breath, Mathf.Sin(phase) * 4f * moveBlend, 0);
            if (head != null) SetRot(head, -lean * 0.5f + (IsTalking ? Mathf.Sin(t * 3.1f) * 3f : 0f), 0, 0);

            if (hips != null)
                hips.localPosition = hipsRestLocal + Vector3.up * (Mathf.Abs(s) * 0.035f * moveBlend - 0.02f * runBlend - 0.3f * crouch);
        }

        private static void SetRot(Transform joint, float x, float y, float z)
        {
            if (joint != null) joint.localRotation = Quaternion.Euler(x, y, z);
        }
    }
}
