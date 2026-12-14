using UnityEngine;

namespace TheDescent.Elevator
{
    /// <summary>
    /// A trigger volume filling the cabin. Tells the elevator whether the player is inside,
    /// so the descent can only start with the player actually on board.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ElevatorCabinTrigger : MonoBehaviour
    {
        [SerializeField] private ElevatorController elevator;

        public void Configure(ElevatorController controller) => elevator = controller;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) elevator.PlayerInside = true;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player")) elevator.PlayerInside = false;
        }
    }
}
