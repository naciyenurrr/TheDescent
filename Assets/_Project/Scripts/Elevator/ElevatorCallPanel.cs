using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.Elevator
{
    /// <summary>
    /// The wall panel beside the landing doors. Pressing it calls / opens the elevator,
    /// or reports that this floor is still locked. Its lamp shows the lock state.
    /// </summary>
    public class ElevatorCallPanel : MonoBehaviour, IInteractable
    {
        [SerializeField] private int floorNumber = 7;
        [SerializeField] private Renderer statusLamp;
        [SerializeField] private Color lockedColor = new Color(0.9f, 0.2f, 0.15f);
        [SerializeField] private Color unlockedColor = new Color(0.35f, 0.95f, 0.5f);

        private MaterialPropertyBlock block;
        private bool lastUnlocked;
        private bool initialised;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public void Configure(int floor, Renderer lamp) { floorNumber = floor; statusLamp = lamp; }

        public Transform InteractionPoint => transform;

        private ElevatorController Elevator => ElevatorController.Instance;

        public string Prompt
        {
            get
            {
                if (Elevator == null) return "Asansör";
                if (!Elevator.IsFloorUnlocked(floorNumber)) return "Asansörü çağır (kilitli)";
                return "Asansör kapılarını aç";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) =>
            Elevator != null && Elevator.CurrentFloor == floorNumber && Elevator.State == ElevatorController.ElevatorState.Parked;

        public void Interact(PlayerInteractor interactor) => Elevator.Call(floorNumber);

        // A cheap poll a few times per second keeps the lamp honest without event plumbing.
        private void Update()
        {
            if (Elevator == null || statusLamp == null) return;
            bool unlocked = Elevator.IsFloorUnlocked(floorNumber);
            if (initialised && unlocked == lastUnlocked) return;
            initialised = true;
            lastUnlocked = unlocked;
            block ??= new MaterialPropertyBlock();
            Color c = unlocked ? unlockedColor : lockedColor;
            statusLamp.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionId, c * 3f);
            statusLamp.SetPropertyBlock(block);
        }
    }
}
