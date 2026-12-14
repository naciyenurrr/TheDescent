using System.Collections.Generic;
using TheDescent.Animation;
using TheDescent.Dialogue;
using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.NPC
{
    /// <summary>
    /// Makes an NPC talkable. Picks the first conversation whose condition is met, so the
    /// same character can say different things as the story progresses.
    /// While talking, the NPC turns to face the player and gestures.
    /// Can be temporarily locked (e.g. the guardian refuses to talk after a wrong answer).
    /// </summary>
    public class NPCDialogue : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "???";
        [SerializeField] private string prompt = "Konuş";
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private List<ConditionalDialogue> conversations = new List<ConditionalDialogue>();

        [Header("Facing")]
        [SerializeField] private float turnSpeed = 240f;

        private ProceduralHumanoidAnimator animator;
        private Transform talkTarget;
        private float lockedUntil;

        public string DisplayName => displayName;
        public string Prompt => IsLocked ? $"{displayName} seni duymazdan geliyor" : $"{prompt}: {displayName}";
        public Transform InteractionPoint => interactionPoint != null ? interactionPoint : transform;
        public bool IsTalking { get; private set; }
        public bool IsLocked => Time.time < lockedUntil;

        public List<ConditionalDialogue> Conversations => conversations;
        public void Configure(string npcName, Transform point) { displayName = npcName; interactionPoint = point; }

        private void Awake() => animator = GetComponentInChildren<ProceduralHumanoidAnimator>();

        public bool CanInteract(PlayerInteractor interactor) => !IsTalking && DialogueManager.Instance != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (IsLocked) return;
            DialogueData data = PickConversation();
            if (data == null) return;

            talkTarget = interactor.transform;
            IsTalking = true;
            if (animator != null) animator.IsTalking = true;
            DialogueManager.Instance.StartDialogue(data, displayName, OnFinished);
        }

        /// <summary>Refuse to talk for a number of seconds.</summary>
        public void LockFor(float seconds) => lockedUntil = Time.time + seconds;

        private DialogueData PickConversation()
        {
            foreach (ConditionalDialogue c in conversations)
                if (c.dialogue != null && DialogueManager.Evaluate(c.condition)) return c.dialogue;
            return null;
        }

        private void OnFinished()
        {
            IsTalking = false;
            if (animator != null) animator.IsTalking = false;
        }

        private void Update()
        {
            if (!IsTalking || talkTarget == null) return;
            Vector3 dir = talkTarget.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            Quaternion look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
        }
    }
}
