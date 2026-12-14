using System.Collections;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// Shows an end card once a flag is set (e.g. reaching a floor ends the current chapter).
    /// </summary>
    public class FlagEndingTrigger : MonoBehaviour
    {
        [SerializeField] private string flag = "ARRIVED_F6";
        [SerializeField] private float delay = 2f;
        [SerializeField] private string title = "BÖLÜM I — SON";
        [TextArea(3, 8)]
        [SerializeField] private string body;

        public void Configure(string triggerFlag, string titleText, string bodyText)
        {
            flag = triggerFlag; title = titleText; body = bodyText;
        }

        private void Start() => ProgressionManager.Instance.FlagChanged += OnFlag;
        private void OnDestroy() { if (ProgressionManager.Instance != null) ProgressionManager.Instance.FlagChanged -= OnFlag; }

        private void OnFlag(string id)
        {
            if (id == flag) StartCoroutine(Show());
        }

        private IEnumerator Show()
        {
            yield return new WaitForSeconds(delay);
            ScreenOverlayUI.Instance.ShowEnding(title, body);
        }
    }
}
