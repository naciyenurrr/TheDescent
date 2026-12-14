using System.Text;
using TheDescent.Core;
using TheDescent.Inventory;
using TheDescent.Player;
using TMPro;
using UnityEngine;

namespace TheDescent.UI
{
    /// <summary>
    /// The clue journal ("Defter"), toggled with Tab. Lists every collected clue with its text.
    /// </summary>
    public class JournalUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text listLabel;
        [SerializeField] private PlayerInputReader input;

        private bool open;

        public void Configure(CanvasGroup group, TMP_Text list, PlayerInputReader reader)
        {
            panel = group; listLabel = list; input = reader;
        }

        private void Start()
        {
            input.JournalPressed += Toggle;
            SetVisible(false);
        }

        private void OnDestroy() { if (input != null) input.JournalPressed -= Toggle; }

        private void Toggle()
        {
            GameStateManager gsm = GameStateManager.Instance;
            if (open)
            {
                SetVisible(false);
                if (gsm.State == GameState.Dialogue) gsm.SetState(GameState.Playing);
                return;
            }
            if (gsm.State != GameState.Playing) return;
            Refresh();
            SetVisible(true);
            gsm.SetState(GameState.Dialogue);
        }

        private void Refresh()
        {
            var sb = new StringBuilder();
            var clues = InventoryManager.Instance.Clues;
            if (clues.Count == 0) sb.Append("<color=#8A9099>Henüz hiçbir şey bulmadın.</color>");
            foreach (ClueData c in clues)
            {
                sb.Append("<color=#E0A33A>").Append(c.title).Append("</color>   <size=75%><color=#8A9099>Kat ")
                  .Append(c.floor).Append("</color></size>\n")
                  .Append("<size=85%>").Append(c.description).Append("</size>\n\n");
            }
            listLabel.text = sb.ToString();
        }

        private void SetVisible(bool visible)
        {
            open = visible;
            panel.alpha = visible ? 1f : 0f;
            panel.blocksRaycasts = visible;
            panel.interactable = visible;
        }
    }
}
