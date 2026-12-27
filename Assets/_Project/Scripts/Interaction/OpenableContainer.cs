using System.Collections;
using TheDescent.Core;
using TheDescent.Inventory;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Interaction
{
    /// <summary>
    /// A drawer, cabinet or safe door that opens and closes with E. The first opening can show what is inside
    /// (text, clue, flag). A saved game remembers what was found, not whether the drawer was left open.
    /// </summary>
    public class OpenableContainer : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform part;
        [SerializeField] private Vector3 slide;
        [SerializeField] private Vector3 swing;
        [SerializeField] private float seconds = 0.5f;
        [SerializeField] private string noun = "Çekmeceyi";
        [SerializeField] private string title;
        [TextArea(3, 10)] [SerializeField] private string body;
        [SerializeField] private ClueData clue;
        [SerializeField] private string flagToSet;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;

        private Vector3 closedPos;
        private Quaternion closedRot;
        private bool open, moving, ready;

        public bool IsOpen => open;
        public Transform InteractionPoint => transform;
        public string Prompt => open ? $"{noun} kapat" : $"{noun} aç";

        public void Configure(string what, Transform movingPart, Vector3 slideBy, Vector3 swingBy, string titleText, string bodyText,
                              ClueData inside, string flag, AudioSource audio, AudioClip sound)
        {
            noun = what; part = movingPart; slide = slideBy; swing = swingBy; title = titleText; body = bodyText;
            clue = inside; flagToSet = flag; source = audio; clip = sound;
        }

        public bool CanInteract(PlayerInteractor interactor) => !moving;

        public void Interact(PlayerInteractor interactor) { if (!moving) StartCoroutine(Move(!open)); }

        private void OnDisable()
        {
            // The floor was switched off in the middle of a move: finish it at once.
            if (moving) { moving = false; Pose(open ? 1f : 0f); }
        }

        private IEnumerator Move(bool toOpen)
        {
            if (!ready) { closedPos = part.localPosition; closedRot = part.localRotation; ready = true; }
            moving = true; open = toOpen;
            if (source != null && clip != null) source.PlayOneShot(clip);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                Pose(toOpen ? k : 1f - k);
                yield return null;
            }
            Pose(toOpen ? 1f : 0f);
            moving = false;
            if (!toOpen || string.IsNullOrEmpty(body) || !GameStateManager.Instance.IsPlaying) yield break;
            if (InspectPanel.Instance != null) InspectPanel.Instance.Show(title, body);
            if (clue != null) InventoryManager.Instance.AddClue(clue);
            if (!string.IsNullOrEmpty(flagToSet)) ProgressionManager.Instance.SetFlag(flagToSet);
        }

        private void Pose(float k)
        {
            part.localPosition = closedPos + slide * k;
            part.localRotation = closedRot * Quaternion.Euler(swing * k);
        }
    }
}
