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

        public string Prompt => Elevator != null && Elevator.HasFloorBelow && !Elevator.IsFloorUnlocked(Elevator.CurrentFloor)
            ? "Asansör kilitli"
            : Elevator != null && Elevator.HasFloorBelow
            ? $"Asansörü çalıştır: Kat {Elevator.CurrentFloor - 1}{DativeSuffix(Elevator.CurrentFloor - 1)} in"
            : "Asansörü çalıştır";

        /// <summary>Turkish dative suffix for floor numbers ("Kat 6'ya", "Kat 5'e").</summary>
        private static string DativeSuffix(int number)
        {
            switch (number)
            {
                case 2: case 7: return "'ye";
                case 6: return "'ya";
                default: return "'e"; // 1, 3, 4, 5
            }
        }

        public bool CanInteract(PlayerInteractor interactor) =>
            Elevator != null && Elevator.PlayerInside && Elevator.State == ElevatorController.ElevatorState.DoorsOpen;

        public void Interact(PlayerInteractor interactor)
        {
            PlayerController player = interactor.GetComponent<PlayerController>();
            Elevator.RequestDescent(player);
        }
    }
}
