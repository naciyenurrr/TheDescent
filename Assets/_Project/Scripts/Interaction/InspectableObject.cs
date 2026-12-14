using TheDescent.Core;
using TheDescent.Inventory;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Interaction
{
    /// <summary>
    /// An object the player can examine: a document, a sign, a stain on the wall.
    /// Inspecting shows a text panel and can grant a clue and/or set a story flag.
    /// </summary>
    public class InspectableObject : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "İncele";
        [SerializeField] private string title;
        [TextArea(3, 10)]
        [SerializeField] private string body;

        [Header("Rewards (optional)")]
        [SerializeField] private ClueData clue;
        [SerializeField] private string flagToSet;

        [Header("Requirements (optional)")]
        [Tooltip("If set, the object can only be inspected once this flag exists.")]
        [SerializeField] private string requiredFlag;

        public string Prompt => prompt;
        public Transform InteractionPoint => transform;

        public void Configure(string promptText, string titleText, string bodyText, ClueData clueData, string flag)
        {
            prompt = promptText; title = titleText; body = bodyText; clue = clueData; flagToSet = flag;
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return string.IsNullOrEmpty(requiredFlag) || ProgressionManager.Instance.HasFlag(requiredFlag);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (InspectPanel.Instance != null) InspectPanel.Instance.Show(title, body);
            if (clue != null && InventoryManager.Instance != null) InventoryManager.Instance.AddClue(clue);
            if (!string.IsNullOrEmpty(flagToSet)) ProgressionManager.Instance.SetFlag(flagToSet);
        }
    }
}
