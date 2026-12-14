using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Tuning for one kind of guard. Different guardians (a blind listener, a fast hunter, a slow
    /// mechanical patrol) are different assets, not different code.
    /// Create via: Assets > Create > The Descent > Guard Config
    /// </summary>
    [CreateAssetMenu(menuName = "The Descent/Guard Config", fileName = "Guard_")]
    public class GuardConfig : ScriptableObject
    {
        public string displayName = "Gardiyan";

        [Header("Vision (viewDistance 0 = blind)")]
        public float viewDistance = 14f;
        [Range(10f, 180f)] public float viewAngle = 100f;
        [Tooltip("Inside this distance the guard notices the player even outside the cone (peripheral sense).")]
        public float peripheralDistance = 1.8f;
        [Tooltip("Crouching shrinks the distance at which the player can be seen.")]
        [Range(0.2f, 1f)] public float crouchVisibility = 0.6f;
        public float eyeHeight = 1.65f;

        [Header("Suspicion")]
        [Tooltip("Seconds of full, close view before the guard is certain (chase starts).")]
        public float secondsToDetect = 1.1f;
        [Tooltip("How fast suspicion fades when the player is out of sight (per second).")]
        public float suspicionDecay = 0.25f;
        [Tooltip("Suspicion above this makes the guard walk over to look.")]
        [Range(0f, 1f)] public float investigateThreshold = 0.35f;

        [Header("Hearing")]
        [Tooltip("Multiplier on every noise's loudness. 0 = deaf, 2 = very sharp ears.")]
        public float hearing = 1f;
        [Tooltip("Noises quieter than this (after the multiplier) are ignored.")]
        [Range(0f, 1f)] public float hearingThreshold = 0.12f;
        [Tooltip("0 = a noise only makes the guard investigate. >0 = every noise adds loudness × this to suspicion, " +
                 "so repeated noise can start a chase without sight (blind guardians).")]
        public float noiseSuspicion = 0f;
        [Tooltip("Seconds between the guard's idle sound (clicks, breathing). 0 = silent.")]
        public float idleSoundInterval = 0f;

        [Header("Movement (m/s)")]
        public float patrolSpeed = 1.4f;
        public float investigateSpeed = 2.0f;
        public float chaseSpeed = 4.4f;
        [Tooltip("Pause at each patrol point.")]
        public float waitAtPoint = 2.5f;

        [Header("Chase & search")]
        [Tooltip("How long the guard keeps chasing after losing sight.")]
        public float loseSightTime = 3f;
        public float searchDuration = 12f;
        public float searchRadius = 6f;
        public float captureDistance = 1.3f;
        [Tooltip("Other guards within this radius are called when this guard starts a chase.")]
        public float alertRadius = 22f;

        [Header("Look")]
        [Tooltip("A visible torch cone makes the guard's view readable to the player.")]
        public bool torch = true;
        public Color torchColor = new Color(1f, 0.92f, 0.75f);
    }
}
