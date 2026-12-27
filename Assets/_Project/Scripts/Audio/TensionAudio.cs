using TheDescent.AI;
using TheDescent.Core;
using UnityEngine;

namespace TheDescent.Audio
{
    /// <summary>
    /// Danger you can hear before you see it. A low string layer follows how suspicious the guards are, and the player's
    /// own heartbeat starts when a guard is near, faster and louder the closer it comes. Nothing ever jumps out.
    /// </summary>
    public class TensionAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource music, heart;
        [SerializeField] private float nearDistance = 9f;
        [SerializeField] private float musicVolume = 0.5f, heartVolume = 0.55f;
        [SerializeField] private CanvasGroup vignette;

        /// <summary>0 = safe, 1 = a guard within reach or hunting.</summary>
        public float Danger { get; private set; }

        public void Configure(AudioSource musicLoop, AudioSource heartbeat, CanvasGroup redEdge) { music = musicLoop; heart = heartbeat; vignette = redEdge; }

        private void Update()
        {
            CaptureManager cm = CaptureManager.Instance;
            bool playing = GameStateManager.Instance != null && GameStateManager.Instance.IsPlaying;
            float threat = 0f, near = 0f;
            if (cm != null && playing)
            {
                threat = cm.Hunted ? 1f : cm.Threat;
                for (int i = 0; i < GuardAI.All.Count; i++)
                {
                    GuardAI g = GuardAI.All[i];
                    // The clerk at his desk is nobody to fear until he stands up.
                    if (g == null || g.State == GuardState.Idle && threat < 0.05f || Mathf.Abs(g.transform.position.y - g.Player.position.y) > 3f) continue;
                    near = Mathf.Max(near, 1f - g.DistanceToPlayer / nearDistance);
                }
            }
            Danger = Mathf.MoveTowards(Danger, Mathf.Clamp01(Mathf.Max(threat, near * 0.8f)), Time.unscaledDeltaTime * (threat > Danger ? 1.4f : 0.45f));

            AudioSettingsManager settings = AudioSettingsManager.Instance;
            Drive(music, Mathf.Max(0f, Danger - 0.2f) * 1.25f * musicVolume * (settings != null ? settings.Level(SoundCategory.Music) : 1f));
            Drive(heart, Mathf.Max(0f, Danger - 0.1f) * heartVolume * (settings != null ? settings.Level(SoundCategory.Sfx) : 1f));
            heart.pitch = 0.85f + 0.55f * Danger;
            if (vignette != null) vignette.alpha = Mathf.Max(0f, Danger - 0.35f) * 0.55f;
        }

        private static void Drive(AudioSource s, float volume)
        {
            s.volume = volume;
            if (volume > 0.005f && !s.isPlaying) s.Play();
            else if (volume <= 0.005f && s.isPlaying) s.Pause();
        }
    }
}
