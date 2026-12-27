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

        private void Start()
        {
            ProgressionManager.Instance.FlagChanged += OnFlag;
            ProgressionManager.Instance.Restored += OnRestored;
        }

        private void OnDestroy()
        {
            if (ProgressionManager.Instance == null) return;
            ProgressionManager.Instance.FlagChanged -= OnFlag;
            ProgressionManager.Instance.Restored -= OnRestored;
        }

        // A save made after the chapter ended reopens the ending card (the content beyond is not built yet).
        private void OnRestored()
        {
            if (ProgressionManager.Instance.HasFlag(flag)) StartCoroutine(Show());
        }

        private void OnFlag(string id)
        {
            if (id == flag) StartCoroutine(Show());
        }

        /// <summary>What the player worked out on the way changes the last lines, not the ending itself.</summary>
        private string Epilogue()
        {
            var inventory = TheDescent.Inventory.InventoryManager.Instance;
            var reasoning = TheDescent.Inventory.DeductionManager.Instance;
            if (inventory == null || reasoning == null) return "";
            int records = inventory.SecretsFound, all = inventory.SecretsTotal, links = reasoning.SolvedCount, allLinks = reasoning.TotalCount;
            string line = records >= all && all > 0 ? completeEpilogue : links * 2 >= allLinks && allLinks > 0 ? awareEpilogue : "";
            return (line.Length > 0 ? "\n\n" + line : "") +
                   $"\n\n<size=75%><color=#8A9099>Gizli kayıt {records}/{all}  ·  Çıkarım {links}/{allLinks}</color></size>";
        }

        [TextArea(2, 6)] [SerializeField] private string completeEpilogue = "";
        [TextArea(2, 6)] [SerializeField] private string awareEpilogue = "";
        public void ConfigureEpilogue(string complete, string aware) { completeEpilogue = complete; awareEpilogue = aware; }

        private IEnumerator Show()
        {
            yield return new WaitForSeconds(delay);
            ScreenOverlayUI.Instance.ShowEnding(title, body + Epilogue());
        }
    }
}
