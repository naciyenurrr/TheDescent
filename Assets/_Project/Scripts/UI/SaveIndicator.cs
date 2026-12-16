using TheDescent.Core;
using TMPro;
using UnityEngine;

namespace TheDescent.UI
{
    /// <summary>A small "Kaydedildi" mark that fades in and out after each autosave.</summary>
    public class SaveIndicator : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        private float shownAt = -10f;

        public void Configure(TMP_Text text) => label = text;

        private void Start()
        {
            label.alpha = 0f;
            if (SaveManager.Instance != null) SaveManager.Instance.Saved += OnSaved;
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Saved -= OnSaved;
        }

        private void OnSaved() => shownAt = Time.unscaledTime;

        private void Update()
        {
            float t = Time.unscaledTime - shownAt;
            float a = t < 0.3f ? t / 0.3f : t < 2.2f ? 1f : Mathf.Max(0f, 1f - (t - 2.2f) / 0.6f);
            if (!Mathf.Approximately(label.alpha, a)) label.alpha = a;
        }
    }
}
