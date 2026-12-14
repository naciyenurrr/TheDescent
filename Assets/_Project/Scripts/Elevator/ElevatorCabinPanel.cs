using TheDescent.Interaction;
using TheDescent.Player;
using UnityEngine;

namespace TheDescent.Elevator
{
    /// <summary>
    /// The control panel inside the cabin. Starts the descent once the player is inside
    /// and the doors are open.
    /// </summary>
    public class ElevatorCabinPanel : MonoBehaviour, IInteractable
    {
        public Transform InteractionPoint => transform;

        private ElevatorController Elevator => ElevatorController.Instance;

        public string Prompt => Elevator != null && Elevator.HasFloorBelow
            ? $"Asansörü çalıştır: Kat {Elevator.CurrentFloor - 1}'e in"
            : "Asansörü çalıştır";

        public bool CanInteract(PlayerInteractor interactor) =>
            Elevator != null && Elevator.PlayerInside && Elevator.State == ElevatorController.ElevatorState.DoorsOpen;

        public void Interact(PlayerInteractor interactor)
        {
            PlayerController player = interactor.GetComponent<PlayerController>();
            Elevator.RequestDescent(player);
        }
    }
}
