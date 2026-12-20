using TheDescent.NPC;
using TheDescent.Player;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// An inmate on the ward who notices what the player does. Slowly looks around (sweeps its yaw),
    /// and can tell whether the player is in its field of view with a clear line of sight.
    /// The <see cref="WardWatch"/> asks every witness when the player does something suspicious.
    /// </summary>
    public class WardWitness : MonoBehaviour
    {
        [SerializeField] private string id;                 // "MARA", "DEFNE", "KAAN"
        [SerializeField] private string displayName;
        [SerializeField] private Transform eye;
        [SerializeField] private float viewDistance = 9f;
        [SerializeField] private float viewAngle = 55f;     // half-angle
        [SerializeField] private float sweepAngle = 0f;     // 0 = stands still
        [SerializeField] private float sweepPeriod = 9f;
        [SerializeField] private LayerMask blockers = ~0;

        private float baseYaw;
        private NPCDialogue talk;

        public string Id => id;
        public string DisplayName => displayName;
        public bool Active => isActiveAndEnabled;

        public void Configure(string witnessId, string name, Transform eyePoint, float distance, float angle, float sweep, float period, LayerMask sightBlockers)
        {
            id = witnessId; displayName = name; eye = eyePoint; viewDistance = distance; viewAngle = angle;
            sweepAngle = sweep; sweepPeriod = period; blockers = sightBlockers;
        }

        private void Awake()
        {
            baseYaw = transform.eulerAngles.y;
            talk = GetComponent<NPCDialogue>();
        }

        private void Update()
        {
            if (sweepAngle <= 0f || (talk != null && talk.IsTalking)) return;
            // Smooth look-around with pauses at both ends (a sine eased to linger at the extremes).
            float s = Mathf.Sin(Time.time * Mathf.PI * 2f / sweepPeriod);
            float eased = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.5f);
            transform.rotation = Quaternion.Euler(0f, baseYaw + eased * sweepAngle, 0f);
        }

        /// <summary>True if the player is inside this inmate's view cone with nothing in between.</summary>
        public bool SeesPlayer()
        {
            PlayerController p = PlayerController.Instance;
            if (p == null || !Active) return false;
            Vector3 from = eye != null ? eye.position : transform.position + Vector3.up * 1.55f;
            Vector3 target = p.transform.position + Vector3.up * (p.IsCrouching ? 0.8f : 1.3f);
            Vector3 d = target - from;
            float dist = d.magnitude;
            if (dist > viewDistance) return false;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            if (flat.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, flat) > viewAngle) return false;
            return !Physics.Raycast(from, d / dist, dist - 0.3f, blockers, QueryTriggerInteraction.Ignore);
        }
    }
}
