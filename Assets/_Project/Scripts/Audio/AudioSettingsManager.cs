using System.Collections.Generic;
using UnityEngine;

namespace TheDescent.Audio
{
    public enum SoundCategory { Sfx, Music, Ambient }

    [System.Serializable]
    public class AudioOptions
    {
        public int master = 10, music = 8, sfx = 10, ambient = 8; // 0..10 (×10 %)
    }

    /// <summary>
    /// Master / Music / SFX / Ambient volume without an AudioMixer: every AudioSource's designed volume
    /// is remembered once and multiplied by its category's setting; Master drives AudioListener.volume.
    /// PlayOneShot volumes are multiplied by the source volume, so one-shots follow the setting too.
    /// Saved in PlayerPrefs (settings belong to the machine, not to the save slot).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class AudioSettingsManager : MonoBehaviour
    {
        private const string PrefsKey = "TheDescent.Audio.v1";
        public static AudioSettingsManager Instance { get; private set; }

        public AudioOptions Options { get; private set; } = new AudioOptions();

        private readonly List<(AudioSource source, float baseVolume, SoundCategory category)> sources = new List<(AudioSource, float, SoundCategory)>();

        private void Awake()
        {
            Instance = this;
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, Options);
        }

        private void Start()
        {
            foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SoundTag tag = s.GetComponent<SoundTag>();
                sources.Add((s, s.volume, tag != null ? tag.category : SoundCategory.Sfx));
            }
            Apply();
        }

        public void Apply()
        {
            AudioListener.volume = Options.master / 10f;
            foreach (var e in sources)
            {
                if (e.source == null) continue;
                e.source.volume = e.baseVolume * Level(e.category);
            }
        }

        public float Level(SoundCategory c) =>
            (c == SoundCategory.Music ? Options.music : c == SoundCategory.Ambient ? Options.ambient : Options.sfx) / 10f;

        public void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Options));
            PlayerPrefs.Save();
        }

        public int SourceCount => sources.Count;
    }
}
