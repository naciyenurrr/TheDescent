using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TheDescent.AI;
using TheDescent.CameraSystem;
using TheDescent.Elevator;
using TheDescent.Inventory;
using TheDescent.Player;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>Everything needed to continue a game. Plain data, stored as JSON.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = SaveManager.CurrentVersion;
        public string savedAtIso;          // local time, ISO 8601
        public float playSeconds;
        public int floor = 7;
        public string floorName;
        public string objective;
        public List<string> flags = new List<string>();
        public List<string> counterKeys = new List<string>();
        public List<int> counterValues = new List<int>();
        public List<string> clues = new List<string>();
        public int captures;
        public bool tutorialDone;
    }

    /// <summary>
    /// One autosave slot. Saves when the story moves forward (a flag is set, a clue is found, the
    /// elevator arrives) and when the game is closed — but never mid-cutscene, so a save is always a
    /// calm moment. Loading puts the player at the floor's checkpoint (the elevator landing).
    ///
    /// Robustness: the file is written to a temp file and swapped in, the previous save is kept as .bak,
    /// and a broken or newer-version file is reported instead of crashing the game.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class SaveManager : MonoBehaviour
    {
        public const int CurrentVersion = 1;
        public static SaveManager Instance { get; private set; }

        public static string SavePath => Path.Combine(Application.persistentDataPath, "save_slot1.json");
        private static string BackupPath => SavePath + ".bak";
        private static string TempPath => SavePath + ".tmp";

        [SerializeField] private float debounceSeconds = 0.75f;

        private bool dirty;
        private float saveAt;
        private float sessionStart;
        private float carriedPlaySeconds;
        private bool restoring;
        private bool tutorialDone;

        /// <summary>Raised after every successful write (HUD shows a small "saved" mark).</summary>
        public event Action Saved;
        public bool AutosaveEnabled { get; set; }
        public string LastError { get; private set; }
        public int SaveCount { get; private set; }

        private void Awake()
        {
            Instance = this;
            sessionStart = Time.unscaledTime;
        }

        private void Start()
        {
            ProgressionManager.Instance.FlagChanged += OnProgress;
            InventoryManager.Instance.ClueAdded += OnClue;
        }

        private void OnDestroy()
        {
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.FlagChanged -= OnProgress;
            if (InventoryManager.Instance != null) InventoryManager.Instance.ClueAdded -= OnClue;
            if (Instance == this) Instance = null;
        }

        private void OnProgress(string _) => MarkDirty();
        private void OnClue(ClueData _) => MarkDirty();

        public void MarkTutorialDone() { tutorialDone = true; MarkDirty(); }

        private void MarkDirty()
        {
            if (!AutosaveEnabled || restoring) return;
            dirty = true;
            saveAt = Time.unscaledTime + debounceSeconds;
        }

        private void Update()
        {
            if (!dirty || Time.unscaledTime < saveAt || !IsCalmMoment()) return;
            dirty = false;
            Save();
        }

        /// <summary>Not during the elevator ride, a capture, the ending or a menu.</summary>
        private static bool IsCalmMoment()
        {
            GameStateManager g = GameStateManager.Instance;
            if (g == null) return false;
            if (g.State != GameState.Playing && g.State != GameState.Dialogue) return false;
            if (CaptureManager.Instance != null && CaptureManager.Instance.IsCapturing) return false;
            ElevatorController e = ElevatorController.Instance;
            if (e != null && (e.State == ElevatorController.ElevatorState.Moving || e.State == ElevatorController.ElevatorState.Departing)) return false;
            return true;
        }

        private void OnApplicationQuit()
        {
            if (AutosaveEnabled && IsCalmMoment()) Save();
        }

        // ------------------------------------------------------------------ write

        public SaveData Capture()
        {
            var d = new SaveData
            {
                savedAtIso = DateTime.Now.ToString("s"),
                playSeconds = carriedPlaySeconds + (Time.unscaledTime - sessionStart),
                tutorialDone = tutorialDone,
                captures = CaptureManager.Instance != null ? CaptureManager.Instance.CaptureCount : 0,
            };
            FloorEntry f = FloorManager.Instance != null ? FloorManager.Instance.Current : null;
            if (f != null && f.data != null) { d.floor = f.data.floorNumber; d.floorName = f.data.displayName; }
            d.objective = ObjectiveManager.Instance != null ? ObjectiveManager.Instance.CurrentObjective : "";
            d.flags.AddRange(ProgressionManager.Instance.Flags);
            d.flags.Sort(StringComparer.Ordinal);
            foreach (var kv in ProgressionManager.Instance.Counters) { d.counterKeys.Add(kv.Key); d.counterValues.Add(kv.Value); }
            foreach (ClueData c in InventoryManager.Instance.Clues) d.clues.Add(c.id);
            return d;
        }

        public bool Save()
        {
            try
            {
                string json = JsonUtility.ToJson(Capture(), true);
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                File.WriteAllText(TempPath, json);
                if (File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(TempPath, SavePath);
                LastError = null;
                SaveCount++;
                Saved?.Invoke();
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                Debug.LogWarning("[Save] write failed: " + e.Message);
                return false;
            }
        }

        // ------------------------------------------------------------------ read

        public static bool HasSave => File.Exists(SavePath) || File.Exists(BackupPath);

        /// <summary>Reads the save (falls back to the backup). Returns null and an error message if both are unusable.</summary>
        public static SaveData Read(out string error)
        {
            error = null;
            foreach (string path in new[] { SavePath, BackupPath })
            {
                if (!File.Exists(path)) continue;
                try
                {
                    var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                    if (d == null || d.flags == null) { error = "Kayıt dosyası bozuk."; continue; }
                    if (d.version > CurrentVersion) { error = "Kayıt, oyunun daha yeni bir sürümüne ait."; continue; }
                    return d;
                }
                catch (Exception e)
                {
                    error = "Kayıt dosyası okunamadı: " + e.Message;
                }
            }
            return null;
        }

        public static void DeleteSave()
        {
            foreach (string p in new[] { SavePath, BackupPath, TempPath })
                if (File.Exists(p)) File.Delete(p);
        }

        /// <summary>Apply a save to the freshly loaded scene. Runs over two frames (floor activation first).</summary>
        public IEnumerator Restore(SaveData d)
        {
            restoring = true;
            tutorialDone = d.tutorialDone;
            carriedPlaySeconds = d.playSeconds;
            sessionStart = Time.unscaledTime;

            InventoryManager.Instance.LoadClues(d.clues);
            var counters = new List<KeyValuePair<string, int>>();
            for (int i = 0; i < d.counterKeys.Count && i < d.counterValues.Count; i++)
                counters.Add(new KeyValuePair<string, int>(d.counterKeys[i], d.counterValues[i]));

            FloorManager.Instance.SetCurrentFloor(d.floor);   // activates the floor (and its neighbours)
            ElevatorController.Instance.RestoreAt(d.floor);
            yield return null;                                 // let newly active objects run Awake/Start

            ProgressionManager.Instance.Restore(d.flags, counters);

            FloorEntry f = FloorManager.Instance.Current;
            PlayerController p = PlayerController.Instance;
            if (f != null && f.spawnPoint != null && p != null)
            {
                p.ResetPosture();
                p.Teleport(f.spawnPoint.position, f.spawnPoint.rotation);
                var rig = p.GetComponent<PlayerCameraRig>();
                if (rig != null) rig.SetYaw(f.spawnPoint.eulerAngles.y);
                if (CaptureManager.Instance != null) CaptureManager.Instance.SetCheckpoint(f.spawnPoint.position, f.spawnPoint.rotation);
            }
            if (CaptureManager.Instance != null) CaptureManager.Instance.RestoreCount(d.captures);
            yield return null;
            restoring = false;
        }
    }
}
