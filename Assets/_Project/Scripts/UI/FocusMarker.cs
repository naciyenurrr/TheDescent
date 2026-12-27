using TheDescent.Interaction;
using UnityEngine;

namespace TheDescent.UI
{
    /// <summary>A soft ring on the object that E would use, so the player sees which of several things is meant.</summary>
    public class FocusMarker : MonoBehaviour
    {
        [SerializeField] private RectTransform ring;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private PlayerInteractor interactor;
        private RectTransform canvas;
        private Camera view;

        public void Configure(RectTransform marker, CanvasGroup g, PlayerInteractor playerInteractor) { ring = marker; group = g; interactor = playerInteractor; }

        private void Start() => canvas = (RectTransform)ring.GetComponentInParent<Canvas>().rootCanvas.transform;

        private void LateUpdate()
        {
            IInteractable target = interactor.Focused;
            float wanted = 0f;
            if (target as Object != null)
            {
                if (view == null) view = Camera.main;
                Vector3 p = view.WorldToViewportPoint(target.InteractionPoint.position);
                if (p.z > 0f)
                {
                    ring.anchoredPosition = new Vector2((p.x - 0.5f) * canvas.rect.width, (p.y - 0.5f) * canvas.rect.height);
                    ring.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f));
                    wanted = 0.7f;
                }
            }
            group.alpha = Mathf.MoveTowards(group.alpha, wanted, Time.unscaledDeltaTime * 5f);
        }
    }
}
