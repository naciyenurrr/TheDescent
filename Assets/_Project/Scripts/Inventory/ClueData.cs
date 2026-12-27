using UnityEngine;

namespace TheDescent.Inventory
{
    /// <summary>
    /// A piece of evidence the player can collect (a document, a remembered sentence, an object).
    /// Stored as an asset so dialogue and puzzles can reference the exact same clue.
    /// Create via: Assets > Create > The Descent > Clue.
    /// </summary>
    [CreateAssetMenu(menuName = "The Descent/Clue", fileName = "Clue_")]
    public class ClueData : ScriptableObject
    {
        [Tooltip("Unique id used by the save system, e.g. F7_INTAKE_FORM.")]
        public string id;

        [Tooltip("Which floor this clue belongs to (7 = top floor).")]
        public int floor = 7;

        public string title;

        [Tooltip("Optional find that no puzzle needs: one of the hidden records of earlier descents.")]
        public bool secret;
        [TextArea(3, 8)]
        public string description;
    }
}
