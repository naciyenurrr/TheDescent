using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>Start crank of the third generator, in the boiler room.</summary>
    public class GeneratorCrank : MonoBehaviour, IInteractable
    {
        [SerializeField] private PowerGrid grid;
        [SerializeField] private Transform crank;
        private float spinLeft;

        public void Configure(PowerGrid owner, Transform crankTransform) { grid = owner; crank = crankTransform; }

        public string Prompt => grid.BoilerBlocked ? "Buhar! Yaklaşılamıyor"
            : grid.G3Online ? "G3: hatta" : "G3'ü çalıştır ve senkronla";

        public Transform InteractionPoint => transform;
        public bool CanInteract(PlayerInteractor interactor) => grid != null && !grid.BoilerBlocked && !grid.G3Online;

        public void Interact(PlayerInteractor interactor)
        {
            spinLeft = grid.TrySyncG3() ? 720f : 90f;   // a full wind-up when it catches, a stiff quarter turn when not
        }

        private void Update()
        {
            if (crank == null || spinLeft <= 0f) return;
            float step = Mathf.Min(spinLeft, 600f * Time.deltaTime);
            spinLeft -= step;
            crank.Rotate(0f, 0f, step, Space.Self);
        }
    }
}
