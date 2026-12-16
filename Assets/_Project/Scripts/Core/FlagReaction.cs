using UnityEngine;
using UnityEngine.Events;

namespace TheDescent.Core
{
    /// <summary>
    /// Runs a UnityEvent when a progression flag is set. Also runs at start if the flag is
    /// already set (after loading a save), so the world always matches the story state.
    /// </summary>
    public class FlagReaction : MonoBehaviour
    {
        [SerializeField] private string flag;
        [SerializeField] private UnityEvent onSet = new UnityEvent();
        private bool done;

        public UnityEvent OnSet => onSet;
        public void Configure(string flagId) => flag = flagId;

        private void Start()
        {
            ProgressionManager.Instance.FlagChanged += OnFlag;
            ProgressionManager.Instance.Restored += OnRestored;
            if (ProgressionManager.Instance.HasFlag(flag)) Fire();
        }

        private void OnDestroy()
        {
            if (ProgressionManager.Instance == null) return;
            ProgressionManager.Instance.FlagChanged -= OnFlag;
            ProgressionManager.Instance.Restored -= OnRestored;
        }

        private void OnRestored()
        {
            if (ProgressionManager.Instance.HasFlag(flag)) Fire();
        }

        private void OnFlag(string id)
        {
            if (id == flag && ProgressionManager.Instance.HasFlag(flag)) Fire();
        }

        private void Fire()
        {
            if (done) return;
            done = true;
            onSet.Invoke();
        }
    }
}
