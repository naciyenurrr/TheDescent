using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// Shows which button the keyboard or gamepad is on: an amber bar on its left edge.
    /// Pointing at a menu button with the mouse selects it too, so there is never more than one marked button.
    /// </summary>
    public class ButtonHighlight : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        [SerializeField] private Graphic bar;
        [Tooltip("Off for dialogue answers: resting the mouse on one must not make Enter pick it.")]
        [SerializeField] private bool selectOnHover = true;

        public void Configure(Graphic marker, bool hoverSelects) { bar = marker; selectOnHover = hoverSelects; bar.enabled = false; }

        public void OnSelect(BaseEventData _) => bar.enabled = true;
        public void OnDeselect(BaseEventData _) => bar.enabled = false;
        private void OnDisable() => bar.enabled = false;

        public void OnPointerEnter(PointerEventData _)
        {
            if (selectOnHover && GetComponent<Selectable>().IsInteractable()) MenuFocus.Select(GetComponent<Selectable>());
        }
    }

    /// <summary>Which button Enter will press. Every menu sets this when it opens, so the keyboard always has a start point.</summary>
    public static class MenuFocus
    {
        public static void Select(Selectable target)
        {
            if (EventSystem.current != null && target != null) EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        public static void Clear()
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
