using TheDescent.Puzzles;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 4, the Current: the generators leak into the hall's metal floor. It is not alive, it cannot be fooled and
    /// it does not hunt. It follows a rhythm: the floor is divided into strips, and the charge runs through them in
    /// threes, like a wave. A strip glows amber before it is live, so whoever watches can walk behind the wave.
    ///
    /// Rubber mats insulate. No voltage on the bus (main breaker down, fuse blown) = no current in the floor.
    /// A strike throws the player back; the third one in a short time is too much.
    /// </summary>
    public class LiveFloor : FloorThreat
    {
        public enum StripState { Dead, Warning, Live }

        [SerializeField] private PowerGrid grid;
        [Tooltip("Local x/z of the metal floor: min corner and max corner. Strip 0 lies at max z (the entrance).")]
        [SerializeField] private Vector2 min = new Vector2(-16f, -30f), max = new Vector2(16f, -9.8f);
        [SerializeField] private int strips = 8;
        [Tooltip("Rubber mats: x, z, width, depth (local).")]
        [SerializeField] private Rect[] mats = new Rect[0];
        [Tooltip("Lamps set into the floor, one per strip.")]
        [SerializeField] private Renderer[] markers;
        [Tooltip("Arcs, the same number for every strip.")]
        [SerializeField] private LineRenderer[] arcs;
        [SerializeField] private Light[] flashes;
        [SerializeField] private AudioSource buzz, hit;
        [SerializeField] private AudioClip tickClip, zapClip;

        [Header("Rhythm")]
        [SerializeField] private float beat = 1.3f;
        [Range(0.3f, 1f)] [SerializeField] private float liveShare = 0.6f;
        [Range(0.2f, 1f)] [SerializeField] private float warnShare = 0.6f;

        [Header("Strike")]
        [SerializeField] private float charge = 0.4f;
        [SerializeField] private float fade = 0.02f;
        [SerializeField] private float throwSpeed = 7.5f;

        private const int Wave = 3, Joints = 16;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Amber = new Color(1f, 0.55f, 0.12f), Blue = new Color(0.55f, 0.8f, 1f), Off = new Color(0.05f, 0.05f, 0.06f);

        private MaterialPropertyBlock tint;
        private readonly Vector3[] points = new Vector3[Joints];
        private float clock, dose, safeUntil, nextJag, flash;
        private int lastStep = -1;
        private bool warned;

        public float Dose => dose;
        public int Strikes { get; private set; }
        public int Strips => strips;
        public bool Charged => grid == null || grid.Capacity > 0;

        public override float Level => Mathf.Clamp01(dose);
        public override bool Hunting => dose > 0.75f;
        public override string Label => dose > 0.75f ? "BİR DAHA ÇARPILMA" : "ÇARPILDIN";
        public override string Hint => "sarı yanan şeride basma · siyah paspas yalıtır";

        public void Configure(PowerGrid power, Rect[] rubber, Renderer[] lamps, LineRenderer[] lightning, Light[] lights, AudioSource hum, AudioSource strike, AudioClip tick, AudioClip zap)
        {
            grid = power; mats = rubber; markers = lamps; arcs = lightning; flashes = lights; buzz = hum; hit = strike; tickClip = tick; zapClip = zap;
        }

        private void Awake()
        {
            tint = new MaterialPropertyBlock();
            foreach (LineRenderer a in arcs) { a.positionCount = Joints; a.enabled = false; }
        }

        public override void ResetThreat() { dose = 0f; safeUntil = Time.time + 2f; }

        private float Depth => (max.y - min.y) / strips;

        /// <summary>What a strip is doing at this moment.</summary>
        public StripState StateOf(int strip)
        {
            if (!Charged) return StripState.Dead;
            float t = clock / beat, part = t - Mathf.Floor(t);
            int step = (int)Mathf.Floor(t) % Wave;
            if (strip % Wave == step) return part < liveShare ? StripState.Live : StripState.Dead;
            return strip % Wave == (step + 1) % Wave && part > 1f - warnShare ? StripState.Warning : StripState.Dead;
        }

        /// <summary>The strip under a world position, or -1 (another room, a mat, on top of something).</summary>
        public int StripAt(Vector3 world)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            if (p.x < min.x || p.x > max.x || p.z < min.y || p.z > max.y || p.y > 0.3f || p.y < -0.5f) return -1;
            foreach (Rect m in mats) if (Mathf.Abs(p.x - m.x) < m.width * 0.5f && Mathf.Abs(p.z - m.y) < m.height * 0.5f) return -1;
            return Mathf.Clamp((int)((max.y - p.z) / Depth), 0, strips - 1);
        }

        private bool InHall(Vector3 world)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            return p.x > min.x && p.x < max.x && p.z > min.y && p.z < max.y && Mathf.Abs(p.y) < 4f;
        }

        private void Update()
        {
            if (Player == null) return;
            bool playing = Playing;
            if (playing) clock += Time.deltaTime;
            bool charged = Charged, inHall = InHall(Player.transform.position);
            Show(charged);
            if (!playing) { buzz.volume = 0f; return; }

            dose = Mathf.Max(0f, dose - fade * Time.deltaTime);
            int step = (int)(clock / beat);
            if (step != lastStep) { lastStep = step; if (charged && inHall) hit.PlayOneShot(tickClip, 0.35f); }
            if (!charged || !inHall) return;
            if (!warned)
            {
                warned = true;
                HUDController.Notify("Metal zemin akım taşıyor. Şeritler sarı yanınca çarpar: dalganın arkasından yürü, siyah paspaslarda bekle.");
            }
            int strip = StripAt(Player.transform.position);
            if (strip < 0 || Time.time < safeUntil || Grace || !Player.IsGrounded || StateOf(strip) != StripState.Live) return;
            Strike(strip);
        }

        private void Strike(int strip)
        {
            Strikes++;
            dose += charge;
            safeUntil = Time.time + 1.7f;
            flash = 1f;
            hit.transform.position = Player.transform.position;
            hit.PlayOneShot(zapClip);
            if (dose >= 1f)
            {
                CaptureManager.Instance.Take("Akım üçüncü kez geçti içinden. Makine senin için bir an bile yavaşlamadı.");
                return;
            }
            // Thrown onto the strip the wave has just left: it stays dead the longest.
            Vector3 back = transform.TransformDirection(strip > 0 ? Vector3.forward : Vector3.back);
            Player.Shove(back * throwSpeed, 0.32f);
            HUDController.Notify("Akım çarptı ve seni geri attı. Sarı yanan şeride basma.");
        }

        // ------------------------------------------------------------------ what it looks like

        private void Show(bool charged)
        {
            Vector3 player = transform.InverseTransformPoint(Player.transform.position);
            bool jag = Time.time >= nextJag;
            if (jag) nextJag = Time.time + 0.05f;
            int perStrip = arcs.Length / strips, light = 0;
            float loudest = 0f;
            for (int i = 0; i < strips; i++)
            {
                StripState s = StateOf(i);
                Color c = s == StripState.Live ? Blue * 5f : s == StripState.Warning ? Amber * (2f + 1.5f * Mathf.Sin(Time.time * 40f)) : Off;
                tint.SetColor(BaseColor, s == StripState.Dead ? Off : Color.black); tint.SetColor(Emission, c);
                markers[i].SetPropertyBlock(tint);
                float z = max.y - (i + 0.5f) * Depth;
                for (int k = 0; k < perStrip; k++)
                {
                    LineRenderer a = arcs[i * perStrip + k];
                    if (a.enabled != (s == StripState.Live)) a.enabled = s == StripState.Live;
                    if (s == StripState.Live && jag) Jag(a, z, player.x, k);
                }
                if (s != StripState.Live) continue;
                loudest = Mathf.Max(loudest, 1f - Mathf.Abs(player.z - z) / 12f);
                if (light >= flashes.Length) continue;
                flashes[light].transform.localPosition = new Vector3(Mathf.Clamp(player.x, min.x + 2f, max.x - 2f), 0.7f, z);
                flashes[light++].intensity = 7f * Random.Range(0.6f, 1f) + flash * 30f;
            }
            for (; light < flashes.Length; light++) flashes[light].intensity = 0f;
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
            buzz.volume = charged && InHall(Player.transform.position) ? Mathf.Lerp(buzz.volume, 0.08f + 0.5f * loudest, 12f * Time.deltaTime) : 0f;
        }

        /// <summary>A crooked line across the strip. The arcs gather around the player so that they are seen where it matters.</summary>
        private void Jag(LineRenderer line, float z, float centre, int k)
        {
            float half = 5.5f, from = Mathf.Clamp(centre + (k - 1) * half * 1.4f + Random.Range(-1f, 1f), min.x + half, max.x - half) - half;
            for (int j = 0; j < Joints; j++)
            {
                float t = j / (Joints - 1f), rough = Mathf.Sin(t * Mathf.PI);
                points[j] = new Vector3(from + t * half * 2f, 0.05f + Random.value * 0.22f * rough, z + Random.Range(-0.5f, 0.5f) * Depth * rough);
            }
            line.SetPositions(points);
        }
    }
}
