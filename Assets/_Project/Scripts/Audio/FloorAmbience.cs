using System;
using TheDescent.Core;
using UnityEngine;

namespace TheDescent.Audio
{
    /// <summary>
    /// The sound of each floor: one looping bed that cross-fades when the floor changes, plus now and then a noise from
    /// somewhere else in the building (a creak, pipes, a door), placed in 3D around the listener.
    /// </summary>
    public class FloorAmbience : MonoBehaviour
    {
        [Serializable]
        public class Bed
        {
            public int floor;
            public AudioClip loop;
            [Range(0f, 1f)] public float volume = 0.4f;
            [Tooltip("Noises that fit this floor.")]
            public AudioClip[] distant;
            [Tooltip("Seconds between two distant noises (min, max).")]
            public Vector2 every = new Vector2(14f, 34f);
        }

        [SerializeField] private Bed[] beds;
        [SerializeField] private AudioSource a, b, far;
        [SerializeField] private float fadeSeconds = 3f;
        [SerializeField] private float farVolume = 0.5f;

        private Bed current;
        private AudioSource playing;
        private float nextNoise;

        public void Configure(Bed[] floors, AudioSource first, AudioSource second, AudioSource distant) { beds = floors; a = first; b = second; far = distant; }

        private void Start()
        {
            FloorManager.Instance.FloorChanged += OnFloor;
            if (FloorManager.Instance.Current != null) OnFloor(FloorManager.Instance.Current);
        }

        private void OnDestroy() { if (FloorManager.Instance != null) FloorManager.Instance.FloorChanged -= OnFloor; }

        private void OnFloor(FloorEntry entry)
        {
            Bed next = Array.Find(beds, x => x.floor == entry.data.floorNumber);
            if (next == null || next == current) return;
            current = next;
            playing = playing == a ? b : a;
            playing.clip = next.loop; playing.volume = 0f; playing.Play();
            nextNoise = Time.time + UnityEngine.Random.Range(6f, 14f);
        }

        private void Update()
        {
            if (current == null) return;
            float level = AudioSettingsManager.Instance != null ? AudioSettingsManager.Instance.Level(SoundCategory.Ambient) : 1f;
            float step = Time.unscaledDeltaTime / fadeSeconds;
            Fade(a, playing == a ? current.volume * level : 0f, step);
            Fade(b, playing == b ? current.volume * level : 0f, step);

            if (Time.time < nextNoise || current.distant.Length == 0) return;
            nextNoise = Time.time + UnityEngine.Random.Range(current.every.x, current.every.y);
            Camera cam = Camera.main;
            if (cam == null || GameStateManager.Instance == null || !GameStateManager.Instance.IsPlaying) return;
            Vector2 dir = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(9f, 16f);
            far.transform.position = cam.transform.position + new Vector3(dir.x, UnityEngine.Random.Range(1f, 5f), dir.y);
            far.pitch = UnityEngine.Random.Range(0.85f, 1.1f);
            far.PlayOneShot(current.distant[UnityEngine.Random.Range(0, current.distant.Length)], farVolume * level);
        }

        private static void Fade(AudioSource s, float target, float step)
        {
            s.volume = Mathf.MoveTowards(s.volume, target, step);
            if (s.volume <= 0f && target <= 0f && s.isPlaying) s.Stop();
        }
    }
}
