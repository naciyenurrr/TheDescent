using System.Collections.Generic;
using TheDescent.Core;
using TheDescent.Inventory;
using TheDescent.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// The clue journal ("Defter"), toggled with Tab. Clues are listed newest floor first; the chosen one is shown on the right.
    /// Two clues can be laid side by side and linked: if they belong together, the player gets the conclusion
    /// (<see cref="DeductionManager"/>), which then appears in the list as well.
    /// </summary>
    public class JournalUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Button[] rows;
        [SerializeField] private Button prev, next, pick, link;
        [SerializeField] private TMP_Text page, progress, title, body, slotA, slotB, result;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip paperClip, deduceClip;

        /// <summary>One line of the list: a clue, or a conclusion that was drawn.</summary>
        private struct Entry { public ClueData clue; public DeductionData deduction; }

        private readonly List<Entry> entries = new List<Entry>();
        private TMP_Text[] rowLabels;
        private bool open;
        private int pageIndex, selected;
        private ClueData first, second;

        public bool IsOpen => open;

        public void Configure(CanvasGroup group, PlayerInputReader reader, Button[] rowButtons, Button prevPage, Button nextPage, TMP_Text pageLabel, TMP_Text progressLabel,
                              TMP_Text clueTitle, TMP_Text clueBody, Button pickButton, TMP_Text a, TMP_Text b, Button linkButton, TMP_Text resultLabel,
                              AudioSource source, AudioClip paper, AudioClip deduce)
        {
            panel = group; input = reader; rows = rowButtons; prev = prevPage; next = nextPage; page = pageLabel; progress = progressLabel;
            title = clueTitle; body = clueBody; pick = pickButton; slotA = a; slotB = b; link = linkButton; result = resultLabel;
            audioSource = source; paperClip = paper; deduceClip = deduce;
        }

        private void Start()
        {
            input.JournalPressed += Toggle;
            rowLabels = new TMP_Text[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                int row = i;
                rowLabels[i] = rows[i].transform.Find("Label").GetComponent<TMP_Text>();
                rows[i].onClick.AddListener(() => Select(pageIndex * rows.Length + row));
            }
            prev.onClick.AddListener(() => Turn(-1));
            next.onClick.AddListener(() => Turn(1));
            pick.onClick.AddListener(PickEvidence);
            link.onClick.AddListener(Link);
            SetVisible(false);
        }

        private void OnDestroy() { if (input != null) input.JournalPressed -= Toggle; }

        private void Toggle()
        {
            GameStateManager gsm = GameStateManager.Instance;
            if (open)
            {
                SetVisible(false);
                MenuFocus.Clear();
                if (gsm.State == GameState.Dialogue) gsm.SetState(GameState.Playing);
                return;
            }
            if (gsm.State != GameState.Playing) return;
            first = second = null;
            pageIndex = selected = 0;
            result.text = "İki kanıt seç ve bağla.";
            Refresh();
            SetVisible(true);
            gsm.SetState(GameState.Dialogue);
            if (entries.Count > 0) MenuFocus.Select(rows[0]);
        }

        private void Refresh()
        {
            entries.Clear();
            var inventory = InventoryManager.Instance;
            var reasoning = DeductionManager.Instance;
            for (int floor = 1; floor <= 7; floor++)
            {
                foreach (DeductionData d in reasoning.All) if (d.floor == floor && reasoning.IsSolved(d)) entries.Add(new Entry { deduction = d });
                foreach (ClueData c in inventory.Clues) if (c.floor == floor) entries.Add(new Entry { clue = c });
            }
            progress.text = $"İpucu {inventory.Clues.Count - inventory.SecretsFound}    Çıkarım {reasoning.SolvedCount}/{reasoning.TotalCount}    Gizli kayıt {inventory.SecretsFound}/{inventory.SecretsTotal}";
            Draw();
        }

        private void Draw()
        {
            int pages = Mathf.Max(1, Mathf.CeilToInt(entries.Count / (float)rows.Length));
            pageIndex = Mathf.Clamp(pageIndex, 0, pages - 1);
            page.text = $"{pageIndex + 1} / {pages}";
            prev.interactable = pageIndex > 0;
            next.interactable = pageIndex < pages - 1;
            for (int i = 0; i < rows.Length; i++)
            {
                int k = pageIndex * rows.Length + i;
                rows[i].gameObject.SetActive(k < entries.Count);
                if (k >= entries.Count) continue;
                Entry e = entries[k];
                string name = e.clue != null ? e.clue.title : e.deduction.title;
                string tag = e.deduction != null ? "<color=#7CC6E0>Çıkarım</color>" : e.clue.secret ? "<color=#C58AE0>Gizli</color>" : $"<color=#8A9099>Kat {e.clue.floor}</color>";
                bool chosen = e.clue != null && (e.clue == first || e.clue == second);
                rowLabels[i].text = $"<size=75%>{tag}</size>  {(k == selected ? "<color=#E0A33A>" + name + "</color>" : name)}{(chosen ? "  <color=#E0A33A>*</color>" : "")}";
            }

            bool any = entries.Count > 0;
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, entries.Count - 1));
            Entry s = any ? entries[selected] : default;
            title.text = !any ? "Boş sayfa" : s.clue != null ? s.clue.title : s.deduction.title;
            body.text = !any ? "Henüz hiçbir şey bulmadın." : s.clue != null ? s.clue.description
                : $"{s.deduction.conclusion}\n\n<size=80%><i>{s.deduction.first.title}  +  {s.deduction.second.title}</i></size>";
            pick.interactable = any && s.clue != null;
            slotA.text = first != null ? first.title : "<color=#8A9099>1. kanıt</color>";
            slotB.text = second != null ? second.title : "<color=#8A9099>2. kanıt</color>";
            link.interactable = first != null && second != null;
        }

        public void Select(int index)
        {
            if (index < 0 || index >= entries.Count) return;
            selected = index;
            audioSource.PlayOneShot(paperClip, 0.5f);
            Draw();
        }

        private void Turn(int by)
        {
            pageIndex += by;
            selected = pageIndex * rows.Length;
            Draw();
            MenuFocus.Select(rows[0]);
        }

        public void PickEvidence()
        {
            if (selected >= entries.Count || entries[selected].clue == null) return;
            ClueData c = entries[selected].clue;
            if (c == first) first = null;
            else if (c == second) second = null;
            else if (first == null) first = c;
            else second = c;
            result.text = "";
            Draw();
        }

        public void Link()
        {
            if (first == null || second == null) return;
            DeductionData d = DeductionManager.Instance.TryLink(first, second, out bool isNew);
            if (d == null) { result.text = "Bu ikisi arasında bir bağ göremiyorsun."; return; }
            result.text = isNew ? $"<color=#7CE08A>Yeni çıkarım:</color> {d.title}" : "Bunu zaten biliyorsun.";
            if (isNew) audioSource.PlayOneShot(deduceClip);
            first = second = null;
            Refresh();
            selected = entries.FindIndex(e => e.deduction == d);
            pageIndex = selected / rows.Length;
            Draw();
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
