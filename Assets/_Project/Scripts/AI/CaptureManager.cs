using System.Collections;
using TheDescent.Animation;
using TheDescent.Core;
using TheDescent.Player;
using TMPro;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// What happens when an enemy catches the player — a soft failure, not a game over:
    /// the screen fades to black with a line that belongs to this enemy, the player wakes at the last
    /// checkpoint and every enemy on the floor starts again unaware. Progress is kept; what is lost is time and
    /// position, and on floor 2 also the last paper. Walking enemies report through <see cref="GuardAI.PlayerCaptured"/>,
    /// everything else (<see cref="FloorThreat"/>) calls <see cref="Take"/>.
    ///
    /// Also finds the strongest threat of the floor, for the HUD, the music and the heartbeat.
    /// </summary>
    public class CaptureManager : MonoBehaviour
    {
        public static CaptureManager Instance { get; private set; }

        [SerializeField] private CanvasGroup fade;
        [SerializeField] private TMP_Text fadeLabel;
        [SerializeField] private CharacterAnimator playerBody;

        private static readonly string[] CaptureLines =
        {
            "Bir el omzuna kapandı. Sonra karanlık.",
            "\"Denek 41 bölge dışında.\" Kelepçenin soğuğu, sonra hiçbir şey.",
            "Uyandığında baş ağrısı ve tanıdık bir duvar.",
        };

        private Vector3 checkpointPosition;
        private Quaternion checkpointRotation;
        private bool hasCheckpoint;
        private bool capturing;
        private int captureCount;

        public int CaptureCount => captureCount;
        /// <summary>Level of the strongest threat on this floor, 0..1.</summary>
        public float Threat { get; private set; }
        /// <summary>True while an enemy is after the player.</summary>
        public bool Hunted { get; private set; }
        /// <summary>What the strongest threat calls itself, and what helps against it (HUD). Null = nothing special.</summary>
        public string ThreatLabel { get; private set; }
        public string ThreatHint { get; private set; }
        /// <summary>How full the HUD bar is.</summary>
        public float ThreatFill { get; private set; }
        public bool IsCapturing => capturing;
        /// <summary>After a respawn guards ignore the player for a moment, so a capture never chains into another.</summary>
        public static float GraceUntil { get; private set; }
        [SerializeField] private float respawnGrace = 4f;

        public void Configure(CanvasGroup fadeGroup, TMP_Text label, CharacterAnimator body)
        {
            fade = fadeGroup; fadeLabel = label; playerBody = body;
        }

        private void Awake()
        {
            Instance = this;
            GraceUntil = 0f; // statics survive play sessions when domain reload is off
            if (fade != null) { fade.alpha = 0f; fade.blocksRaycasts = false; }
        }

        private void OnEnable() => GuardAI.PlayerCaptured += OnCaptured;
        private void OnDisable() => GuardAI.PlayerCaptured -= OnCaptured;

        private void Start()
        {
            if (FloorManager.Instance != null)
            {
                FloorManager.Instance.FloorChanged += OnFloorChanged;
                if (FloorManager.Instance.Current != null) OnFloorChanged(FloorManager.Instance.Current);
            }
        }

        private void OnDestroy()
        {
            if (FloorManager.Instance != null) FloorManager.Instance.FloorChanged -= OnFloorChanged;
            if (Instance == this) Instance = null;
        }

        private void OnFloorChanged(FloorEntry floor)
        {
            if (floor.spawnPoint != null) SetCheckpoint(floor.spawnPoint.position, floor.spawnPoint.rotation);
        }

        public void RestoreCount(int count) => captureCount = count;

        public void SetCheckpoint(Vector3 position, Quaternion rotation)
        {
            checkpointPosition = position;
            checkpointRotation = rotation;
            hasCheckpoint = true;
        }

        private void Update()
        {
            float threat = 0f;
            bool hunted = false;
            GuardAI strongest = null;
            Vector3 here = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            var guards = GuardAI.All;
            for (int i = 0; i < guards.Count; i++)
            {
                if (!FloorThreat.SameFloor(guards[i].transform.position, here)) continue; // the floors above and below are switched on too
                if (guards[i].Suspicion > threat) { threat = guards[i].Suspicion; strongest = guards[i]; }
                if (guards[i].State == GuardState.Chase) { hunted = true; strongest = guards[i]; }
            }
            ThreatFill = hunted ? 1f : threat;
            ThreatHint = strongest != null ? strongest.HudHint : null;
            ThreatLabel = strongest == null || !hunted && threat < 0.35f ? "" : strongest.HudLabel ?? (hunted ? "FARK EDİLDİN — KAÇ" : "ŞÜPHE");
            var others = FloorThreat.Active;
            for (int i = 0; i < others.Count; i++)
            {
                FloorThreat t = others[i];
                if (!t.Here) { if (t.Level > 0f) t.ResetThreat(); continue; } // left behind
                if (!t.Hunting && (hunted || t.Level <= threat)) continue;
                threat = t.Level; hunted |= t.Hunting;
                ThreatFill = t.Level; ThreatHint = t.Hint; ThreatLabel = t.Label;
            }
            Threat = threat;
            Hunted = hunted;
            PlayerPresentation.Hunted = hunted;
            CatchFall();
        }

        /// <summary>Safety net: whoever ends up below the floor (pushed through a wall, for instance) is put back at the checkpoint.</summary>
        private void CatchFall()
        {
            if (!hasCheckpoint || capturing || !GameStateManager.Instance.IsPlaying) return;
            var player = PlayerController.Instance;
            var floor = FloorManager.Instance != null ? FloorManager.Instance.Current : null;
            if (player == null || floor == null || player.transform.position.y > floor.root.transform.position.y - 3f) return;
            Debug.LogWarning("Player below the floor: returned to the checkpoint.");
            player.Teleport(checkpointPosition, checkpointRotation);
        }

        private void OnCaptured(GuardAI guard)
        {
            if (capturing) return;
            string line = guard.TakePlayer();
            StartCoroutine(CaptureRoutine(line ?? CaptureLines[captureCount % CaptureLines.Length]));
        }

        /// <summary>Caught by something that is not a walking enemy. The line is shown on the black screen.</summary>
        public void Take(string line)
        {
            if (!capturing) StartCoroutine(CaptureRoutine(line));
        }

        private IEnumerator CaptureRoutine(string line)
        {
            capturing = true;
            captureCount++;
            GameStateManager.Instance.SetState(GameState.Cutscene);
            if (playerBody != null) playerBody.IsCaptured = true;

            yield return new WaitForSeconds(1.2f); // see the guard, hands go up

            fadeLabel.text = line;
            fade.blocksRaycasts = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.5f) { fade.alpha = t; yield return null; }
            fade.alpha = 1f;

            // While black: move the player, reset the enemies.
            if (playerBody != null) playerBody.IsCaptured = false;
            var player = PlayerController.Instance;
            if (player != null)
            {
                player.ResetPosture();
                if (hasCheckpoint) player.Teleport(checkpointPosition, checkpointRotation);
            }
            var guards = GuardAI.All;
            Vector3 respawnAt = player != null ? player.transform.position : checkpointPosition;
            for (int i = 0; i < guards.Count; i++) guards[i].ResetGuard(respawnAt);
            var others = FloorThreat.Active;
            for (int i = 0; i < others.Count; i++) others[i].ResetThreat();

            yield return new WaitForSeconds(2.2f);
            for (float t = 1f; t > 0f; t -= Time.deltaTime * 1.2f) { fade.alpha = t; yield return null; }
            fade.alpha = 0f;
            fade.blocksRaycasts = false;
            GraceUntil = Time.time + respawnGrace;
            GameStateManager.Instance.SetState(GameState.Playing);
            capturing = false;
        }
    }
}
