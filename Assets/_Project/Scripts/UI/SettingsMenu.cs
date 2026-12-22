using System;
using System.Collections.Generic;
using TheDescent.Audio;
using TheDescent.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheDescent.UI
{
    /// <summary>
    /// Graphics settings screen: each row cycles through its values with ◄ ► buttons.
    /// Changes are made on a working copy and only take effect with "Uygula" (Apply).
    /// Opened from the pause menu (and later the main menu) through <see cref="Open"/>.
    /// </summary>
    public class SettingsMenu : MonoBehaviour
    {
        [Serializable]
        public class RowView
        {
            public TMP_Text label;
            public TMP_Text value;
            public Button previous;
            public Button next;
        }

        private class Row
        {
            public string label;
            public Func<int> count;
            public Func<int, string> name;
            public Func<int> get;
            public Action<int> set;
        }

        [SerializeField] private CanvasGroup panel;
        [SerializeField] private List<RowView> rowViews = new List<RowView>();
        [SerializeField] private Button applyButton;
        [SerializeField] private Button backButton;

        private readonly List<Row> rows = new List<Row>();
        private GraphicsOptions working;
        private Action onClose;

        public static SettingsMenu Instance { get; private set; }
        public bool IsOpen { get; private set; }

        public void Configure(CanvasGroup group, List<RowView> views, Button apply, Button back)
        {
            panel = group; rowViews = views; applyButton = apply; backButton = back;
        }

        private void Awake()
        {
            Instance = this;
            SetVisible(false);
        }

        private void Start()
        {
            GraphicsSettingsManager gm = GraphicsSettingsManager.Instance;
            string[] onOff = { "Kapalı", "Açık" };
            rows.Add(new Row { label = "Grafik kalitesi", count = () => GraphicsSettingsManager.QualityNames.Length, name = i => GraphicsSettingsManager.QualityNames[i],
                get = () => working.qualityLevel, set = i => PresetFromWorking(i) });
            rows.Add(new Row { label = "Çözünürlük", count = () => gm.Resolutions.Count, name = i => $"{gm.Resolutions[i].x} × {gm.Resolutions[i].y}",
                get = () => ResolutionIndex(), set = i => { working.width = gm.Resolutions[i].x; working.height = gm.Resolutions[i].y; } });
            rows.Add(new Row { label = "Ekran modu", count = () => 3, name = i => new[] { "Tam ekran (pencereli)", "Tam ekran (özel)", "Pencere" }[i],
                get = () => working.windowMode, set = i => working.windowMode = i });
            rows.Add(new Row { label = "Dikey senkronizasyon (VSync)", count = () => 2, name = i => onOff[i],
                get = () => working.vSync ? 1 : 0, set = i => working.vSync = i == 1 });
            rows.Add(new Row { label = "Kare hızı sınırı", count = () => GraphicsSettingsManager.FrameRateOptions.Length,
                name = i => GraphicsSettingsManager.FrameRateOptions[i] == 0 ? "Sınırsız" : GraphicsSettingsManager.FrameRateOptions[i] + " FPS",
                get = () => Mathf.Max(0, Array.IndexOf(GraphicsSettingsManager.FrameRateOptions, working.frameRateLimit)),
                set = i => working.frameRateLimit = GraphicsSettingsManager.FrameRateOptions[i] });
            rows.Add(new Row { label = "Gölge kalitesi", count = () => 4, name = i => new[] { "Kapalı", "Düşük", "Orta", "Yüksek" }[i],
                get = () => working.shadowQuality, set = i => working.shadowQuality = i });
            rows.Add(new Row { label = "Efekt kalitesi", count = () => 3, name = i => new[] { "Düşük", "Orta", "Yüksek" }[i],
                get = () => working.postQuality, set = i => working.postQuality = i });
            rows.Add(new Row { label = "Doku kalitesi", count = () => 3, name = i => new[] { "Tam", "Yarım", "Çeyrek" }[i],
                get = () => working.textureQuality, set = i => working.textureQuality = i });

            // Audio rows apply immediately (you want to hear the change), and are saved on the spot.
            AudioRow("Ana ses", () => Sound.master, v => Sound.master = v);
            AudioRow("Müzik", () => Sound.music, v => Sound.music = v);
            AudioRow("Efektler", () => Sound.sfx, v => Sound.sfx = v);
            AudioRow("Ortam sesleri", () => Sound.ambient, v => Sound.ambient = v);

            for (int i = 0; i < rowViews.Count && i < rows.Count; i++)
            {
                int index = i;
                rowViews[i].label.text = rows[i].label;
                rowViews[i].previous.onClick.AddListener(() => Step(index, -1));
                rowViews[i].next.onClick.AddListener(() => Step(index, +1));
            }
            applyButton.onClick.AddListener(Apply);
            backButton.onClick.AddListener(Close);
        }

        private static AudioOptions Sound => AudioSettingsManager.Instance.Options;

        private void AudioRow(string label, Func<int> get, Action<int> set)
        {
            rows.Add(new Row
            {
                label = label, count = () => 11, name = i => i == 0 ? "Kapalı" : $"%{i * 10}", get = get,
                set = v =>
                {
                    set(v);
                    AudioSettingsManager.Instance.Apply();
                    AudioSettingsManager.Instance.Save();
                },
            });
        }

        public void Open(Action closed)
        {
            onClose = closed;
            working = JsonUtility.FromJson<GraphicsOptions>(JsonUtility.ToJson(GraphicsSettingsManager.Instance.Options));
            RefreshAll();
            SetVisible(true);
            MenuFocus.Select(rowViews[0].next);
        }

        public void Close()
        {
            if (!IsOpen) return;
            SetVisible(false);
            Action c = onClose; onClose = null;
            c?.Invoke();
        }

        private void Apply()
        {
            GraphicsSettingsManager gm = GraphicsSettingsManager.Instance;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(working), gm.Options);
            gm.Apply();
            HUDController.Notify("Ayarlar uygulandı.");
        }

        private void PresetFromWorking(int level)
        {
            // Reuse the manager's preset table without touching the live options.
            GraphicsSettingsManager gm = GraphicsSettingsManager.Instance;
            string live = JsonUtility.ToJson(gm.Options);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(working), gm.Options);
            gm.SetQualityPreset(level);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(gm.Options), working);
            JsonUtility.FromJsonOverwrite(live, gm.Options);
        }

        private int ResolutionIndex()
        {
            var list = GraphicsSettingsManager.Instance.Resolutions;
            int w = working.width > 0 ? working.width : Screen.currentResolution.width;
            int h = working.height > 0 ? working.height : Screen.currentResolution.height;
            for (int i = 0; i < list.Count; i++) if (list[i].x == w && list[i].y == h) return i;
            return list.Count - 1;
        }

        private void Step(int row, int dir)
        {
            Row r = rows[row];
            int n = r.count();
            if (n <= 0) return;
            int target = Mathf.Clamp(r.get() + dir, 0, n - 1); // ordered values: stop at the ends instead of wrapping
            if (target == r.get()) return;
            r.set(target);
            RefreshAll(); // a preset changes several rows at once
        }

        private void RefreshAll()
        {
            for (int i = 0; i < rowViews.Count && i < rows.Count; i++)
            {
                int n = rows[i].count();
                rowViews[i].value.text = n > 0 ? rows[i].name(Mathf.Clamp(rows[i].get(), 0, n - 1)) : "-";
            }
        }

        private void SetVisible(bool visible)
        {
            IsOpen = visible;
            panel.alpha = visible ? 1f : 0f;
            panel.blocksRaycasts = visible;
            panel.interactable = visible;
        }
    }
}
