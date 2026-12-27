using UnityEngine;

namespace TheDescent.Inventory
{
    /// <summary>
    /// A conclusion the player reaches by linking two clues in the journal. Solving it sets <see cref="flag"/>,
    /// so the save system, dialogues and endings can react to it like to any other story flag.
    /// </summary>
    [CreateAssetMenu(menuName = "The Descent/Deduction", fileName = "Deduction_")]
    public class DeductionData : ScriptableObject
    {
        public string flag;
        public int floor = 7;
        public string title;
        [TextArea(2, 6)] public string conclusion;
        public ClueData first, second;

        public bool Matches(ClueData a, ClueData b) => a == first && b == second || a == second && b == first;
    }
}
