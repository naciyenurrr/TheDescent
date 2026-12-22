using TheDescent.Puzzles;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 4, the Boilerman: he looks after the machines more than the prisoners. When the hall lights
    /// are switched off he walks to the panel and switches them on again (<see cref="GuardState.Repair"/>).
    /// The player can use this to lure him away. Seeing or hearing the player still comes first.
    /// </summary>
    public class MechanicBehaviour : GuardBehaviour
    {
        [SerializeField] private PowerGrid grid;
        [SerializeField] private Transform panel;
        [Tooltip("Seconds of darkness before he sets off.")]
        [SerializeField] private float noticeDelay = 6f;
        [Tooltip("Seconds of work at the panel.")]
        [SerializeField] private float repairSeconds = 4f;

        private float darkFor;
        private float worked;

        public void Configure(PowerGrid powerGrid, Transform panelSpot) { grid = powerGrid; panel = panelSpot; }

        public override void OnGuardReset() { darkFor = 0f; worked = 0f; }

        public override bool Think(float dt)
        {
            bool broken = grid != null && grid.LightsNeedRepair;
            darkFor = broken ? darkFor + dt : 0f;

            if (Guard.State == GuardState.Repair)
            {
                if (Guard.HasHeardNoise || Guard.Suspicion >= Guard.Config.investigateThreshold) return false;
                if (!broken) { Guard.GiveUp(); return true; }
                if (!Guard.HasArrived)
                {
                    if (Guard.StateTime > 40f) { darkFor = 0f; Guard.GiveUp(); }
                    return true;
                }
                Guard.Turn(panel.rotation, dt);
                worked += dt;
                if (worked < repairSeconds) return true;
                grid.RestoreLights();
                HUDController.Notify("Kazancı ışıkları yeniden açtı.");
                Guard.GiveUp();
                return true;
            }

            bool free = Guard.State == GuardState.Patrol || Guard.State == GuardState.Idle || Guard.State == GuardState.Return;
            if (!free || darkFor < noticeDelay || Guard.HasHeardNoise) return false;
            worked = 0f;
            Guard.GoTo(panel.position, Guard.Config.investigateSpeed, GuardState.Repair);
            HUDController.Notify("Kazancı karanlığı fark etti. Şalter odasına yürüyor.");
            return true;
        }
    }
}
