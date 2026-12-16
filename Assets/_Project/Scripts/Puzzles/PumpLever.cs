using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>The pump lever: sends the pressure set by the valves into the lines.</summary>
    public class PumpLever : MonoBehaviour, IInteractable
    {
        [SerializeField] private ValveManifold manifold;
        [SerializeField] private Transform handle;

        private float pulledAt = -10f;

        public void Configure(ValveManifold owner, Transform handleTransform) { manifold = owner; handle = handleTransform; }

        public string Prompt => manifold.Blocked ? "Buhar! Yaklaşılamıyor" : manifold.Solved ? "Pompa çalışıyor" : "Pompayı çalıştır";
        public Transform InteractionPoint => transform;
        public bool CanInteract(PlayerInteractor interactor) => !manifold.Blocked && !manifold.Solved;

        public void Interact(PlayerInteractor interactor)
        {
            pulledAt = Time.time;
            manifold.RunPump();
        }

        private void Update()
        {
            if (handle == null) return;
            float t = Time.time - pulledAt;
            float a = manifold.Solved ? -50f : t < 0.25f ? Mathf.Lerp(0f, -50f, t / 0.25f) : t < 0.9f ? -50f : Mathf.Lerp(-50f, 0f, (t - 0.9f) / 0.4f);
            handle.localRotation = Quaternion.Euler(Mathf.Clamp(a, -50f, 0f), 0f, 0f);
        }
    }
}
