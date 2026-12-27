using System;
using TheDescent.Core;
using TheDescent.Player;
using UnityEngine;

namespace TheDescent.Interaction
{
    /// <summary>
    /// Finds the interactable the player is "looking at" and uses it when E is pressed.
    ///
    /// In third person the camera is behind the player, so "looking at" means:
    /// - the object is within <see cref="range"/> of the player's body, AND
    /// - it is near the centre of the screen (small angle from the camera's forward), AND
    /// - nothing solid blocks the line between the player's eyes and the object.
    /// Among valid candidates the one closest to the screen centre wins.
    ///
    /// The search runs a few times per second instead of every frame (cheap but still responsive).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform cameraTransform;
        [Tooltip("Player eye height used for the line-of-sight check.")]
        [SerializeField] private Transform eyePoint;

        [SerializeField] private float range = 2.6f;
        [Tooltip("Maximum angle (degrees) between camera forward and the object.")]
        [SerializeField] private float maxScreenAngle = 40f;
        [SerializeField] private LayerMask interactableMask;
        [Tooltip("Layers that block line of sight (walls).")]
        [SerializeField] private LayerMask blockingMask;
        [SerializeField] private float scanInterval = 0.1f;

        private readonly Collider[] hits = new Collider[16];
        private float nextScan;
        private float lastBlockedTime = -1f;

        public IInteractable Focused { get; private set; }
        /// <summary>The Interact key is needed for something else right now (tearing free from the vine).</summary>
        public bool Suspended { get; set; }

        /// <summary>Raised when the focused interactable changes (null = nothing).</summary>
        public event Action<IInteractable> FocusChanged;
        /// <summary>Raised after a successful interaction (animation, sound, statistics).</summary>
        public event Action<IInteractable> Interacted;

        public void Configure(PlayerInputReader reader, Transform cam, Transform eye, LayerMask interactables, LayerMask blockers)
        {
            input = reader; cameraTransform = cam; eyePoint = eye;
            interactableMask = interactables; blockingMask = blockers;
        }

        private void OnEnable() { if (input != null) input.InteractPressed += TryInteract; }
        private void OnDisable() { if (input != null) input.InteractPressed -= TryInteract; }

        private void Update()
        {
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
            if (!playing || Suspended)
            {
                lastBlockedTime = Time.unscaledTime;
                SetFocus(null);
                return;
            }
            if (Time.time < nextScan) return;
            nextScan = Time.time + scanInterval;
            SetFocus(FindBest());
        }

        private IInteractable FindBest()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, range, hits, interactableMask, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestAngle = maxScreenAngle;
            Vector3 eye = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.6f;

            for (int i = 0; i < count; i++)
            {
                IInteractable candidate = hits[i].GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract(this)) continue;

                Vector3 point = candidate.InteractionPoint.position;
                Vector3 fromCamera = point - cameraTransform.position;
                float angle = Vector3.Angle(cameraTransform.forward, fromCamera);
                if (angle > bestAngle) continue;

                // Line of sight: ignore the object if a wall is between us.
                Vector3 toPoint = point - eye;
                if (Physics.Raycast(eye, toPoint.normalized, out RaycastHit hit, toPoint.magnitude, blockingMask, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<IInteractable>() != candidate)
                    continue;

                bestAngle = angle;
                best = candidate;
            }
            return best;
        }

        private void SetFocus(IInteractable target)
        {
            if (ReferenceEquals(target, Focused)) return;
            Focused = target;
            FocusChanged?.Invoke(target);
        }

        private void TryInteract()
        {
            if (Suspended || GameStateManager.Instance != null && !GameStateManager.Instance.IsPlaying) return;
            // E also closes dialogue/inspect panels; ignore that same key press here.
            if (Time.unscaledTime - lastBlockedTime < 0.25f) return;
            if (Focused == null || !Focused.CanInteract(this)) return;
            IInteractable target = Focused;
            target.Interact(this);
            Interacted?.Invoke(target);
            nextScan = 0f; // refresh prompt immediately (text may have changed)
        }
    }
}
