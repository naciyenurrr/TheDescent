using TheDescent.Core;
using TheDescent.Interaction;
using TheDescent.Inventory;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// Going through something that isn't yours (a locker, the dryer's lint trap). Works like an
    /// inspectable, but the ward notices: <see cref="WardWatch"/> checks who is looking first.
    /// The prompt warns the player when someone is watching, so the risk is always readable.
    /// </summary>
    public class SuspiciousSearch : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Ara";
        [SerializeField] private string title;
        [TextArea(3, 10)] [SerializeField] private string body;
        [SerializeField] private ClueData clue;
        [SerializeField] private string flagToSet;
        [SerializeField] private string ownerId;          // whose things these are ("" = nobody's)
        [SerializeField] private string actionText = "bir şeyleri karıştırırken";
        [SerializeField] private Transform door;          // optional locker door that swings open
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;

        private bool opened;

        public Transform InteractionPoint => transform;

        public string Prompt
        {
            get
            {
                WardWitness w = WardWatch.Instance != null ? WardWatch.Instance.Watcher() : null;
                return w == null ? prompt : $"{prompt}  <color=#E8705A>({w.DisplayName} bakıyor)</color>";
            }
        }

        public void Configure(string promptText, string titleText, string bodyText, ClueData clueData, string flag,
                              string owner, string action, Transform doorTransform, AudioSource audio, AudioClip sound)
        {
            prompt = promptText; title = titleText; body = bodyText; clue = clueData; flagToSet = flag;
            ownerId = owner; actionText = action; door = doorTransform; source = audio; clip = sound;
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void Interact(PlayerInteractor interactor)
        {
            if (WardWatch.Instance != null) WardWatch.Instance.ReportSuspicious(transform.position, ownerId, actionText);
            if (source != null && clip != null) source.PlayOneShot(clip);
            if (door != null && !opened) { opened = true; door.localRotation *= Quaternion.Euler(0f, -100f, 0f); }
            if (InspectPanel.Instance != null) InspectPanel.Instance.Show(title, body);
            if (clue != null && InventoryManager.Instance != null) InventoryManager.Instance.AddClue(clue);
            if (!string.IsNullOrEmpty(flagToSet)) ProgressionManager.Instance.SetFlag(flagToSet);
        }
    }
}
