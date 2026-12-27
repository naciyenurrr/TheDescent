using TheDescent.Audio;
using TheDescent.Interaction;
using TheDescent.Player;
using TheDescent.Puzzles;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 5, the Vine: one plant that has grown under the whole greenhouse. It never leaves its place and neither
    /// sees nor hears. It feels steps in the SOIL: running shakes the ground most, crouching least, standing still not
    /// at all. The stone paths carry nothing.
    ///
    /// The more it feels, the higher its shoots rise around the player's feet (the warning is in the world, not only on
    /// the HUD). Full bar: it winds around the leg and the player has to tear free by pressing Interact again and again.
    /// Steam burns it: while a pipe is burst, and for a while after, it hides deep in the ground.
    /// </summary>
    public class CreepingVine : FloorThreat
    {
        [SerializeField] private LineRenderer[] shoots;
        [SerializeField] private Transform[] petals;
        [SerializeField] private Light heartGlow;
        [SerializeField] private SteamCloud steam;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip creepClip, grabClip, tearClip;

        [Header("Seconds on the soil until it strikes")]
        [SerializeField] private float running = 1.8f;
        [SerializeField] private float walking = 5f, crouching = 15f;
        [Tooltip("What a jump adds.")]
        [SerializeField] private float landing = 0.3f;
        [SerializeField] private float calmOnStone = 0.28f, calmStandingStill = 0.14f;

        [Header("Struggle")]
        [SerializeField] private int pullsToTear = 9;
        [SerializeField] private float secondsToTear = 6f;
        [SerializeField] private float steamFear = 20f;

        private const int Joints = 12;
        private struct Shoot { public Vector3 root; public float height, phase, lean; }
        private Shoot[] state;
        private readonly Vector3[] points = new Vector3[Joints];
        private Vector3 heldAt;
        private float struggleLeft, calmUntil, nextCreep, bloom;
        private int pulls;
        private bool warned, listening, steaming;
        private float felt;

        public bool Holding { get; private set; }
        public int Pulls => pulls;
        public bool Hiding => Time.time < calmUntil && !Holding;
        public bool OnSoil { get; private set; }

        public override float Level => Holding ? 1f - struggleLeft / secondsToTear : felt;
        public override bool Hunting => Holding;
        public override string Label => Holding ? "SARMAŞIK BACAĞINA DOLANDI" : "TOPRAK SENİ HİSSEDİYOR";
        public override string Hint => Holding ? HoldHints[Mathf.Min(pulls, HoldHints.Length - 1)] : "taş yola çık · dur ya da eğil";
        private string[] HoldHints;

        public void Configure(LineRenderer[] lines, Transform[] flower, Light glow, SteamCloud cloud, AudioSource audio, AudioClip creep, AudioClip grab, AudioClip tear)
        {
            shoots = lines; petals = flower; heartGlow = glow; steam = cloud; source = audio; creepClip = creep; grabClip = grab; tearClip = tear;
        }

        private void Awake()
        {
            state = new Shoot[shoots.Length];
            for (int i = 0; i < shoots.Length; i++) { state[i].phase = i * 1.7f; shoots[i].positionCount = Joints; shoots[i].enabled = false; }
            HoldHints = new string[pullsToTear + 1];
            for (int i = 0; i <= pullsToTear; i++) HoldHints[i] = $"<b>[E]</b> art arda bas, kurtul  <b><color=#E8C170>{new string('|', i)}</color><color=#FFFFFF50>{new string('|', pullsToTear - i)}</color></b>";
        }

        /// <summary>From the first frame on: the player may wake up after this floor does.</summary>
        private void Listen()
        {
            listening = true;
            Player.Landed += OnLanded;
            Player.Input.InteractPressed += Pull;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (!listening || Player == null) return;
            listening = false;
            if (Holding) Release();
            Player.Landed -= OnLanded;
            Player.Input.InteractPressed -= Pull;
        }

        public override void ResetThreat() { if (Holding) Release(); felt = 0f; }

        private void OnLanded(float _) { if (OnSoil && !Hiding && !Grace) felt = Mathf.Min(1f, felt + landing); }

        private void Update()
        {
            if (Player == null) return;
            if (!listening) Listen();
            Animate(Time.deltaTime);
            if (!Playing) return;
            float dt = Time.deltaTime;

            bool active = steam != null && steam.Active;
            if (active && !steaming) HUDController.Notify("Buhar toprağa işliyor. Sarmaşık köklerini geri çekti.");
            steaming = active;
            if (active)
            {
                calmUntil = Time.time + steamFear;
                if (Holding) Release();
                felt = 0f;
            }

            if (Holding) { TickStruggle(dt); return; }

            OnSoil = SurfaceAudio.Instance != null && SurfaceAudio.Instance.SurfaceAt(Player.transform.position) == FloorSurface.Soil;
            bool moving = Player.CurrentSpeed > 0.35f && Player.IsGrounded;
            if (Hiding || Grace) felt = Mathf.Max(0f, felt - dt);
            else if (OnSoil && moving) felt += dt / (Player.IsCrouching ? crouching : Player.IsRunning ? running : walking);
            else felt = Mathf.Max(0f, felt - dt * (OnSoil ? calmStandingStill : calmOnStone));

            if (OnSoil && moving && !warned && !Hiding)
            {
                warned = true;
                HUDController.Notify("Ayağının altında toprak kıpırdadı. Sarmaşık adımları hisseder: taş yolda kal, toprakta eğil ve ara ver.");
            }
            if (felt > 0.2f && Time.time > nextCreep)
            {
                nextCreep = Time.time + Mathf.Lerp(2.2f, 0.8f, felt);
                source.transform.position = Player.transform.position;
                source.PlayOneShot(creepClip, 0.3f + 0.6f * felt);
            }
            if (felt >= 1f) Grab();
        }

        // ------------------------------------------------------------------ the grip

        private void Grab()
        {
            Holding = true; pulls = 0; struggleLeft = secondsToTear; felt = 1f;
            heldAt = Player.transform.position;
            Player.Rooted = true;
            Player.GetComponent<PlayerInteractor>().Suspended = true; // the same key must not open something meanwhile
            source.transform.position = heldAt;
            source.PlayOneShot(grabClip);
        }

        private void Pull()
        {
            if (!Holding || !Playing) return;
            pulls++;
            source.PlayOneShot(tearClip, 0.6f);
            if (pulls < pullsToTear) return;
            Release();
            HUDController.Notify("Kurtuldun. Kökler bir süre çekildi: taş yola dön.");
        }

        private void TickStruggle(float dt)
        {
            struggleLeft -= dt;
            if (struggleLeft > 0f) return;
            Release();
            CaptureManager.Instance.Take("Kökler seni ağır ağır toprağa çekti. Ağzında toprak ve nane tadıyla uyandın.");
        }

        private void Release()
        {
            Holding = false; felt = 0.1f; calmUntil = Time.time + 4f;
            Player.Rooted = false;
            Player.GetComponent<PlayerInteractor>().Suspended = false;
        }

        // ------------------------------------------------------------------ what it looks like

        private void Animate(float dt)
        {
            Vector3 feet = Player.transform.position;
            for (int i = 0; i < shoots.Length; i++)
            {
                ref Shoot s = ref state[i];
                float want = Holding ? 1.15f : OnSoil && felt > 0.12f ? Mathf.Lerp(0.15f, 1.25f, felt) : 0f;
                float away = new Vector2(s.root.x - feet.x, s.root.z - feet.z).magnitude;
                if (!Holding && away > 2f) want = 0f;
                s.height = Mathf.MoveTowards(s.height, want, dt * (Holding ? 4f : 0.9f));
                if (s.height <= 0.01f)
                {
                    shoots[i].enabled = false;
                    if (want > 0f || (OnSoil && felt > 0.12f)) Plant(ref s, i, feet);
                    continue;
                }
                shoots[i].enabled = true;
                Draw(shoots[i], ref s, i, feet);
            }
            // The flower on the trunk opens as the ground tells it more.
            bloom = Mathf.MoveTowards(bloom, Hiding ? 0f : Level, dt * 0.8f);
            for (int i = 0; i < petals.Length; i++)
                petals[i].localRotation = Quaternion.Euler(0f, i * 360f / petals.Length, 0f) * Quaternion.Euler(Mathf.Lerp(8f, 74f, bloom) + Mathf.Sin(Time.time * 1.2f + i) * 3f, 0f, 0f);
            heartGlow.intensity = Mathf.Lerp(0.6f, 5f, bloom);
        }

        /// <summary>The next shoot comes up beside the feet, only where there is soil.</summary>
        private void Plant(ref Shoot s, int i, Vector3 feet)
        {
            float a = i * 6.283f / shoots.Length + Random.Range(-0.5f, 0.5f);
            Vector3 p = feet + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(0.55f, 1.15f);
            if (SurfaceAudio.Instance.SurfaceAt(p) != FloorSurface.Soil) return;
            s.root = p; s.height = 0.02f; s.lean = Random.Range(0.3f, 0.7f);
        }

        private void Draw(LineRenderer line, ref Shoot s, int i, Vector3 feet)
        {
            Vector3 toFeet = feet - s.root; toFeet.y = 0f;
            Vector3 dir = toFeet.normalized, side = new Vector3(-dir.z, 0f, dir.x);
            for (int k = 0; k < Joints; k++)
            {
                float h = k / (Joints - 1f);
                Vector3 p;
                if (Holding && h > 0.3f)
                {
                    // Wound around the leg: a rising spiral.
                    float w = (h - 0.3f) / 0.7f, turn = i * 6.283f / shoots.Length + w * 7f + Mathf.Sin(Time.time * 6f) * 0.12f;
                    p = heldAt + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * Mathf.Lerp(0.3f, 0.2f, w) + Vector3.up * (0.08f + w * (0.45f + 0.12f * i));
                    p = Vector3.Lerp(s.root, p, Mathf.Clamp01(s.height));
                }
                else
                {
                    float sway = Mathf.Sin(Time.time * 1.9f + s.phase + h * 3f) * 0.13f * h;
                    p = s.root + Vector3.up * (s.height * Mathf.Sin(h * 1.75f)) + dir * (s.lean * h * h * s.height) + side * sway;
                }
                points[k] = p;
            }
            line.SetPositions(points);
        }
    }
}
