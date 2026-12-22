using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>One hand wheel on the irrigation manifold. E turns it open / closed.</summary>
    public class Valve : MonoBehaviour, IInteractable
    {
        [SerializeField] private ValveManifold manifold;
        [SerializeField] private int index;
        [SerializeField] private string label = "A";
        [SerializeField] private Transform wheel;
        [SerializeField] private float turnSeconds = 0.45f;

        [SerializeField] private Renderer indicator;
        [SerializeField] private Material openMat, closedMat;

        private float angle, targetAngle;

        public bool IsOpen { get; private set; }
        public string Label => label;

        public void Configure(ValveManifold owner, int i, string valveLabel, Transform wheelTransform)
        {
            manifold = owner; index = i; label = valveLabel; wheel = wheelTransform;
        }

        /// <summary>Lamp above the wheel: green = open, red = closed.</summary>
        public void SetIndicator(Renderer lamp, Material open, Material closed) { indicator = lamp; openMat = open; closedMat = closed; }

        public string Prompt => manifold.Blocked ? "Buhar! Yaklaşılamıyor" :
            manifold.Solved ? $"Vana {label}: {(IsOpen ? "açık" : "kapalı")} (kilitli)" :
            $"Vana {label} ({(IsOpen ? "açık" : "kapalı")}) — {(IsOpen ? "kapat" : "aç")}";

        public Transform InteractionPoint => transform;
        public bool CanInteract(PlayerInteractor interactor) => !manifold.Blocked && !manifold.Solved;

        public void Interact(PlayerInteractor interactor)
        {
            SetOpen(!IsOpen, true);
            manifold.OnValveChanged(index);
        }

        /// <summary>Set without the player (reset after a burst, restoring a save).</summary>
        public void SetOpen(bool open, bool animate)
        {
            IsOpen = open;
            if (indicator != null) indicator.sharedMaterial = open ? openMat : closedMat;
            targetAngle = open ? 270f : 0f; // three quarter turns: reads as "opened" from across the room
            if (!animate) { angle = targetAngle; Apply(); }
        }

        private void Update()
        {
            if (Mathf.Approximately(angle, targetAngle)) return;
            angle = Mathf.MoveTowards(angle, targetAngle, 270f / turnSeconds * Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            if (wheel != null) wheel.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
