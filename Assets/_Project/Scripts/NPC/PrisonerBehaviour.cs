using TheDescent.Animation;
using UnityEngine;
using UnityEngine.AI;

namespace TheDescent.NPC
{
    /// <summary>
    /// NPC TYPE A (prisoners / survivors): a small state machine for believable "life".
    ///
    ///   Idle    : stands at a spot for a random time (fidgets via the procedural animator)
    ///   Wander  : walks with the NavMeshAgent to another of its favourite spots
    ///   Notice  : the player came close -> stop and turn towards them
    ///   Talking : in conversation (driven by NPCDialogue) -> stay still, face the player
    ///
    /// Guards (NPC TYPE B) use a separate, stricter state machine with perception (Phase 3).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class PrisonerBehaviour : MonoBehaviour
    {
        private enum State { Idle, Wander, Notice, Talking }

        [SerializeField] private Transform[] spots;
        [SerializeField] private Vector2 idleSecondsRange = new Vector2(4f, 9f);
        [SerializeField] private float walkSpeed = 1.1f;
        [Tooltip("Distance at which the prisoner notices the player and turns to look.")]
        [SerializeField] private float noticeDistance = 3.5f;
        [SerializeField] private float turnSpeed = 180f;
        [SerializeField] private Transform player;

        private NavMeshAgent agent;
        private NPCDialogue dialogue;
        private State state = State.Idle;
        private float stateTimer;
        private int spotIndex;

        public void Configure(Transform[] wanderSpots, Transform playerTransform) { spots = wanderSpots; player = playerTransform; }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            dialogue = GetComponent<NPCDialogue>();
            agent.speed = walkSpeed;
            agent.updateRotation = true;
        }

        private void Start()
        {
            // The agent starts disabled (set by the scene builder): in a build, OnEnable order is not
            // guaranteed, so an enabled agent can wake before its floor's NavMeshSurface has registered
            // the NavMesh ("Failed to create agent"). By Start every surface is registered.
            if (!agent.enabled)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) transform.position = hit.position;
                agent.enabled = true;
            }
            EnterIdle();
        }

        private void Update()
        {
            bool talking = dialogue != null && dialogue.IsTalking;
            bool playerNear = player != null && (player.position - transform.position).sqrMagnitude < noticeDistance * noticeDistance;

            switch (state)
            {
                case State.Idle:
                    if (talking) { Enter(State.Talking); break; }
                    if (playerNear) { Enter(State.Notice); break; }
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f) EnterWander();
                    break;

                case State.Wander:
                    if (talking) { Enter(State.Talking); break; }
                    if (playerNear) { Enter(State.Notice); break; }
                    if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.05f) EnterIdle();
                    break;

                case State.Notice:
                    if (talking) { Enter(State.Talking); break; }
                    FacePlayer();
                    if (!playerNear) EnterIdle();
                    break;

                case State.Talking:
                    // NPCDialogue turns the body; we only make sure the agent stays put.
                    if (!talking) EnterIdle();
                    break;
            }
        }

        private void Enter(State next)
        {
            state = next;
            if (next == State.Notice || next == State.Talking)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        private void EnterIdle()
        {
            state = State.Idle;
            agent.isStopped = true;
            stateTimer = Random.Range(idleSecondsRange.x, idleSecondsRange.y);
        }

        private void EnterWander()
        {
            if (spots == null || spots.Length == 0) { EnterIdle(); return; }
            spotIndex = (spotIndex + Random.Range(1, spots.Length)) % spots.Length;
            state = State.Wander;
            agent.isStopped = false;
            agent.SetDestination(spots[spotIndex].position);
        }

        private void FacePlayer()
        {
            Vector3 dir = player.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        }
    }
}
