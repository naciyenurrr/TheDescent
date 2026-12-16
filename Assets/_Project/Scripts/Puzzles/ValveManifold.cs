using TheDescent.AI;
using TheDescent.Core;
using TheDescent.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// Floor 5 irrigation puzzle. Four valves feed the greenhouse lines; each adds its own pressure.
    /// The gauge shows the total live, but several combinations reach the working pressure: only the
    /// one matching today's irrigation schedule (plant labels + the lab calendar) is accepted.
    /// Running the pump with the wrong lines open bursts a pipe: steam blocks the manifold for a while
    /// and the valves are thrown shut.
    /// </summary>
    public class ValveManifold : MonoBehaviour
    {
        [SerializeField] private Valve[] valves = new Valve[0];
        [SerializeField] private float[] barPerValve = { 2f, 3f, 2f, 1f };
        [SerializeField] private bool[] solution = { true, false, true, true };
        [SerializeField] private string solvedFlag = "F5_PRESSURE_OK";
        [SerializeField] private string burstCounter = "F5_BURSTS";
        [SerializeField] private float steamSeconds = 12f;

        [Header("Gauge")]
        [SerializeField] private Transform needle;
        [SerializeField] private float maxBar = 8f;
        [SerializeField] private TMP_Text readout;

        [Header("Feedback")]
        [SerializeField] private SteamCloud steam;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip valveClip, pumpClip, burstClip, successClip;
        [SerializeField] private UnityEvent onSolved = new UnityEvent();

        private float shownBar;
        private int shownKey = int.MinValue;

        public UnityEvent OnSolved => onSolved;
        public bool Solved => ProgressionManager.Instance != null && ProgressionManager.Instance.HasFlag(solvedFlag);
        public bool Blocked => steam != null && steam.Active;
        public float Pressure { get; private set; }
        public int BurstCount { get; private set; }
        public Valve[] Valves => valves;

        public void Configure(Valve[] v, bool[] sol, float[] bars, Transform gaugeNeedle, TMP_Text gaugeText, SteamCloud cloud,
            AudioSource src, AudioClip valve, AudioClip pump, AudioClip burst, AudioClip success, string flag)
        {
            valves = v; solution = sol; barPerValve = bars; needle = gaugeNeedle; readout = gaugeText; steam = cloud;
            audioSource = src; valveClip = valve; pumpClip = pump; burstClip = burst; successClip = success; solvedFlag = flag;
        }

        private void Start()
        {
            ProgressionManager.Instance.Restored += Sync;
            Sync();
        }

        private void OnDestroy()
        {
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.Restored -= Sync;
        }

        // Loading a save made after the puzzle: show the solved state (valves set, gauge green).
        private void Sync()
        {
            if (!Solved) { Recalculate(); return; }
            for (int i = 0; i < valves.Length; i++) valves[i].SetOpen(solution[i], false);
            Recalculate();
            onSolved.Invoke();
        }

        public void OnValveChanged(int index)
        {
            if (audioSource != null && valveClip != null) audioSource.PlayOneShot(valveClip, 0.8f);
            Recalculate();
        }

        private void Recalculate()
        {
            float p = 0f;
            for (int i = 0; i < valves.Length; i++) if (valves[i].IsOpen) p += barPerValve[i];
            Pressure = p;
        }

        public bool Matches()
        {
            for (int i = 0; i < valves.Length; i++) if (valves[i].IsOpen != solution[i]) return false;
            return true;
        }

        public void RunPump()
        {
            if (Solved || Blocked) return;
            if (audioSource != null && pumpClip != null) audioSource.PlayOneShot(pumpClip);
            if (Matches())
            {
                if (audioSource != null && successClip != null) audioSource.PlayOneShot(successClip);
                ProgressionManager.Instance.SetFlag(solvedFlag);
                HUDController.Notify("Basınç dengelendi. Uzakta hidrolik bir kilit açıldı.");
                onSolved.Invoke();
                return;
            }

            // Wrong lines: the weakest joint gives.
            BurstCount++;
            ProgressionManager.Instance.IncrementCounter(burstCounter);
            if (audioSource != null && burstClip != null) audioSource.PlayOneShot(burstClip);
            if (steam != null) steam.Burst(steamSeconds);
            NoiseSystem.Emit(transform.position, 25f, NoiseKind.Object);
            foreach (Valve v in valves) v.SetOpen(false, true);
            Recalculate();
            HUDController.Notify("Boru patladı! Buhar dağılana kadar vanalara yaklaşamazsın. Vanalar kapandı.");
        }

        private void Update()
        {
            // Needle eases toward the pressure (and shakes a little under steam).
            shownBar = Mathf.MoveTowards(shownBar, Blocked ? maxBar : Pressure, 6f * Time.deltaTime);
            float jitter = Blocked ? Mathf.Sin(Time.time * 40f) * 4f : 0f;
            if (needle != null) needle.localRotation = Quaternion.Euler(0f, 0f, 120f - shownBar / maxBar * 240f + jitter);
            if (readout != null)
            {
                // Rebuild the label only when what it shows changes (no per-frame string garbage).
                int key = Solved ? 1000 + (int)Pressure : Blocked ? -1 : (int)Pressure;
                if (key != shownKey)
                {
                    shownKey = key;
                    readout.text = Solved ? $"<color=#6FD49A>{Pressure:0} bar  OK</color>"
                        : Blocked ? "<color=#E0735A>! ! !</color>"
                        : $"{Pressure:0} bar";
                }
            }
        }
    }
}
