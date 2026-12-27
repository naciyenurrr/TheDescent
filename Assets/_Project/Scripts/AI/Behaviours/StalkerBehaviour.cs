using System;
using TheDescent.Core;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 1, the Shadow: the rules are turned around. It matters what the PLAYER sees.
    /// Unseen it closes in (<see cref="GuardState.Stalk"/>); inside the player's view it stands still
    /// (<see cref="GuardState.Frozen"/>); a long stare drives it back (<see cref="GuardState.Flee"/>).
    /// It cannot enter lit places (cut out of this floor's NavMesh), so the shutdown station is safe.
    /// </summary>
    public class StalkerBehaviour : GuardBehaviour
    {
        [Serializable]
        public struct SafeZone { public Transform centre; public float radius; }

        [SerializeField] private SafeZone[] litPlaces;
        [SerializeField] private Transform[] darkCorners;
        [SerializeField] private LayerMask sightBlockers = ~0;
        [SerializeField] private string wakeFlag;
        [SerializeField] private string sleepFlag;
        [SerializeField] private float stalkSpeed = 2.7f;
        [Tooltip("Farther away it is lost in the dark, so looking that way does not stop it.")]
        [SerializeField] private float seenDistance = 16f;
        [Tooltip("Seconds of being looked at before it backs off.")]
        [SerializeField] private float stareToDriveBack = 4f;
        [SerializeField] private float fleeSpeed = 5f;
        [Tooltip("The HUD bar starts to fill at this distance.")]
        [SerializeField] private float feltDistance = 14f;

        private Camera view;
        private bool awake;
        private float stared;

        public void Configure(SafeZone[] lit, Transform[] corners, LayerMask blockers, string wake, string sleep)
        {
            litPlaces = lit; darkCorners = corners; sightBlockers = blockers; wakeFlag = wake; sleepFlag = sleep;
        }

        public override string HudHint => "ona dön ya da ışığa gir";

        public override string HudLabel => Guard.State == GuardState.Frozen ? "GÖLGE DURDU — GÖZÜNÜ AYIRMA" : "GÖLGE YAKLAŞIYOR";
        public override string OnPlayerTaken() => "Sırtını döndüğün anda karanlık üstüne kapandı.\nEn başta, ışığın altında uyandın.";

        public override void OnGuardReset() => stared = 0f;

        // It never hears or answers alarms: everything is decided here, so Think always returns true.
        public override bool OnAlert(Vector3 position, GuardAI caller) => true;

        public override bool Think(float dt)
        {
            var progress = ProgressionManager.Instance;
            if (!progress.HasFlag(wakeFlag) || progress.HasFlag(sleepFlag))
            {
                awake = false;
                Guard.SetSuspicion(0f);
                if (Guard.State != GuardState.Idle) Guard.Hold(GuardState.Idle);
                return true;
            }
            if (!awake)
            {
                awake = true;
                HUDController.Notify("Karanlıkta biri var. Ona dönükken kımıldamıyor, arkandan yaklaşıyor. Işığa giremiyor.");
            }

            bool playerSafe = LitZone(Guard.Player.position) >= 0 || Time.time < CaptureManager.GraceUntil;
            Guard.SetSuspicion(playerSafe ? 0f : Mathf.Min(0.95f, 1f - Guard.DistanceToPlayer / feltDistance));

            if (Guard.State == GuardState.Flee)
            {
                if (Guard.HasArrived || Guard.StateTime > 8f) { stared = 0f; Guard.Hold(GuardState.Stalk); }
                return true;
            }

            if (PlayerLooksAtMe())
            {
                stared += dt;
                if (Guard.State != GuardState.Frozen) Guard.Hold(GuardState.Frozen);
                if (stared >= stareToDriveBack) Guard.GoTo(FarthestCorner(), fleeSpeed, GuardState.Flee);
                return true;
            }
            stared = Mathf.Max(0f, stared - dt * 0.5f);

            if (!playerSafe && Guard.DistanceToPlayer <= Guard.Config.captureDistance) { Guard.CapturePlayer(); return true; }

            Vector3 goal = OutsideLight(Guard.Player.position);
            Guard.GoTo(goal, stalkSpeed, GuardState.Stalk);
            return true;
        }

        /// <summary>The player's own view cone (camera frustum) plus a line-of-sight raycast.</summary>
        private bool PlayerLooksAtMe()
        {
            if (view == null) view = Camera.main;
            if (view == null || Guard.DistanceToPlayer > seenDistance) return false;
            // Third-person camera: something between the camera and the player's back is on screen,
            // but the character is not facing it. Only what lies ahead of the player counts as seen.
            Vector3 toMe = transform.position - Guard.Player.position; toMe.y = 0f;
            if (Vector3.Dot(toMe, view.transform.forward) <= 0f) return false;
            return PointVisible(transform.position + Vector3.up * 1.2f) || PointVisible(transform.position + Vector3.up * 1.7f);
        }

        private bool PointVisible(Vector3 point)
        {
            Vector3 v = view.WorldToViewportPoint(point);
            if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) return false;
            return !Physics.Linecast(view.transform.position, point, sightBlockers, QueryTriggerInteraction.Ignore);
        }

        private int LitZone(Vector3 p)
        {
            for (int i = 0; i < litPlaces.Length; i++)
            {
                Vector3 d = p - litPlaces[i].centre.position;
                if (Mathf.Abs(d.y) < 4f && d.x * d.x + d.z * d.z < litPlaces[i].radius * litPlaces[i].radius) return i;
            }
            return -1;
        }

        /// <summary>The player's position, or the edge of the light if the player stands in one.</summary>
        private Vector3 OutsideLight(Vector3 target)
        {
            int zone = LitZone(target);
            if (zone < 0) return target;
            Vector3 centre = litPlaces[zone].centre.position;
            Vector3 dir = transform.position - centre; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            Vector3 edge = centre + dir.normalized * (litPlaces[zone].radius + 4f);
            edge.y = target.y;
            return edge;
        }

        private Vector3 FarthestCorner()
        {
            Vector3 best = transform.position; float bestD = -1f;
            foreach (Transform c in darkCorners)
            {
                float d = (c.position - Guard.Player.position).sqrMagnitude;
                if (d > bestD) { bestD = d; best = c.position; }
            }
            return best;
        }
    }
}
