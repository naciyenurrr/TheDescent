using System.Collections.Generic;
using TheDescent.AI;
using TheDescent.Core;
using TheDescent.Player;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// Floor 3 (the ward): who is watching the player, and what they do about it.
    ///
    ///  * Trust: every inmate has a trust counter ("F3_TRUST_&lt;ID&gt;"). Dialogue raises story events
    ///    "TRUST+ID" / "TRUST-ID"; being caught going through someone's things costs trust.
    ///    Mirror flags keep dialogue conditions simple: F3_TRUST_ID (trust ≥ 1), F3_DISTRUST_ID (trust &lt; 0).
    ///  * The informant: while unmasked (no decision flag), the informant reports every suspicious act
    ///    it witnesses. A report chimes the PA and sends the night guard to the spot, fully alert.
    ///  * The night guard is bored: outside an alert he barely looks (sight scale), so the ward is a
    ///    place you can live in, not a stealth level, until someone talks.
    /// </summary>
    public class WardWatch : MonoBehaviour
    {
        public static WardWatch Instance { get; private set; }

        [SerializeField] private WardWitness[] witnesses;
        [SerializeField] private string informantId = "KAAN";
        [SerializeField] private string decidedFlag = "F3_DECIDED";
        [SerializeField] private string reportsCounter = "F3_REPORTS";
        [SerializeField] private GuardAI guard;
        [SerializeField] private float boredSight = 0.25f;
        [SerializeField] private float alertSeconds = 25f;
        [SerializeField] private AudioSource pa;
        [SerializeField] private AudioClip chime;

        private float alertUntil = -1f;

        public IReadOnlyList<WardWitness> Witnesses => witnesses;
        public bool GuardAlert => Time.time < alertUntil;
        public static string TrustCounter(string id) => "F3_TRUST_" + id;
        public static string TrustFlag(string id) => "F3_TRUST_" + id;
        public static string DistrustFlag(string id) => "F3_DISTRUST_" + id;

        public void Configure(WardWitness[] all, string informant, GuardAI nightGuard, AudioSource source, AudioClip paChime)
        {
            witnesses = all; informantId = informant; guard = nightGuard; pa = source; chime = paChime;
        }

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; StoryEvents.Raised -= OnStoryEvent; }
        private void Start() => StoryEvents.Raised += OnStoryEvent;

        private void Update()
        {
            if (guard != null) guard.SightScale = GuardAlert ? 1f : boredSight;
        }

        /// <summary>Is anyone looking at the player right now? (Shown in the search prompt.)</summary>
        public WardWitness Watcher()
        {
            if (witnesses == null) return null;
            foreach (WardWitness w in witnesses)
                if (w != null && w.SeesPlayer()) return w;
            return null;
        }

        /// <summary>
        /// The player just did something suspicious (opened a locker, fished in the dryer).
        /// <paramref name="ownerId"/> is whose belongings they were (may be empty).
        /// Returns true if anyone saw it.
        /// </summary>
        public bool ReportSuspicious(Vector3 where, string ownerId, string what)
        {
            bool seen = false;
            var p = ProgressionManager.Instance;
            foreach (WardWitness w in witnesses)
            {
                if (w == null || !w.SeesPlayer()) continue;
                seen = true;
                if (w.Id == informantId && !p.HasFlag(decidedFlag))
                {
                    p.IncrementCounter(reportsCounter);
                    alertUntil = Time.time + alertSeconds;
                    if (pa != null && chime != null) pa.PlayOneShot(chime);
                    if (guard != null) guard.ReceiveAlert(PlayerController.Instance.transform.position);
                    HUDController.Notify("Hoparlör: \"Koğuş üç, yerinde kal. Nöbetçi geliyor.\"\n<size=80%>Biri seni " + what + " görüp haber verdi.</size>");
                }
                else if (w.Id != informantId)
                {
                    // Getting caught by an honest inmate costs trust (more if it was their own things).
                    AddTrust(w.Id, w.Id == ownerId ? -2 : -1);
                    HUDController.Notify(w.DisplayName + " seni " + what + " gördü. Güveni azaldı.");
                }
            }
            return seen;
        }

        public void AddTrust(string id, int delta)
        {
            var p = ProgressionManager.Instance;
            int v = p.AddCounter(TrustCounter(id), delta);
            SyncTrustFlags(id, v);
        }

        public int Trust(string id) => ProgressionManager.Instance.GetCounter(TrustCounter(id));

        private static void SyncTrustFlags(string id, int v)
        {
            var p = ProgressionManager.Instance;
            if (v >= 1) p.SetFlag(TrustFlag(id)); else p.ClearFlag(TrustFlag(id));
            if (v < 0) p.SetFlag(DistrustFlag(id)); else p.ClearFlag(DistrustFlag(id));
        }

        private void OnStoryEvent(string evt)
        {
            if (evt.StartsWith("TRUST+")) AddTrust(evt.Substring(6), 1);
            else if (evt.StartsWith("TRUST-")) AddTrust(evt.Substring(6), -1);
        }
    }
}
