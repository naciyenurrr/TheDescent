using TheDescent.Core;
using TheDescent.Puzzles;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 5, the Pruner: does not patrol. He stands still between the plant beds
    /// (<see cref="GuardState.Ambush"/>) and only strikes when the player comes close or makes noise.
    /// After every hunt he hides somewhere else. He never leaves the greenhouse and he runs from steam
    /// (<see cref="GuardState.Flee"/>), so a burst pipe is dangerous for him too.
    /// </summary>
    public class AmbushBehaviour : GuardBehaviour
    {
        [SerializeField] private Transform[] hidingSpots;
        [SerializeField] private SteamCloud steam;
        [SerializeField] private Transform territoryCentre;
        [SerializeField] private Vector2 territorySize = new Vector2(28f, 16.6f);
        [Tooltip("He stays asleep until this flag is set.")]
        [SerializeField] private string wakeFlag;
        [Tooltip("How much of his view distance he uses while hiding.")]
        [Range(0.1f, 1f)] [SerializeField] private float ambushSight = 0.45f;
        [SerializeField] private float steamFear = 10f;
        [SerializeField] private float fleeSpeed = 4.8f;

        private int spot;
        private bool awake;

        public void Configure(Transform[] spots, SteamCloud cloud, Transform centre, string flag)
        {
            hidingSpots = spots; steam = cloud; territoryCentre = centre; wakeFlag = flag;
        }

        private bool PlayerInTerritory
        {
            get
            {
                Vector3 d = Guard.Player.position - territoryCentre.position;
                return Mathf.Abs(d.x) < territorySize.x * 0.5f && Mathf.Abs(d.z) < territorySize.y * 0.5f && Mathf.Abs(d.y) < 4f;
            }
        }

        public override void OnGuardReset() => Hide(false);

        public override bool Think(float dt)
        {
            if (!awake && !TryWake()) return true;

            bool inside = PlayerInTerritory;
            Guard.FootstepHearingScale = inside ? 1f : 0f;
            Guard.SightScale = !inside ? 0f : Guard.State == GuardState.Ambush ? ambushSight : 1f;

            if (steam != null && steam.Active && Guard.State != GuardState.Flee &&
                (steam.transform.position - transform.position).sqrMagnitude < steamFear * steamFear)
            {
                Guard.SetSuspicion(0f);
                spot = FarthestFrom(steam.transform.position);
                Guard.GoTo(hidingSpots[spot].position, fleeSpeed, GuardState.Flee);
                return true;
            }

            switch (Guard.State)
            {
                case GuardState.Flee:
                    Guard.SetSuspicion(0f);
                    if (Guard.HasArrived && !steam.Active) Guard.Hold(GuardState.Ambush);
                    return true;

                case GuardState.Ambush:
                    if (Guard.HasHeardNoise || Guard.Suspicion >= 1f) return false; // strike
                    if (Guard.HasArrived) Guard.Turn(hidingSpots[spot].rotation, dt);
                    return true;

                case GuardState.Chase:
                case GuardState.Investigate:
                case GuardState.Search:
                    if (inside) return false;
                    Hide(true);
                    return true;

                default: // patrol, idle, return: go and hide somewhere else
                    Hide(true);
                    return true;
            }
        }

        private bool TryWake()
        {
            if (!string.IsNullOrEmpty(wakeFlag) && !ProgressionManager.Instance.HasFlag(wakeFlag))
            {
                Guard.SightScale = 0f;
                Guard.SetSuspicion(0f);
                if (Guard.State != GuardState.Ambush) Guard.Hold(GuardState.Ambush);
                return false;
            }
            awake = true;
            HUDController.Notify("Yaprakların arasında bir makas sesi. Budayıcı saklanıyor: yatakların arkasından uzak dur, koşma.");
            return true;
        }

        private void Hide(bool elsewhere)
        {
            Guard.SetSuspicion(0f);
            if (elsewhere) spot = (spot + Random.Range(1, hidingSpots.Length)) % hidingSpots.Length;
            Guard.GoTo(hidingSpots[spot].position, Guard.Config.patrolSpeed, GuardState.Ambush);
        }

        private int FarthestFrom(Vector3 point)
        {
            int best = 0; float bestD = -1f;
            for (int i = 0; i < hidingSpots.Length; i++)
            {
                float d = (hidingSpots[i].position - point).sqrMagnitude;
                if (d > bestD) { bestD = d; best = i; }
            }
            return best;
        }
    }
}
