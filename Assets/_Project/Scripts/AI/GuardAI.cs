using System;
using System.Collections.Generic;
using TheDescent.Animation;
using TheDescent.Core;
using TheDescent.Player;
using UnityEngine;
using UnityEngine.AI;

namespace TheDescent.AI
{
    public enum GuardState
    {
        // Common to every guard:
        Idle, Patrol, Investigate, Search, Chase, Capture, Return,
        // Added by one floor's GuardBehaviour:
        Post,       // Floor 7: the Registrar at his desk
        CutOff,     // Floor 2: a Hunter blocks the way out
        Repair,     // Floor 4: the Boilerman walks to the panel
        Question,   // Floor 3: the night guard asks the informant
        Ambush,     // Floor 5: the Pruner hides between the plants
        Flee,       // Floor 5: running from steam. Floor 1: driven back by a long stare
        Stalk,      // Floor 1: the Shadow closes in while unseen
        Frozen,     // Floor 1: the player is looking at it
    }

    /// <summary>
    /// Guard brain: a state machine driven by sight and hearing.
    ///
    ///   Patrol ──(sees something / hears noise)──► Investigate ──► Search ──► Return ──► Patrol
    ///      │                                            │
    ///      └──────────(suspicion full)──────────► Chase ┴──(close enough)──► Capture
    ///
    /// Perception is not run every frame: the guard "thinks" 10×/s when near the player,
    /// 4×/s at medium range and 2×/s when far away. The NavMeshAgent keeps moving smoothly in
    /// between, so the saving is invisible. Tuning lives in a <see cref="GuardConfig"/> asset.
    ///
    /// What makes each floor's enemy different is a <see cref="GuardBehaviour"/> component on the same
    /// object: it is asked first at every think and can take over (cut off, repair, ambush, stalk...).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardAI : MonoBehaviour, INoiseListener
    {
        private static readonly List<GuardAI> AllGuards = new List<GuardAI>();
        public static IReadOnlyList<GuardAI> All => AllGuards;

        /// <summary>Raised once when a guard catches the player.</summary>
        public static event Action<GuardAI> PlayerCaptured;

        [SerializeField] private GuardConfig config;
        [SerializeField] private Transform[] waypoints = Array.Empty<Transform>();
        [SerializeField] private LayerMask sightBlockers = ~0;
        [SerializeField] private Light torch;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip suspiciousClip;
        [SerializeField] private AudioClip alertClip;
        [SerializeField] private AudioClip idleClip;
        private float nextIdleSound;

        private NavMeshAgent agent;
        private CharacterAnimator body;
        private GuardBehaviour[] behaviours;

        /// <summary>Advice for the threat HUD from this floor's behaviour, or null.</summary>
        public string HudHint
        {
            get
            {
                foreach (GuardBehaviour b in behaviours) if (b.HudHint != null) return b.HudHint;
                return null;
            }
        }

        /// <summary>The words above the threat bar for this enemy, or null.</summary>
        public string HudLabel
        {
            get
            {
                foreach (GuardBehaviour b in behaviours) if (b.HudLabel != null) return b.HudLabel;
                return null;
            }
        }

        /// <summary>Lets the behaviours do what this enemy does to its catch. Returns the line for the black screen, or null.</summary>
        public string TakePlayer()
        {
            foreach (GuardBehaviour b in behaviours)
            {
                string line = b.OnPlayerTaken();
                if (line != null) return line;
            }
            return null;
        }

        private Transform player;
        private PlayerController playerController;

        private float lastThink;
        private float nextThink;
        private float stateTimer;
        private int waypointIndex;
        private bool waiting;
        private Vector3 lastKnownPosition;
        private float lastSeenTime = -100f;
        private bool heardNoise;
        private Vector3 noisePosition;
        private float noiseLoudness;
        private Vector3 startPosition;
        private Quaternion startRotation;

        public GuardState State { get; private set; } = GuardState.Patrol;
        /// <summary>0 = unaware, 1 = certain. Drives the HUD detection meter.</summary>
        public float Suspicion { get; private set; }
        public bool CanSeePlayerNow { get; private set; }
        public float DistanceToPlayer { get; private set; } = 999f;
        public GuardConfig Config => config;

        /// <summary>Set by the environment at runtime. Machine noise masks footsteps (Floor 4 generators): &lt; 1.
        /// Silence makes them carry: &gt; 1. Object noises and alarms are not affected.</summary>
        public float FootstepHearingScale { get; set; } = 1f;
        /// <summary>Set by the environment at runtime: darkness shortens the view distance.</summary>
        public float SightScale { get; set; } = 1f;

        /// <summary>A recurring sound that tells the player where the guard is (e.g. a blind guardian's clicks).</summary>
        public void SetIdleSound(AudioClip clip) => idleClip = clip;

        public event Action<GuardState> StateChanged;

        public Vector3 ListenPosition => transform.position + Vector3.up * 1.6f;

        public void Configure(GuardConfig cfg, Transform[] route, LayerMask blockers, Light torchLight, AudioSource source, AudioClip suspicious, AudioClip alert)
        {
            config = cfg; waypoints = route; sightBlockers = blockers; torch = torchLight; voice = source;
            suspiciousClip = suspicious; alertClip = alert;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            body = GetComponentInChildren<CharacterAnimator>();
            behaviours = GetComponents<GuardBehaviour>();
            startPosition = transform.position;
            startRotation = transform.rotation;
        }

        private void OnEnable()
        {
            AllGuards.Add(this);
            NoiseSystem.Register(this);
        }

        private void OnDisable()
        {
            AllGuards.Remove(this);
            NoiseSystem.Unregister(this);
        }

        private void Start()
        {
            if (PlayerController.Instance != null)
            {
                playerController = PlayerController.Instance;
                player = playerController.transform;
            }
            // Agent starts disabled in the scene: enable only once the floor's NavMesh is registered.
            if (!agent.enabled)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) transform.position = hit.position;
                agent.enabled = true;
            }
            if (torch != null)
            {
                torch.enabled = config.torch;
                torch.spotAngle = config.viewAngle;
                torch.innerSpotAngle = config.viewAngle * 0.7f;
                torch.range = Mathf.Max(4f, config.viewDistance);
                torch.color = config.torchColor;
            }
            EnterPatrol();
        }

        // ------------------------------------------------------------------ update loop

        private void Update()
        {
            if (player == null || !agent.isOnNavMesh) return;

            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            agent.isStopped = !playing || State == GuardState.Capture;
            if (!playing) return;

            DistanceToPlayer = Vector3.Distance(transform.position, player.position);
            TickIdleSound();
            float interval = DistanceToPlayer < 15f ? 0.1f : DistanceToPlayer < 35f ? 0.25f : 0.5f;
            if (Time.time < nextThink) return;
            float dt = Mathf.Min(Time.time - lastThink, 0.5f);
            lastThink = Time.time;
            nextThink = Time.time + interval;

            Perceive(dt);
            Think(dt);
            if (body != null) body.IsAlert = IsHunting;
        }

        // ------------------------------------------------------------------ perception

        private void Perceive(float dt)
        {
            CanSeePlayerNow = CanSee();
            if (CanSeePlayerNow)
            {
                lastKnownPosition = player.position;
                lastSeenTime = Time.time;
                // Closer = faster; running = more visible; crouching = less visible.
                float closeness = Mathf.Lerp(2.5f, 0.5f, DistanceToPlayer / Mathf.Max(config.viewDistance, 0.1f));
                float posture = playerController.IsCrouching ? 0.6f : playerController.IsRunning ? 1.5f : 1f;
                Suspicion = Mathf.Min(1f, Suspicion + dt / config.secondsToDetect * closeness * posture);
                if (DistanceToPlayer < 2.5f) Suspicion = 1f; // face to face: no doubt
            }
            else if (State != GuardState.Chase)
            {
                Suspicion = Mathf.Max(0f, Suspicion - config.suspicionDecay * dt);
            }
        }

        private bool CanSee()
        {
            if (Time.time < CaptureManager.GraceUntil) return false; // just respawned
            // Blind guardian: no sight, but it can feel someone within arm's reach.
            if (config.viewDistance <= 0f) return DistanceToPlayer <= config.peripheralDistance;
            Vector3 eye = transform.position + Vector3.up * config.eyeHeight;
            Vector3 chest = player.position + Vector3.up * (playerController.IsCrouching ? 0.7f : 1.2f);
            Vector3 toPlayer = chest - eye;
            float distance = toPlayer.magnitude;

            float range = config.viewDistance * SightScale * (playerController.IsCrouching ? config.crouchVisibility : 1f);
            if (distance > range) return false;
            bool inCone = Vector3.Angle(transform.forward, toPlayer) <= config.viewAngle * 0.5f;
            if (!inCone && distance > config.peripheralDistance) return false;

            // Line of sight: chest or head must be visible (a low crate does not hide a standing player).
            if (!Physics.Raycast(eye, toPlayer / distance, distance - 0.2f, sightBlockers, QueryTriggerInteraction.Ignore)) return true;
            Vector3 head = player.position + Vector3.up * (playerController.IsCrouching ? 1.0f : 1.65f);
            Vector3 toHead = head - eye;
            return !Physics.Raycast(eye, toHead.normalized, toHead.magnitude - 0.2f, sightBlockers, QueryTriggerInteraction.Ignore);
        }

        public void OnNoiseHeard(Vector3 position, NoiseKind kind, float loudness)
        {
            if (Time.time < CaptureManager.GraceUntil) return;
            float heard = loudness * config.hearing;
            if (kind == NoiseKind.Footstep || kind == NoiseKind.Landing) heard *= FootstepHearingScale;
            if (heard < config.hearingThreshold) return;
            if (!heardNoise || heard > noiseLoudness)
            {
                heardNoise = true;
                noisePosition = position;
                noiseLoudness = heard;
            }
        }

        /// <summary>Someone called: "over here". <paramref name="caller"/> is the chasing guard, or null for
        /// alarms and informants.</summary>
        public void ReceiveAlert(Vector3 position, GuardAI caller = null)
        {
            if (State == GuardState.Chase || State == GuardState.Capture) return;
            foreach (GuardBehaviour b in behaviours)
                if (b.enabled && b.OnAlert(position, caller)) return;
            lastKnownPosition = position;
            Suspicion = Mathf.Max(Suspicion, config.investigateThreshold + 0.2f);
            EnterInvestigate(position, true);
        }

        // ------------------------------------------------------------------ decisions

        private void Think(float dt)
        {
            stateTimer += dt;

            if (State == GuardState.Capture) { FacePlayer(); return; }

            // The floor-specific part decides first.
            foreach (GuardBehaviour b in behaviours)
                if (b.enabled && b.Think(dt)) { heardNoise = false; return; }

            if (State == GuardState.Chase)
            {
                if (heardNoise)
                {
                    // Chasing by ear: every new noise refreshes the trail.
                    heardNoise = false;
                    lastKnownPosition = noisePosition;
                    lastSeenTime = Time.time;
                }
                if (CanSeePlayerNow)
                {
                    agent.SetDestination(player.position);
                    if (DistanceToPlayer <= config.captureDistance) { EnterCapture(); return; }
                }
                else if (Time.time - lastSeenTime > config.loseSightTime) { EnterSearch(); return; }
                else agent.SetDestination(lastKnownPosition);
                return;
            }

            if (Suspicion >= 1f) { EnterChase(); return; }

            if (CanSeePlayerNow && Suspicion >= config.investigateThreshold && State != GuardState.Investigate)
            {
                EnterInvestigate(lastKnownPosition, false);
                return;
            }

            if (heardNoise)
            {
                heardNoise = false;
                lastKnownPosition = noisePosition;
                if (config.noiseSuspicion > 0f)
                {
                    Suspicion = Mathf.Min(1f, Suspicion + noiseLoudness * config.noiseSuspicion);
                    if (Suspicion >= 1f) { lastSeenTime = Time.time; EnterChase(); return; }
                }
                else Suspicion = Mathf.Max(Suspicion, Mathf.Min(0.6f, noiseLoudness));
                EnterInvestigate(noisePosition, noiseLoudness > 0.6f);
                return;
            }

            switch (State)
            {
                case GuardState.Patrol: TickPatrol(); break;
                case GuardState.Idle: if (stateTimer > config.waitAtPoint) EnterPatrol(); break;
                case GuardState.Investigate:
                    if (CanSeePlayerNow) agent.SetDestination(lastKnownPosition);
                    if (Arrived()) EnterSearch();
                    else if (stateTimer > 25f) EnterReturn(); // unreachable spot: give up
                    break;
                case GuardState.Search: TickSearch(); break;
                case GuardState.Return: if (Arrived()) EnterPatrol(); break;
            }
        }

        private void TickPatrol()
        {
            if (waypoints == null || waypoints.Length == 0) { SetState(GuardState.Idle); return; }
            if (!Arrived()) return;
            if (!waiting) { waiting = true; stateTimer = 0f; return; }
            if (stateTimer < config.waitAtPoint) return;
            waiting = false;
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
            agent.SetDestination(waypoints[waypointIndex].position);
        }

        private void TickSearch()
        {
            if (stateTimer > config.searchDuration) { EnterReturn(); return; }
            if (!Arrived()) return;
            // Pick another spot around the last known position.
            Vector2 r = UnityEngine.Random.insideUnitCircle * config.searchRadius;
            Vector3 candidate = lastKnownPosition + new Vector3(r.x, 0f, r.y);
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }

        // ------------------------------------------------------------------ used by GuardBehaviour

        public Transform Player => player;
        public bool HasHeardNoise => heardNoise;
        /// <summary>Where that noise came from.</summary>
        public Vector3 NoisePosition => noisePosition;
        public float StateTime => stateTimer;
        public bool HasArrived => Arrived();
        public Quaternion PostRotation => startRotation;
        public bool IsHunting => State == GuardState.Chase || State == GuardState.Investigate || State == GuardState.Search ||
                                 State == GuardState.CutOff || State == GuardState.Question;

        /// <summary>Walk somewhere in a behaviour-specific state.</summary>
        public void GoTo(Vector3 point, float speed, GuardState state)
        {
            agent.speed = speed;
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2.5f, NavMesh.AllAreas)) point = hit.position;
            agent.SetDestination(point);
            SetState(state);
        }

        /// <summary>Stop on the spot in a behaviour-specific state.</summary>
        public void Hold(GuardState state)
        {
            if (agent.hasPath || agent.pathPending) agent.ResetPath();
            agent.velocity = Vector3.zero;
            SetState(state);
        }

        public void Turn(Quaternion target, float dt) =>
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 240f * dt);

        public void SetSuspicion(float value) => Suspicion = Mathf.Clamp01(value);
        public void LookInto(Vector3 point) => EnterInvestigate(point, true);
        public void GiveUp() { Suspicion = 0f; EnterReturn(); }
        public void CapturePlayer() => EnterCapture();

        /// <summary>Start a chase knowing where the player is right now.</summary>
        public void ChasePlayer()
        {
            lastKnownPosition = player.position;
            lastSeenTime = Time.time;
            EnterChase();
        }

        // ------------------------------------------------------------------ state changes

        private void EnterPatrol()
        {
            agent.speed = config.patrolSpeed;
            waiting = false;
            if (waypoints != null && waypoints.Length > 0) agent.SetDestination(waypoints[waypointIndex].position);
            SetState(GuardState.Patrol);
        }

        private void EnterInvestigate(Vector3 point, bool hurry)
        {
            agent.speed = hurry ? config.chaseSpeed * 0.75f : config.investigateSpeed;
            // Noise can come from behind a railing or a wall: walk to the nearest reachable spot.
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2.5f, NavMesh.AllAreas) ||
                NavMesh.SamplePosition(point, out hit, 8f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                lastKnownPosition = hit.position;
            }
            if (State != GuardState.Investigate) Say(suspiciousClip, 0.7f);
            SetState(GuardState.Investigate);
        }

        private void EnterSearch()
        {
            agent.speed = config.investigateSpeed;
            SetState(GuardState.Search);
        }

        private void EnterReturn()
        {
            agent.speed = config.patrolSpeed;
            Suspicion = Mathf.Min(Suspicion, 0.2f);
            if (waypoints != null && waypoints.Length > 0)
            {
                waypointIndex = NearestWaypoint();
                agent.SetDestination(waypoints[waypointIndex].position);
            }
            else agent.SetDestination(startPosition);
            SetState(GuardState.Return);
        }

        private void EnterChase()
        {
            Suspicion = 1f;
            agent.speed = config.chaseSpeed;
            agent.SetDestination(lastKnownPosition);
            Say(alertClip, 1f);
            SetState(GuardState.Chase);
            // Radio nearby colleagues.
            for (int i = 0; i < AllGuards.Count; i++)
            {
                GuardAI other = AllGuards[i];
                if (other == this) continue;
                if (Mathf.Abs(other.transform.position.y - transform.position.y) > 4f) continue; // other floor
                if ((other.transform.position - transform.position).sqrMagnitude <= config.alertRadius * config.alertRadius)
                    other.ReceiveAlert(lastKnownPosition, this);
            }
        }

        private void EnterCapture()
        {
            agent.ResetPath();
            SetState(GuardState.Capture);
            PlayerCaptured?.Invoke(this);
        }

        private void SetState(GuardState s)
        {
            stateTimer = 0f;
            if (State == s) return;
            State = s;
            StateChanged?.Invoke(s);
        }

        /// <summary>
        /// Back on the patrol, unaware (used after the player respawns). The guard restarts from the
        /// patrol point farthest from where the player wakes up, so a capture never chains into another.
        /// </summary>
        public void ResetGuard(Vector3 playerRespawn)
        {
            Suspicion = 0f;
            heardNoise = false;
            Vector3 restart = startPosition;
            Quaternion facing = startRotation;
            if (waypoints != null && waypoints.Length > 0)
            {
                int far = 0; float best = -1f;
                for (int i = 0; i < waypoints.Length; i++)
                {
                    float d = (waypoints[i].position - playerRespawn).sqrMagnitude;
                    if (d > best) { best = d; far = i; }
                }
                restart = waypoints[far].position;
                waypointIndex = (far + 1) % waypoints.Length;
                Vector3 dir = waypoints[waypointIndex].position - restart; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) facing = Quaternion.LookRotation(dir);
            }
            if (agent.isOnNavMesh) agent.Warp(restart);
            transform.rotation = facing;
            waiting = false;
            agent.speed = config.patrolSpeed;
            if (waypoints != null && waypoints.Length > 0) agent.SetDestination(waypoints[waypointIndex].position);
            SetState(GuardState.Patrol);
            foreach (GuardBehaviour b in behaviours) b.OnGuardReset();
        }

        // ------------------------------------------------------------------ helpers

        private bool Arrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f;

        private int NearestWaypoint()
        {
            int best = 0; float bestD = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                float d = (waypoints[i].position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private void FacePlayer()
        {
            Vector3 d = player.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }

        private void TickIdleSound()
        {
            if (idleClip == null || config.idleSoundInterval <= 0f || voice == null || Time.time < nextIdleSound) return;
            float interval = config.idleSoundInterval * (IsHunting ? 0.45f : 1f); // clicks faster while hunting
            nextIdleSound = Time.time + interval * UnityEngine.Random.Range(0.8f, 1.2f);
            voice.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            voice.PlayOneShot(idleClip, 0.8f);
        }

        private void Say(AudioClip clip, float volume)
        {
            if (voice != null && clip != null) voice.PlayOneShot(clip, volume);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.6f);
            Vector3 eye = transform.position + Vector3.up * config.eyeHeight;
            Quaternion l = Quaternion.Euler(0, -config.viewAngle * 0.5f, 0), r = Quaternion.Euler(0, config.viewAngle * 0.5f, 0);
            Gizmos.DrawLine(eye, eye + l * transform.forward * config.viewDistance);
            Gizmos.DrawLine(eye, eye + r * transform.forward * config.viewDistance);
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, config.alertRadius);
        }
#endif
    }
}
