using System.Collections.Generic;
using TheDescent.Core;
using UnityEngine;

namespace TheDescent.Inventory
{
    /// <summary>Checks pairs of clues against the list of deductions. Solved ones live as progression flags.</summary>
    [DefaultExecutionOrder(-85)]
    public class DeductionManager : MonoBehaviour
    {
        public static DeductionManager Instance { get; private set; }

        [SerializeField] private List<DeductionData> deductions = new List<DeductionData>();

        public IReadOnlyList<DeductionData> All => deductions;
        public int TotalCount => deductions.Count;
        public int SolvedCount { get { int n = 0; foreach (var d in deductions) if (IsSolved(d)) n++; return n; } }

        public void Configure(IEnumerable<DeductionData> list) => deductions = new List<DeductionData>(list);

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public bool IsSolved(DeductionData d) => ProgressionManager.Instance != null && ProgressionManager.Instance.HasFlag(d.flag);

        /// <returns>The deduction these two clues lead to, or null. <paramref name="isNew"/> tells whether it was already known.</returns>
        public DeductionData TryLink(ClueData a, ClueData b, out bool isNew)
        {
            isNew = false;
            DeductionData found = deductions.Find(d => d.Matches(a, b));
            if (found == null) return null;
            isNew = !IsSolved(found);
            if (isNew) ProgressionManager.Instance.SetFlag(found.flag);
            return found;
        }

        /// <summary>True if this clue still takes part in a deduction whose other half is also in the journal.</summary>
        public bool HasOpenLink(ClueData clue)
        {
            foreach (DeductionData d in deductions)
                if ((d.first == clue || d.second == clue) && !IsSolved(d) &&
                    InventoryManager.Instance.HasClue(d.first) && InventoryManager.Instance.HasClue(d.second)) return true;
            return false;
        }
    }
}
