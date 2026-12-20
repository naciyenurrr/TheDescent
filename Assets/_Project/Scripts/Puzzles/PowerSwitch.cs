using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>Lever on the Floor 4 switch panel: assigns power to one consumer.</summary>
    public class PowerSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private PowerGrid grid;
        [SerializeField] private int index;
        [SerializeField] private Transform handle;

        private float angle;

        public void Configure(PowerGrid owner, int consumer, Transform handleTransform) { grid = owner; index = consumer; handle = handleTransform; }

        public string Prompt
        {
            get
            {
                PowerGrid.Consumer c = grid.GetConsumer(index);
                return $"{c.label}: {(c.on ? "kapat" : "aç")} ({c.load} birim)";
            }
        }

        public Transform InteractionPoint => transform;
        public bool CanInteract(PlayerInteractor interactor) => grid != null;
        public void Interact(PlayerInteractor interactor) => grid.Toggle(index);

        private void Update()
        {
            if (handle == null) return;
            float target = grid.IsOn(index) ? -35f : 35f;   // up = on
            if (Mathf.Approximately(angle, target)) return;
            angle = Mathf.MoveTowards(angle, target, 400f * Time.deltaTime);
            handle.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
