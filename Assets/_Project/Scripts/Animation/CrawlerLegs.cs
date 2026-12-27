using UnityEngine;

namespace TheDescent.Animation
{
    /// <summary>
    /// Walks a body on any number of two-part legs without animation clips. Every foot stays where it stands until the
    /// body has moved too far from it, then it steps to the next place; neighbours never step together. The knee follows
    /// from the two bone lengths (law of cosines).
    /// </summary>
    public class CrawlerLegs : MonoBehaviour
    {
        [System.Serializable]
        public struct Leg { public Transform hip, knee; public Vector3 rest; }

        [SerializeField] private Leg[] legs;
        [SerializeField] private Transform body;
        [SerializeField] private float upper = 0.62f, lower = 0.92f;
        [SerializeField] private float stepLength = 0.42f, stepSeconds = 0.16f, stepHeight = 0.2f;

        private Vector3[] foot, from, to;
        private float[] phase;
        private Vector3 lastPosition, velocity, bodyRest;

        public void Configure(Leg[] all, Transform bodyRoot) { legs = all; body = bodyRoot; }

        private void Awake()
        {
            int n = legs.Length;
            foot = new Vector3[n]; from = new Vector3[n]; to = new Vector3[n]; phase = new float[n];
            bodyRest = body.localPosition;
        }

        private void OnEnable() => Settle();

        private void Settle()
        {
            for (int i = 0; i < legs.Length; i++) { foot[i] = to[i] = transform.TransformPoint(legs[i].rest); phase[i] = 1f; }
            lastPosition = transform.position;
            velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 moved = transform.position - lastPosition;
            if (moved.sqrMagnitude > 4f) { Settle(); moved = Vector3.zero; } // teleported
            lastPosition = transform.position;
            velocity = Vector3.Lerp(velocity, moved / dt, 1f - Mathf.Exp(-10f * dt));
            float speed = velocity.magnitude, seconds = stepSeconds / Mathf.Max(1f, speed / 1.6f);

            float height = 0f;
            for (int i = 0; i < legs.Length; i++)
            {
                Vector3 home = transform.TransformPoint(legs[i].rest) + velocity * seconds;
                bool neighbourDown = phase[(i + 1) % legs.Length] >= 1f && phase[(i + legs.Length - 1) % legs.Length] >= 1f;
                if (phase[i] >= 1f && neighbourDown && (foot[i] - home).sqrMagnitude > stepLength * stepLength) { from[i] = foot[i]; to[i] = home + velocity * seconds; phase[i] = 0f; }
                if (phase[i] < 1f)
                {
                    phase[i] = Mathf.Min(1f, phase[i] + dt / seconds);
                    foot[i] = Vector3.Lerp(from[i], to[i], Mathf.SmoothStep(0f, 1f, phase[i])) + Vector3.up * (Mathf.Sin(phase[i] * Mathf.PI) * stepHeight);
                }
                height += foot[i].y - transform.position.y;
            }
            // The load sways: breathing at rest, rocking on the move.
            float rock = Mathf.Min(1f, speed);
            body.localPosition = bodyRest + new Vector3(Mathf.Sin(Time.time * 5f) * 0.03f * rock, height / legs.Length * 0.5f + Mathf.Sin(Time.time * 1.4f) * 0.02f, 0f);
            body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 6f) * 2f * rock + rock * 5f, 0f, Mathf.Sin(Time.time * 5f) * 3f * rock);
            for (int i = 0; i < legs.Length; i++) Bend(legs[i], foot[i]);
        }

        private void Bend(Leg leg, Vector3 target)
        {
            Vector3 hip = leg.hip.position, d = target - hip;
            float reach = Mathf.Clamp(d.magnitude, Mathf.Abs(upper - lower) + 0.02f, upper + lower - 0.01f);
            Vector3 dir = d.normalized, axis = Vector3.Cross(dir, Vector3.up).normalized; // knees point up and out
            float a = Mathf.Acos(Mathf.Clamp((upper * upper + reach * reach - lower * lower) / (2f * upper * reach), -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 thigh = Quaternion.AngleAxis(a, axis) * dir;
            leg.hip.rotation = Quaternion.LookRotation(thigh, Vector3.up);
            Vector3 knee = hip + thigh * upper;
            leg.knee.SetPositionAndRotation(knee, Quaternion.LookRotation(target - knee, Vector3.up));
        }
    }
}
