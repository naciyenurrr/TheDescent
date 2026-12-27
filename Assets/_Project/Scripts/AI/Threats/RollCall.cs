using TheDescent.Audio;
using TheDescent.Core;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 3, the consequence of the informant. Nobody chases the player here. When the informant reports something,
    /// the loudspeaker calls a count: be at your own bunk before the time runs out. Whoever is missing is fetched.
    /// Every count is shorter than the one before, so it pays not to be seen (<see cref="Puzzles.WardWatch"/>).
    /// </summary>
    public class RollCall : FloorThreat
    {
        [SerializeField] private Transform bunk;
        [SerializeField] private float bunkRadius = 1.7f;
        [SerializeField] private Light bunkLight;
        [SerializeField] private AudioSource speaker;
        [SerializeField] private AudioClip chime, tick;
        [SerializeField] private float seconds = 24f, shorterEachTime = 3f, shortest = 15f;
        [SerializeField] private string decidedFlag = "F3_DECIDED";
        [SerializeField] private string countCounter = "F3_COUNTS";

        private float left, total, nextTick, lampLevel;
        private int shown = -1;
        private string label = "";

        public bool Running { get; private set; }
        public float SecondsLeft => left;
        public Transform Bunk => bunk;

        public override float Level => Running ? Mathf.Lerp(0.36f, 1f, 1f - left / total) : 0f;
        public override bool Hunting => Running && left < 10f;
        public override string Label => label;
        public override string Hint => "koğuşa dön: güney duvarında 41 numaralı ranza";

        public void Configure(Transform ownBunk, Light lamp, AudioSource source, AudioClip paChime, AudioClip tickClip)
        {
            bunk = ownBunk; bunkLight = lamp; speaker = source; chime = paChime; tick = tickClip;
        }

        private void Awake() { lampLevel = bunkLight.intensity; bunkLight.intensity = 0f; }

        public override void ResetThreat() => Stop();

        /// <summary>The informant saw something. False when a count is already running or the informant is unmasked.</summary>
        public bool Begin()
        {
            var p = ProgressionManager.Instance;
            if (Running || p.HasFlag(decidedFlag)) return false;
            total = left = Mathf.Max(shortest, seconds - shorterEachTime * p.GetCounter(countCounter));
            p.IncrementCounter(countCounter);
            Running = true; shown = -1;
            speaker.PlayOneShot(chime);
            return true;
        }

        private void Stop() { Running = false; left = 0f; bunkLight.intensity = 0f; }

        private void Update()
        {
            if (!Running || !Playing || Player == null) return;
            if (ProgressionManager.Instance.HasFlag(decidedFlag)) { Stop(); return; }
            left -= Time.deltaTime;
            int s = Mathf.Max(0, Mathf.CeilToInt(left));
            if (s != shown) { shown = s; label = $"SAYIM — YATAĞINA DÖN · {s} sn"; }
            bunkLight.intensity = lampLevel * (0.55f + 0.45f * Mathf.Sin(Time.time * 6f));
            if (Time.time >= nextTick) { nextTick = Time.time + (left < 10f ? 0.5f : 1f); speaker.PlayOneShot(tick, left < 10f ? 0.9f : 0.45f); }

            Vector3 d = Player.transform.position - bunk.position; d.y = 0f;
            if (d.sqrMagnitude < bunkRadius * bunkRadius)
            {
                Stop();
                speaker.PlayOneShot(chime);
                HUDController.Notify("Hoparlör: \"Kırk bir... yerinde. Sayım tamam.\"\n<size=80%>Biri hâlâ seni izliyor. Bir dahaki sayım daha kısa sürecek.</size>");
                return;
            }
            if (left > 0f) return;
            Stop();
            CaptureManager.Instance.Take("\"Kırk bir... yerinde yok.\" Sayım durdu, kapı açıldı. Seni koridorda buldular.");
        }
    }
}
