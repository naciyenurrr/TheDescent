using System;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// Works out the current objective text: the first unfinished step of the current floor.
    /// It is purely reactive: it recalculates only when a flag or the floor changes (no Update loop).
    /// </summary>
    public class ObjectiveManager : MonoBehaviour
    {
        public static ObjectiveManager Instance { get; private set; }

        public string CurrentObjective { get; private set; } = string.Empty;
        /// <summary>Hint text for the current objective (empty when the step has none).</summary>
        public string CurrentHint { get; private set; } = string.Empty;

        /// <summary>The same help in up to three steps, from a nudge to the solution.</summary>
        public System.Collections.Generic.IReadOnlyList<string> CurrentHints { get; private set; } = new string[0];

        public event Action<string> ObjectiveChanged;

        private void Awake() => Instance = this;

        private void OnEnable()
        {
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.FlagChanged += OnFlagChanged;
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.Restored += Refresh;
            if (FloorManager.Instance != null) FloorManager.Instance.FloorChanged += OnFloorChanged;
        }

        private void OnDisable()
        {
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.FlagChanged -= OnFlagChanged;
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.Restored -= Refresh;
            if (FloorManager.Instance != null) FloorManager.Instance.FloorChanged -= OnFloorChanged;
        }

        private void OnFlagChanged(string _) => Refresh();
        private void OnFloorChanged(FloorEntry _) => Refresh();

        public void Refresh()
        {
            FloorEntry floor = FloorManager.Instance != null ? FloorManager.Instance.Current : null;
            string text = string.Empty;
            string hint = string.Empty;
            var levels = new System.Collections.Generic.List<string>();
            if (floor != null && floor.data != null)
            {
                foreach (ObjectiveStep step in floor.data.objectives)
                {
                    if (!ProgressionManager.Instance.HasFlag(step.completeFlag))
                    {
                        text = step.text;
                        hint = step.hint;
                        levels = step.HintLevels();
                        break;
                    }
                }
            }

            CurrentHint = hint ?? string.Empty;
            CurrentHints = levels;
            if (text == CurrentObjective) return;
            CurrentObjective = text;
            ObjectiveChanged?.Invoke(text);
        }
    }
}
