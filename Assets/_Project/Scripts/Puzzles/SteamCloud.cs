using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// A burst of steam: a handful of soft camera-facing puffs that swell, drift up and fade, plus a blocker
    /// collider and a white light while it lasts. Cheap (no particle system, no allocations while running).
    /// </summary>
    public class SteamCloud : MonoBehaviour
    {
        [SerializeField] private Transform[] puffs;
        [SerializeField] private Collider blocker;
        [SerializeField] private Light glow;
        [SerializeField] private AudioSource hiss;
        [Tooltip("World direction a player caught in the burst is thrown toward (away from the pipes).")]
        [SerializeField] private Vector3 exitDirection = new Vector3(-1f, 0f, 0f);

        private Vector3[] basePos;
        private float[] seed;
        private float startedAt = -100f, duration;
        private bool continuous;
        private MaterialPropertyBlock block;
        private Camera cam;
        private Renderer[] renderers;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public bool Active => continuous || Time.time - startedAt < duration;

        public void Configure(Transform[] puffTransforms, Collider block, Light light, AudioSource sound, Vector3? exit = null)
        {
            puffs = puffTransforms; blocker = block; glow = light; hiss = sound;
            if (exit.HasValue) exitDirection = exit.Value;
        }

        /// <summary>Steam that stays until switched off (a room with its ventilation down).
        /// Switching off fades it out over 1.5 s.</summary>
        public void SetContinuous(bool on)
        {
            if (on == continuous) return;
            continuous = on;
            if (on)
            {
                startedAt = Time.time;
                duration = float.MaxValue;
                SetVisible(true);
                if (hiss != null && !hiss.isPlaying) hiss.Play();
                PushPlayerOut();
            }
            else
            {
                // Jump to the fade-out part of a 6 s burst: 1.5 s left.
                duration = 6f;
                startedAt = Time.time - 4.5f;
            }
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            basePos = new Vector3[puffs.Length];
            seed = new float[puffs.Length];
            renderers = new Renderer[puffs.Length];
            for (int i = 0; i < puffs.Length; i++)
            {
                basePos[i] = puffs[i].localPosition;
                seed[i] = Random.value * 10f;
                renderers[i] = puffs[i].GetComponent<Renderer>();
            }
            SetVisible(false);
        }

        public void Burst(float seconds)
        {
            startedAt = Time.time;
            duration = seconds;
            SetVisible(true);
            if (hiss != null) { hiss.Stop(); hiss.Play(); }
            PushPlayerOut();
        }

        /// <summary>The blast throws a player standing in the cloud back out of it (a CharacterController
        /// would otherwise stay stuck inside the freshly enabled blocker).</summary>
        private void PushPlayerOut()
        {
            var player = TheDescent.Player.PlayerController.Instance;
            if (player == null || blocker == null) return;
            Bounds b = blocker.bounds;
            b.Expand(new Vector3(0.8f, 0f, 0.8f)); // capsule radius + margin
            Vector3 pos = player.transform.position;
            if (!b.Contains(new Vector3(pos.x, b.center.y, pos.z))) return;
            Vector3 dir = exitDirection.normalized;
            // Distance along dir to leave the expanded box.
            float tx = dir.x > 0.01f ? (b.max.x - pos.x) / dir.x : dir.x < -0.01f ? (b.min.x - pos.x) / dir.x : float.MaxValue;
            float tz = dir.z > 0.01f ? (b.max.z - pos.z) / dir.z : dir.z < -0.01f ? (b.min.z - pos.z) / dir.z : float.MaxValue;
            float t = Mathf.Min(tx, tz) + 0.1f;
            player.Teleport(pos + dir * t, player.transform.rotation);
        }

        private void SetVisible(bool on)
        {
            foreach (Renderer r in renderers) r.enabled = on;
            if (blocker != null) blocker.enabled = on;
            if (glow != null) glow.enabled = on;
            if (!on && hiss != null) hiss.Stop();
        }

        private void Update()
        {
            if (startedAt < 0f || !renderers[0].enabled) return;
            float t = Time.time - startedAt;
            if (!continuous && t >= duration) { SetVisible(false); return; }
            float k = continuous ? 0.5f : t / duration;
            if (cam == null) cam = Camera.main;
            Quaternion face = cam != null ? cam.transform.rotation : Quaternion.identity;
            float alpha = continuous ? Mathf.Clamp01(t / 0.8f)
                : k < 0.08f ? k / 0.08f : k > 0.75f ? (1f - k) / 0.25f : 1f;   // swell in, hold, thin out
            for (int i = 0; i < puffs.Length; i++)
            {
                float s = seed[i];
                float wob = Mathf.Sin(t * 1.3f + s) * 0.25f;
                puffs[i].localPosition = basePos[i] + new Vector3(wob, Mathf.Repeat(t * 0.35f + s, 1.2f), Mathf.Cos(t * 1.1f + s) * 0.25f);
                float size = (1.4f + 0.5f * Mathf.Sin(t * 2f + s)) * Mathf.Lerp(0.5f, 1f, Mathf.Min(1f, t * 3f));
                puffs[i].localScale = Vector3.one * (size * 1.6f);
                puffs[i].rotation = face;                                    // billboard quad
                block.SetColor(BaseColor, new Color(0.92f, 0.96f, 0.95f, 0.5f * alpha));
                renderers[i].SetPropertyBlock(block);
            }
            if (glow != null) glow.intensity = 3f * alpha;
            if (hiss != null) hiss.volume = 0.8f * alpha;
        }
    }
}
