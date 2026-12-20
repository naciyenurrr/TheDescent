using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>The main breaker: empties the bus so the third generator can be synchronised.</summary>
    public class MainBreaker : MonoBehaviour, IInteractable
    {
        [SerializeField] private PowerGrid grid;
        [SerializeField] private Transform handle;
        private float angle;

        public void Configure(PowerGrid owner, Transform handleTransform) { grid = owner; handle = handleTransform; }

        public string Prompt => grid.Bus == PowerGrid.BusState.Running ? "Ana şalteri indir"
            : grid.Bus == PowerGrid.BusState.MainOff ? $"Ana şalteri kaldır ({Mathf.CeilToInt(grid.SecondsLeft)} sn)"
            : "Sigorta atık: bekle";

        public Transform InteractionPoint => transform;
        public bool CanInteract(PlayerInteractor interactor) => grid != null && grid.Bus != PowerGrid.BusState.Tripped;
        public void Interact(PlayerInteractor interactor) => grid.PullMainBreaker();

        private void Update()
        {
            if (handle == null) return;
            float target = grid.Bus == PowerGrid.BusState.MainOff ? 50f : -50f;
            if (Mathf.Approximately(angle, target)) return;
            angle = Mathf.MoveTowards(angle, target, 500f * Time.deltaTime);
            handle.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
