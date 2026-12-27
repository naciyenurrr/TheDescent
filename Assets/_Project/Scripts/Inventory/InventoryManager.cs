using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheDescent.Inventory
{
    /// <summary>
    /// Holds the clues the player has collected. Other systems only ask "do you have X?"
    /// and listen to <see cref="ClueAdded"/> (the HUD shows a notification, the journal refreshes).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        [Tooltip("Every clue in the game. Needed to turn saved ids back into assets.")]
        [SerializeField] private List<ClueData> clueDatabase = new List<ClueData>();

        private readonly List<ClueData> clues = new List<ClueData>();

        public event Action<ClueData> ClueAdded;

        public IReadOnlyList<ClueData> Clues => clues;

        /// <summary>Hidden records found / in the game (shown in the journal, read by the endings).</summary>
        public int SecretsFound => clues.FindAll(c => c.secret).Count;
        public int SecretsTotal => clueDatabase.FindAll(c => c != null && c.secret).Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool HasClue(ClueData clue) => clue != null && clues.Contains(clue);

        public bool HasClue(string clueId) => clues.Exists(c => c.id == clueId);

        /// <returns>True if the clue was new.</returns>
        public bool AddClue(ClueData clue)
        {
            if (clue == null || clues.Contains(clue)) return false;
            clues.Add(clue);
            ClueAdded?.Invoke(clue);
            return true;
        }

        /// <summary>Takes a clue away again (floor 2: the Archivist puts the paper back on its shelf).</summary>
        public bool RemoveClue(ClueData clue) => clues.Remove(clue);

        /// <summary>Restores clues from saved ids (used by the save system).</summary>
        public void LoadClues(IEnumerable<string> ids)
        {
            clues.Clear();
            foreach (string id in ids)
            {
                ClueData c = clueDatabase.Find(x => x.id == id);
                if (c != null) clues.Add(c);
            }
        }

        public void RegisterClue(ClueData clue)
        {
            if (clue != null && !clueDatabase.Contains(clue)) clueDatabase.Add(clue);
        }
    }
}
