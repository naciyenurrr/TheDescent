using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// Tracks story progress as a set of named flags, e.g. "F7_READ_INTAKE_FORM".
    ///
    /// Why flags? Dialogue, puzzles and the elevator never talk to each other directly.
    /// A puzzle just sets a flag; the elevator listens for the flag it needs. This keeps
    /// every system independent and makes the whole progression easy to save (a list of strings).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance { get; private set; }

        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly Dictionary<string, int> counters = new Dictionary<string, int>();

        /// <summary>Raised whenever a flag is set or cleared. Argument: flag id.</summary>
        public event Action<string> FlagChanged;

        public IReadOnlyCollection<string> Flags => flags;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool HasFlag(string id) => !string.IsNullOrEmpty(id) && flags.Contains(id);

        public void SetFlag(string id)
        {
            if (string.IsNullOrEmpty(id) || !flags.Add(id)) return;
            FlagChanged?.Invoke(id);
        }

        public void ClearFlag(string id)
        {
            if (string.IsNullOrEmpty(id) || !flags.Remove(id)) return;
            FlagChanged?.Invoke(id);
        }

        /// <summary>Simple integer counters, e.g. how many wrong answers a guardian received.</summary>
        public int GetCounter(string id) => counters.TryGetValue(id, out int v) ? v : 0;

        public int IncrementCounter(string id)
        {
            int value = GetCounter(id) + 1;
            counters[id] = value;
            return value;
        }

        public void ResetCounter(string id) => counters.Remove(id);

        /// <summary>Adds (or, with a negative delta, subtracts) from a counter. Counters may go below zero.</summary>
        public int AddCounter(string id, int delta)
        {
            int value = GetCounter(id) + delta;
            counters[id] = value;
            return value;
        }

        /// <summary>Used by the save system to restore progress.</summary>
        public IReadOnlyDictionary<string, int> Counters => counters;

        /// <summary>Raised once after a save was restored (listeners re-sync with the loaded flags).</summary>
        public event Action Restored;

        /// <summary>Replace all flags and counters with saved ones, then raise <see cref="Restored"/>.
        /// FlagChanged is NOT raised per flag: one-shot reactions (alarms, notifications) must not replay.</summary>
        public void Restore(IEnumerable<string> savedFlags, IEnumerable<KeyValuePair<string, int>> savedCounters)
        {
            LoadFlags(savedFlags);
            counters.Clear();
            foreach (var kv in savedCounters) counters[kv.Key] = kv.Value;
            Restored?.Invoke();
        }

        public void LoadFlags(IEnumerable<string> savedFlags)
        {
            flags.Clear();
            foreach (string f in savedFlags) flags.Add(f);
        }
    }
}
