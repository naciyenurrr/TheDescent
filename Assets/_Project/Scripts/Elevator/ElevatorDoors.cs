using System.Collections;
using UnityEngine;

namespace TheDescent.Elevator
{
    /// <summary>
    /// A pair of sliding landing doors (one set per floor).
    /// The panels slide sideways in local space; their colliders move with them,
    /// so a closed door physically blocks the shaft.
    /// </summary>
    public class ElevatorDoors : MonoBehaviour
    {
        [SerializeField] private Transform leftPanel;
        [SerializeField] private Transform rightPanel;
        [Tooltip("How far each panel slides when opened (metres).")]
        [SerializeField] private float openDistance = 1.35f;
        [SerializeField] private float duration = 1.4f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip moveClip;

        private Vector3 leftClosed, rightClosed;
        private Coroutine routine;

        public bool IsOpen { get; private set; }
        public bool IsMoving => routine != null;
        public float Duration => duration;

        public void Configure(Transform left, Transform right, AudioSource source, AudioClip clip)
        {
            leftPanel = left; rightPanel = right; audioSource = source; moveClip = clip;
        }

        private void Awake()
        {
            leftClosed = leftPanel.localPosition;
            rightClosed = rightPanel.localPosition;
        }

        public void Open() => Animate(true);
        public void Close() => Animate(false);

        private void Animate(bool open)
        {
            if (IsOpen == open && routine == null) return;
            IsOpen = open;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Slide(open));
            if (audioSource != null && moveClip != null) audioSource.PlayOneShot(moveClip);
        }

        private IEnumerator Slide(bool open)
        {
            Vector3 leftTarget = open ? leftClosed + Vector3.left * openDistance : leftClosed;
            Vector3 rightTarget = open ? rightClosed + Vector3.right * openDistance : rightClosed;
            Vector3 leftStart = leftPanel.localPosition, rightStart = rightPanel.localPosition;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                leftPanel.localPosition = Vector3.Lerp(leftStart, leftTarget, k);
                rightPanel.localPosition = Vector3.Lerp(rightStart, rightTarget, k);
                yield return null;
            }
            leftPanel.localPosition = leftTarget;
            rightPanel.localPosition = rightTarget;
            routine = null;
        }
    }
}
