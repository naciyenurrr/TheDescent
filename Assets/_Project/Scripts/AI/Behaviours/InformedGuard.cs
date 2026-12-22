using TheDescent.Core;
using TheDescent.Puzzles;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 3, the night guard: lazy on his own, dangerous when someone talks. After a report he checks
    /// the spot, and if the player is gone he asks the informant (<see cref="GuardState.Question"/>).
    /// If the informant can still see the player, he sends the guard straight there, once per report.
    /// Unmasking the informant takes this away from him.
    /// </summary>
    public class InformedGuard : GuardBehaviour
    {
        [SerializeField] private WardWitness informant;
        [SerializeField] private string decidedFlag = "F3_DECIDED";
        [Tooltip("Seconds of searching before he goes to ask.")]
        [SerializeField] private float searchBeforeAsking = 5f;
        [SerializeField] private float questionSeconds = 3f;

        private bool reportOpen;
        private float asked;

        public void Configure(WardWitness who) => informant = who;

        private bool CanAsk => informant != null && informant.isActiveAndEnabled && !ProgressionManager.Instance.HasFlag(decidedFlag);

        public override void OnGuardReset() => reportOpen = false;

        public override bool OnAlert(Vector3 position, GuardAI caller)
        {
            reportOpen = true;
            return false; // the shared logic walks to the reported spot
        }

        public override bool Think(float dt)
        {
            if (Guard.State == GuardState.Search && reportOpen && CanAsk && Guard.StateTime > searchBeforeAsking && !Guard.CanSeePlayerNow)
            {
                reportOpen = false;
                asked = 0f;
                Vector3 beside = informant.transform.position + informant.transform.forward * 1.2f;
                Guard.GoTo(beside, Guard.Config.investigateSpeed, GuardState.Question);
                return true;
            }
            if (Guard.State != GuardState.Question) return false;
            if (Guard.HasHeardNoise || Guard.Suspicion >= Guard.Config.investigateThreshold) return false;
            if (!CanAsk || Guard.StateTime > 25f) { Guard.GiveUp(); return true; }
            if (!Guard.HasArrived) return true;

            Vector3 to = informant.transform.position - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) Guard.Turn(Quaternion.LookRotation(to), dt);
            asked += dt;
            if (asked < questionSeconds) return true;
            if (informant.SeesPlayer()) Guard.LookInto(Guard.Player.position);
            else Guard.GiveUp();
            return true;
        }
    }
}
