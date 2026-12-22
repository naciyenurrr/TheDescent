using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 2, the Hunters: they work as a pair. The one who sees the player chases; the one who is
    /// called does not run to the same spot but blocks the only way out (<see cref="GuardState.CutOff"/>).
    /// When the chase is over it keeps the exit a little longer, then goes back on patrol.
    /// </summary>
    public class HunterTeam : GuardBehaviour
    {
        [Tooltip("Where the partner stands; its forward is the direction it watches.")]
        [SerializeField] private Transform cutOffPoint;
        [Tooltip("Seconds the exit stays blocked after the partner lost the player.")]
        [SerializeField] private float cutOffWait = 8f;

        private GuardAI partner;
        private float leaveAt;

        public void Configure(Transform point) => cutOffPoint = point;

        public override bool OnAlert(Vector3 position, GuardAI caller)
        {
            if (caller == null || cutOffPoint == null) return false; // an alarm: both come to look
            partner = caller;
            leaveAt = Time.time + cutOffWait;
            Guard.GoTo(cutOffPoint.position, Guard.Config.chaseSpeed, GuardState.CutOff);
            return true;
        }

        public override bool Think(float dt)
        {
            if (Guard.State != GuardState.CutOff) return false;
            if (Guard.Suspicion >= 1f) return false; // the player ran into the trap: the shared logic chases

            if (partner != null && partner.State == GuardState.Chase) leaveAt = Time.time + cutOffWait;
            if (Guard.HasArrived) Guard.Turn(cutOffPoint.rotation, dt);
            else if (Guard.StateTime < 20f) return true; // still on the way
            if (Time.time >= leaveAt) Guard.GiveUp();
            return true;
        }
    }
}
