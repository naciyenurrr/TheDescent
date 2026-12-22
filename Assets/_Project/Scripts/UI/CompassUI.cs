using TMPro;
using UnityEngine;

namespace TheDescent.UI
{
    /// <summary>
    /// A small compass strip at the top of the screen (north = +z). Hints and characters use directions
    /// ("the door to the east"), so the player needs a way to tell them apart.
    /// </summary>
    public class CompassUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] marks;
        [SerializeField] private float[] bearings;
        [SerializeField] private float pixelsPerDegree = 2.4f;
        [SerializeField] private float halfWidth = 200f;

        private Transform cam;
        private float lastYaw = float.NaN;

        public void Configure(TMP_Text[] labels, float[] degrees) { marks = labels; bearings = degrees; }

        private void LateUpdate()
        {
            if (cam == null)
            {
                if (Camera.main == null) return;
                cam = Camera.main.transform;
            }
            float yaw = cam.eulerAngles.y;
            if (Mathf.Abs(Mathf.DeltaAngle(yaw, lastYaw)) < 0.05f) return; // nothing to move
            lastYaw = yaw;
            for (int i = 0; i < marks.Length; i++)
            {
                float x = Mathf.DeltaAngle(yaw, bearings[i]) * pixelsPerDegree;
                float edge = 1f - Mathf.Abs(x) / halfWidth;
                bool visible = edge > 0f;
                if (marks[i].enabled != visible) marks[i].enabled = visible;
                if (!visible) continue;
                marks[i].rectTransform.anchoredPosition = new Vector2(x, 0f);
                marks[i].alpha = Mathf.Clamp01(edge * 2.5f);
            }
        }
    }
}
