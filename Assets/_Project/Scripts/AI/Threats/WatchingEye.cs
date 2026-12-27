using TheDescent.Core;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 6, the Eye: a camera robot that runs along a rail under the yard's ceiling. It is deaf. It only sees what
    /// its cone of light touches, so the player can always read where it is looking, and walls really hide.
    ///
    ///   Patrol ──(player in the light)──► bar fills ──(full)──► Lockdown: alarm, the yard door drops, the Eye hurries
    ///   along the rail and tries to hold the player in the light. Held long enough = caught.
    ///   Out of the light long enough = the door opens and it goes back to its round.
    ///
    /// The signal lamp (<see cref="EyeDecoy"/>) draws its look into a corner. Once the cameras loop
    /// (<see cref="blindFlag"/>) it sees yesterday's yard and is harmless.
    /// </summary>
    public class WatchingEye : FloorThreat
    {
        public enum Mode { Patrol, Decoyed, Lockdown, Blind }

        [Header("Parts")]
        [SerializeField] private Transform carriage;
        [Tooltip("Looks along +z.")]
        [SerializeField] private Transform eyeball;
        [SerializeField] private Light beam;
        [SerializeField] private Renderer beamCone;
        [SerializeField] private Renderer shell;
        [SerializeField] private Transform doorPanel;
        [SerializeField] private AudioSource motor, voice;
        [SerializeField] private AudioClip lockClip, alarmClip, doorClip;

        [Header("Rail (closed loop, in order)")]
        [SerializeField] private Transform[] rail;
        [SerializeField] private float patrolSpeed = 1.5f, huntSpeed = 4.2f;

        [Header("Sight")]
        [SerializeField] private float halfAngle = 15f;
        [SerializeField] private float range = 17f;
        [SerializeField] private float secondsToNotice = 1.1f;
        [SerializeField] private float turnSpeed = 38f, huntTurnSpeed = 62f;
        [SerializeField] private LayerMask blockers = ~0;

        [Header("Lockdown")]
        [SerializeField] private float lockdownSeconds = 14f;
        [Tooltip("Seconds in the red light until the player is caught.")]
        [SerializeField] private float secondsToCatch = 2.6f;
        [SerializeField] private float doorDrop = 3f;
        [SerializeField] private string blindFlag;

        private static readonly Color Calm = new Color(0.8f, 0.9f, 1f), Amber = new Color(1f, 0.72f, 0.3f), Red = new Color(1f, 0.16f, 0.1f), Green = new Color(0.35f, 0.95f, 0.55f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

        private float along, length;             // metres along the rail
        private float noticed, held, lockedFor;  // notice 0..1, seconds in the red light, seconds of lockdown left
        private Vector3 lastSeen, decoyAt, doorShut;
        private float decoyUntil, swing;
        private MaterialPropertyBlock tint;

        public Mode State { get; private set; }
        /// <summary>The player is inside the cone and nothing is in between.</summary>
        public bool InLight { get; private set; }
        public Vector3 EyePosition => eyeball.position;
        public Vector3 LookDirection => eyeball.forward;
        public bool DoorShut => doorPanel.localPosition.y < doorDrop * 0.5f;

        public override float Level => State == Mode.Lockdown ? Mathf.Clamp01(held / secondsToCatch) : noticed;
        public override bool Hunting => State == Mode.Lockdown;
        public override string Label => State == Mode.Lockdown ? InLight ? "GÖZ SENİ TUTUYOR — IŞIKTAN ÇIK" : "KAPILAR KİLİTLENDİ — SAKLAN" : "GÖZ SENİ FARK EDİYOR";
        public override string Hint => "duymaz, yalnız ışığında görür · duvarın arkasına geç";

        public void Configure(Transform carriageRoot, Transform eye, Light spot, Renderer cone, Renderer body, Transform door, Transform[] railPoints,
            LayerMask sight, string blind, AudioSource motorLoop, AudioSource speaker, AudioClip locked, AudioClip alarm, AudioClip slam)
        {
            carriage = carriageRoot; eyeball = eye; beam = spot; beamCone = cone; shell = body; doorPanel = door; rail = railPoints; blockers = sight;
            blindFlag = blind; motor = motorLoop; voice = speaker; lockClip = locked; alarmClip = alarm; doorClip = slam;
        }

        private void Awake()
        {
            tint = new MaterialPropertyBlock();
            for (int i = 0; i < rail.Length; i++) length += Vector3.Distance(rail[i].position, rail[(i + 1) % rail.Length].position);
            beam.spotAngle = halfAngle * 2f; beam.innerSpotAngle = halfAngle * 1.7f;
            doorShut = doorPanel.localPosition;
            doorPanel.localPosition = doorShut + Vector3.up * doorDrop;
        }

        public override void ResetThreat()
        {
            noticed = held = lockedFor = 0f;
            State = Mode.Patrol;
            along = FarthestFrom(Player.transform.position);
        }

        /// <summary>A signal lamp flashes: worth a long look.</summary>
        public bool LookAt(Vector3 point, float seconds)
        {
            if (State == Mode.Blind || State == Mode.Lockdown) return false;
            decoyAt = point; decoyUntil = Time.time + seconds; State = Mode.Decoyed; noticed = 0f;
            return true;
        }

        /// <summary>An alarm somewhere else (wrong terminal code): lock the yard and hurry.</summary>
        public void Alarm() { if (State != Mode.Blind) { lastSeen = transform.position; Lock(); } }

        private void Lock()
        {
            State = Mode.Lockdown; lockedFor = lockdownSeconds; held = 0f; noticed = 0f;
            voice.PlayOneShot(lockClip); voice.PlayOneShot(alarmClip, 0.6f); voice.PlayOneShot(doorClip, 0.8f);
        }

        private void Update()
        {
            if (!Playing || Player == null) { motor.volume = 0f; return; }
            float dt = Time.deltaTime;
            if (State != Mode.Blind && ProgressionManager.Instance.HasFlag(blindFlag)) { State = Mode.Blind; noticed = held = 0f; }

            InLight = State != Mode.Blind && !Grace && InCone();
            if (InLight) lastSeen = Player.transform.position + Vector3.up;

            switch (State)
            {
                case Mode.Lockdown: TickLockdown(dt); break;
                case Mode.Blind: break;
                default:
                    noticed = Mathf.Clamp01(noticed + (InLight ? dt / secondsToNotice : -dt * 0.4f));
                    if (State == Mode.Decoyed && Time.time > decoyUntil) State = Mode.Patrol;
                    if (noticed >= 1f)
                    {
                        Lock();
                        HUDController.Notify("Göz seni gördü. Avlu kapısı kilitlendi: ışığından çık ve bir duvarın arkasında bekle.");
                    }
                    break;
            }

            Move(dt);
            Look(dt);
            MoveDoor(dt);
            Paint();
        }

        private void TickLockdown(float dt)
        {
            held = Mathf.Max(0f, held + (InLight ? dt : -dt * 0.5f));
            // Every glimpse keeps the alarm alive for a while.
            lockedFor = InLight ? Mathf.Max(lockedFor, 7f) : lockedFor - dt;
            if (held >= secondsToCatch)
            {
                CaptureManager.Instance.Take("Kırmızı ışık seni olduğun yere çiviledi. Son duyduğun, tavandaki motorun yaklaşan sesiydi.");
                return;
            }
            if (lockedFor > 0f) return;
            State = Mode.Patrol; held = 0f;
            voice.PlayOneShot(doorClip, 0.8f);
            HUDController.Notify("Göz seni kaybetti. Avlu kapısı açılıyor.");
        }

        private bool InCone()
        {
            Vector3 to = Player.transform.position + Vector3.up * (Player.IsCrouching ? 0.7f : 1.1f) - eyeball.position;
            return to.sqrMagnitude < range * range && Vector3.Angle(eyeball.forward, to) < halfAngle && SeesPlayer(eyeball.position, blockers);
        }

        private void Move(float dt)
        {
            float speed = patrolSpeed;
            if (State == Mode.Blind) speed = 0f;
            else if (State == Mode.Lockdown || State == Mode.Decoyed)
            {
                float target = NearestAlong(State == Mode.Lockdown ? lastSeen : decoyAt), gap = Mathf.Repeat(target - along + length * 0.5f, length) - length * 0.5f;
                speed = Mathf.Clamp(gap * 1.5f, -huntSpeed, huntSpeed);
            }
            else if (InLight) speed *= 0.35f; // it lingers on what it finds
            along = Mathf.Repeat(along + speed * dt, length);
            PointAt(along, out Vector3 p, out Vector3 dir);
            carriage.position = p;
            carriage.rotation = Quaternion.RotateTowards(carriage.rotation, Quaternion.LookRotation(dir), 160f * dt);
            motor.volume = Mathf.Lerp(motor.volume, 0.15f + 0.5f * Mathf.Abs(speed) / huntSpeed, 6f * dt);
            motor.pitch = 0.8f + 0.5f * Mathf.Abs(speed) / huntSpeed;
        }

        private void Look(float dt)
        {
            Vector3 target;
            float turn = turnSpeed;
            swing += dt;
            if (State == Mode.Blind) target = eyeball.position + carriage.forward * 0.4f + Vector3.down;
            else if (State == Mode.Decoyed) target = decoyAt;
            else if (State == Mode.Lockdown)
            {
                turn = huntTurnSpeed;
                Vector3 around = InLight ? Vector3.zero : new Vector3(Mathf.Sin(swing * 1.7f), 0f, Mathf.Cos(swing * 1.3f)) * Mathf.Min(4f, (7f - Mathf.Min(7f, lockedFor)) + 1f);
                target = lastSeen + around;
            }
            else if (InLight && noticed > 0.35f) { target = lastSeen; turn *= 0.55f; } // it follows, but slowly: there is time to step out
            else
            {
                // The round: a spot on the ground ahead that wanders from side to side.
                Vector3 floor = carriage.position + carriage.forward * 3.4f + carriage.right * (Mathf.Sin(swing * 0.75f) * 5.2f);
                target = new Vector3(floor.x, transform.position.y, floor.z);
            }
            eyeball.rotation = Quaternion.RotateTowards(eyeball.rotation, Quaternion.LookRotation(target - eyeball.position), turn * dt);
        }

        private void MoveDoor(float dt)
        {
            Vector3 p = doorPanel.localPosition;
            float want = doorShut.y + (State == Mode.Lockdown ? 0f : doorDrop);
            // Never drop the door on somebody: wait until the doorway is free.
            Vector3 d = Player.transform.position - doorPanel.parent.position;
            if (want < p.y && Mathf.Abs(d.x) < 2f && Mathf.Abs(d.z) < 0.9f) return;
            p.y = Mathf.MoveTowards(p.y, want, dt * (want < p.y ? 6f : 1.6f));
            doorPanel.localPosition = p;
        }

        private void Paint()
        {
            Color c = State == Mode.Blind ? Green : State == Mode.Lockdown ? Red : Color.Lerp(Calm, Amber, noticed * 1.6f);
            beam.color = c;
            tint.SetColor(BaseColor, new Color(c.r, c.g, c.b, State == Mode.Blind ? 0.05f : 0.16f));
            beamCone.SetPropertyBlock(tint);
            tint.SetColor(BaseColor, Color.white); tint.SetColor(Emission, c * 3.5f);
            shell.SetPropertyBlock(tint, IrisSlot());
        }

        private int irisSlot = -1;
        private int IrisSlot()
        {
            if (irisSlot >= 0) return irisSlot;
            Material[] m = shell.sharedMaterials;
            for (int i = 0; i < m.Length; i++) if (m[i] != null && m[i].name.Contains("Iris")) irisSlot = i;
            return irisSlot = Mathf.Max(0, irisSlot);
        }

        // ------------------------------------------------------------------ the rail

        private void PointAt(float s, out Vector3 point, out Vector3 direction)
        {
            for (int i = 0; ; i = (i + 1) % rail.Length)
            {
                Vector3 a = rail[i].position, d = rail[(i + 1) % rail.Length].position - a;
                float l = d.magnitude;
                if (s <= l) { point = a + d * (s / l); direction = d / l; return; }
                s -= l;
            }
        }

        private float NearestAlong(Vector3 p) => Best(p, 1f);
        private float FarthestFrom(Vector3 p) => Best(p, -1f);
        private float Best(Vector3 p, float sign)
        {
            float best = 0f, score = float.MaxValue;
            for (float s = 0f; s < length; s += 0.5f)
            {
                PointAt(s, out Vector3 q, out _);
                float d = sign * new Vector2(q.x - p.x, q.z - p.z).sqrMagnitude;
                if (d < score) { score = d; best = s; }
            }
            return best;
        }
    }
}
