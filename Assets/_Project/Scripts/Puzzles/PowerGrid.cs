using System;
using System.Text;
using TheDescent.AI;
using TheDescent.Core;
using TheDescent.UI;
using TMPro;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// Floor 4 power distribution. Generators feed one bus; consumers (lights, boiler-room door,
    /// ventilation, elevator) draw from it through the switch panel. Switching on more load than the
    /// running generators give trips the bus (blackout for a few seconds + a loud bang).
    ///
    /// The third generator can only be synchronised onto an EMPTY bus: the player pulls the main
    /// breaker (everything stops for <see cref="mainOffSeconds"/>, then the breaker re-arms itself),
    /// walks to the boiler room in the dark and cranks it. While the generators run their hum masks
    /// footsteps for the floor's guard; when they stop, the guard hears everything.
    ///
    /// Progress lives in flags (door opened, G3 online, elevator powered) so saves restore it.
    /// Switch positions themselves are not saved: after a load they are rebuilt from the flags.
    /// </summary>
    public class PowerGrid : MonoBehaviour
    {
        public const int Lights = 0, Door = 1, Vent = 2, Lift = 3;
        public enum BusState { Running, Tripped, MainOff }

        [Serializable]
        public class Generator
        {
            public string label = "G1";
            public int capacity = 2;
            public bool online = true;
            public Transform rotor;
            public AudioSource hum;
            public Renderer lamp;
            [NonSerialized] public float speed;
        }

        [Serializable]
        public class Consumer
        {
            public string label = "Işıklar";
            public int load = 1;
            public bool on;
            public Renderer lamp;
        }

        [SerializeField] private Generator[] generators = new Generator[0];
        [SerializeField] private Consumer[] consumers = new Consumer[0];

        [Header("What the consumers drive")]
        [SerializeField] private Light[] hallLights = new Light[0];
        [SerializeField] private Renderer[] lampFixtures = new Renderer[0];
        [SerializeField] private Material fixtureOn, fixtureOff;
        [SerializeField] private SlidingDoor boilerDoor;
        [SerializeField] private SteamCloud boilerSteam;

        [Header("Panel")]
        [SerializeField] private TMP_Text readout;
        [SerializeField] private Material indicatorOn, indicatorOff, indicatorFault;
        [SerializeField] private Transform panelPoint;
        [SerializeField] private Transform breakerPoint;

        [Header("Timing")]
        [SerializeField] private float tripSeconds = 8f;
        [SerializeField] private float mainOffSeconds = 30f;

        [Header("Guards on this floor")]
        [SerializeField] private GuardAI[] guards = new GuardAI[0];
        [SerializeField] private float maskedHearing = 0.15f;   // generators running
        [SerializeField] private float silentHearing = 1.3f;    // everything stopped
        [SerializeField] private float darkSight = 0.45f;

        [Header("Audio")]
        [SerializeField] private AudioSource sfx;
        [SerializeField] private AudioClip switchClip, overloadClip, powerDownClip, powerUpClip, syncClip;

        [Header("Flags")]
        [SerializeField] private string boilerOpenFlag = "F4_BOILER_OPEN";
        [SerializeField] private string g3Flag = "F4_G3_ONLINE";
        [SerializeField] private string liftFlag = "F4_LIFT_POWERED";
        [SerializeField] private string blackoutCounter = "F4_BLACKOUTS";

        private float busUntil;
        private int shownKey = int.MinValue;
        private readonly StringBuilder sb = new StringBuilder(128);

        public BusState Bus { get; private set; } = BusState.Running;
        public int Capacity
        {
            get
            {
                if (Bus != BusState.Running) return 0;
                int c = 0;
                foreach (Generator g in generators) if (g.online) c += g.capacity;
                return c;
            }
        }
        public int Load
        {
            get { int l = 0; foreach (Consumer c in consumers) if (c.on) l += c.load; return l; }
        }
        public bool IsOn(int i) => consumers[i].on;
        public bool Powered(int i) => Bus == BusState.Running && consumers[i].on;
        public Consumer GetConsumer(int i) => consumers[i];
        public Generator GetGenerator(int i) => generators[i];
        public bool G3Online => generators.Length > 2 && generators[2].online;
        public float SecondsLeft => Bus == BusState.Running ? 0f : Mathf.Max(0f, busUntil - Time.time);
        public bool BoilerBlocked => boilerSteam != null && boilerSteam.Active;

        public void Configure(Generator[] gens, Consumer[] cons, Light[] lights, Renderer[] fixtures, Material fixOn, Material fixOff,
            SlidingDoor door, SteamCloud steam, TMP_Text text, Material indOn, Material indOff, Material indFault,
            Transform panel, Transform breaker, GuardAI[] floorGuards, AudioSource source,
            AudioClip sw, AudioClip overload, AudioClip down, AudioClip up, AudioClip sync)
        {
            generators = gens; consumers = cons; hallLights = lights; lampFixtures = fixtures; fixtureOn = fixOn; fixtureOff = fixOff;
            boilerDoor = door; boilerSteam = steam; readout = text; indicatorOn = indOn; indicatorOff = indOff; indicatorFault = indFault;
            panelPoint = panel; breakerPoint = breaker; guards = floorGuards; sfx = source;
            switchClip = sw; overloadClip = overload; powerDownClip = down; powerUpClip = up; syncClip = sync;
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

        /// <summary>Rebuild the switch positions from the saved progress.</summary>
        private void Sync()
        {
            var p = ProgressionManager.Instance;
            if (generators.Length > 2) generators[2].online = p.HasFlag(g3Flag);
            if (p.HasFlag(liftFlag))
            {
                for (int i = 0; i < consumers.Length; i++) consumers[i].on = i == Lift;
            }
            if (p.HasFlag(boilerOpenFlag) && boilerDoor != null && !boilerDoor.IsOpen) boilerDoor.Open();
            Bus = BusState.Running;
            foreach (Generator g in generators) g.speed = g.online ? 1f : 0f;
            Apply();
        }

        // ------------------------------------------------------------------ player actions

        public void Toggle(int i)
        {
            Consumer c = consumers[i];
            if (Bus != BusState.Running)
            {
                HUDController.Notify(Bus == BusState.MainOff ? "Hat enerjisiz: ana şalter inik." : "Sigorta atık. Hat birazdan kendini kuracak.");
                return;
            }
            if (!c.on && Load + c.load > Capacity)
            {
                Trip(c);
                return;
            }
            c.on = !c.on;
            Play(switchClip, 0.9f);
            Apply();

            var p = ProgressionManager.Instance;
            if (i == Door && c.on && !p.HasFlag(boilerOpenFlag))
            {
                p.SetFlag(boilerOpenFlag);
                HUDController.Notify("Kazan dairesinin kilidi açıldı." + (consumers[Vent].on ? "" : " İçerisi buhar dolu: havalandırma kapalı."));
            }
            if (i == Lift && c.on && !p.HasFlag(liftFlag))
            {
                p.SetFlag(liftFlag);
                HUDController.Notify("Asansör motoru çalıştı. Işıklar söndü.");
            }
        }

        private void Trip(Consumer attempted)
        {
            Bus = BusState.Tripped;
            busUntil = Time.time + tripSeconds;
            Play(overloadClip, 1f);
            ProgressionManager.Instance.IncrementCounter(blackoutCounter);
            if (panelPoint != null) NoiseSystem.Emit(panelPoint.position, 35f, NoiseKind.Alarm);
            HUDController.Notify($"Aşırı yük! {attempted.label} {attempted.load} birim ister, hatta {Capacity} birim var. Sigorta attı.");
            Apply();
        }

        /// <summary>Main breaker lever: pull to empty the bus, pull again (or wait) to re-arm it.</summary>
        public void PullMainBreaker()
        {
            if (Bus == BusState.Running)
            {
                Bus = BusState.MainOff;
                busUntil = Time.time + mainOffSeconds;
                Play(powerDownClip, 1f);
                ProgressionManager.Instance.IncrementCounter(blackoutCounter);
                // The lever's bang carries across the whole floor: the guard comes to look.
                if (breakerPoint != null) NoiseSystem.Emit(breakerPoint.position, 45f, NoiseKind.Object);
                HUDController.Notify($"Ana şalter indi. Makineler sustu: {mainOffSeconds:0} saniye. Zeminde akım kalmadı: şimdi geç.");
                Apply();
            }
            else if (Bus == BusState.MainOff) Restore();
        }

        /// <summary>The G3 start crank in the boiler room. Only works on an empty bus.</summary>
        public bool TrySyncG3()
        {
            if (generators.Length < 3) return false;
            if (generators[2].online) { HUDController.Notify("G3 zaten hatta."); return false; }
            if (Bus == BusState.Running)
            {
                Play(switchClip, 0.6f);
                HUDController.Notify("Hat dolu: G3 senkron olamıyor. Önce ana şalteri indir.");
                return false;
            }
            generators[2].online = true;
            ProgressionManager.Instance.SetFlag(g3Flag);
            Play(syncClip, 1f);
            HUDController.Notify("G3 boş hatta senkronlandı. Ana şalter kalkınca 6 birim olacak.");
            Apply();
            return true;
        }

        /// <summary>The hall is dark because the light switch is off, and the bus could carry it.
        /// Never true once the elevator has power: then the dark is the solution.</summary>
        public bool LightsNeedRepair => Bus == BusState.Running && !consumers[Lights].on && !consumers[Lift].on &&
            Load + consumers[Lights].load <= Capacity && !ProgressionManager.Instance.HasFlag(liftFlag);

        /// <summary>The Boilerman puts the light switch back.</summary>
        public void RestoreLights()
        {
            if (!LightsNeedRepair) return;
            consumers[Lights].on = true;
            Play(switchClip, 0.9f);
            Apply();
        }

        private void Restore()
        {
            Bus = BusState.Running;
            Play(powerUpClip, 1f);
            // A load that no longer fits (cannot normally happen) is dropped rather than tripping again.
            for (int i = consumers.Length - 1; i >= 0 && Load > Capacity; i--) consumers[i].on = false;
            Apply();
        }

        // ------------------------------------------------------------------ runtime

        private void Update()
        {
            if (Bus != BusState.Running && Time.time >= busUntil) Restore();

            bool running = Bus == BusState.Running;
            foreach (Generator g in generators)
            {
                float target = running && g.online ? 1f : 0f;
                // Spin-down is slower than spin-up: big flywheels.
                g.speed = Mathf.MoveTowards(g.speed, target, Time.deltaTime * (target > g.speed ? 0.6f : 0.35f));
                if (g.rotor != null && g.speed > 0f) g.rotor.Rotate(0f, 0f, 540f * g.speed * Time.deltaTime, Space.Self);
                if (g.hum != null)
                {
                    g.hum.volume = 0.55f * g.speed;
                    g.hum.pitch = 0.6f + 0.4f * g.speed;
                    if (g.speed > 0.01f && !g.hum.isPlaying) g.hum.Play();
                    else if (g.speed <= 0.01f && g.hum.isPlaying) g.hum.Stop();
                }
            }

            // Masking follows what the player hears: the hum fades as the flywheels slow.
            float hum = 0f;
            foreach (Generator g in generators) hum = Mathf.Max(hum, g.speed);
            float hearing = Mathf.Lerp(silentHearing, maskedHearing, hum);
            float sight = Powered(Lights) ? 1f : darkSight;
            foreach (GuardAI guard in guards)
            {
                if (guard == null) continue;
                guard.FootstepHearingScale = hearing;
                guard.SightScale = sight;
            }

            RefreshReadout();
        }

        private void Apply()
        {
            bool lightsOn = Powered(Lights);
            foreach (Light l in hallLights) if (l != null) l.enabled = lightsOn;
            foreach (Renderer r in lampFixtures) if (r != null) r.sharedMaterial = lightsOn ? fixtureOn : fixtureOff;

            // The door is latched once opened: it does not close again when its power is cut.
            if (Powered(Door) && boilerDoor != null && !boilerDoor.IsOpen) boilerDoor.Open();
            // Ventilation fans clear the boiler room; they spin down slowly, so a short blackout does not refill it.
            if (boilerSteam != null) boilerSteam.SetContinuous(!consumers[Vent].on);

            for (int i = 0; i < consumers.Length; i++)
                if (consumers[i].lamp != null) consumers[i].lamp.sharedMaterial = Powered(i) ? indicatorOn : consumers[i].on ? indicatorFault : indicatorOff;
            foreach (Generator g in generators)
                if (g.lamp != null) g.lamp.sharedMaterial = !g.online ? indicatorFault : Bus == BusState.Running ? indicatorOn : indicatorOff;

            shownKey = int.MinValue;
            RefreshReadout();
        }

        private void RefreshReadout()
        {
            if (readout == null) return;
            int secs = Mathf.CeilToInt(SecondsLeft);
            int key = (int)Bus * 100000 + Load * 1000 + Capacity * 10 + (Bus == BusState.Running ? 0 : secs * 1000000);
            if (key == shownKey) return;
            shownKey = key;
            sb.Clear();
            if (Bus == BusState.Running)
            {
                bool full = Load == Capacity;
                sb.Append("YÜK  ").Append(Load).Append(" / ").Append(Capacity).Append(" birim");
                if (full) sb.Append("\n<size=70%><color=#E0A33A>hat tam dolu</color></size>");
            }
            else if (Bus == BusState.Tripped)
                sb.Append("<color=#E0735A>SİGORTA ATTI</color>\n<size=70%>yeniden kurulma: ").Append(secs).Append(" sn</size>");
            else
                sb.Append("<color=#E0735A>ANA ŞALTER İNİK</color>\n<size=70%>otomatik kurulma: ").Append(secs).Append(" sn</size>");
            readout.SetText(sb);
        }

        private void Play(AudioClip clip, float volume)
        {
            if (sfx != null && clip != null) sfx.PlayOneShot(clip, volume);
        }
    }
}
