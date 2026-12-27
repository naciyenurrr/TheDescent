using TheDescent.Core;
using TheDescent.NPC;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 7, the Registrar: an official, not a hunter. He stands at his desk (<see cref="GuardState.Post"/>)
    /// and ignores everyone until he hears a false statement. Then he leaves the desk and takes the player
    /// back to the cell. If the player keeps away long enough he returns to his papers.
    /// The third false statement ends the game (GuardianChallenge), so there is nothing left to chase.
    /// </summary>
    public class RegistrarBehaviour : GuardBehaviour
    {
        [SerializeField] private string wrongAnswerEvent = "F7_WRONG_ANSWER";
        [Tooltip("Head start for the player, counted from the moment the conversation is closed.")]
        [SerializeField] private float warningSeconds = 2.5f;
        [SerializeField] private float huntSeconds = 20f;

        private NPCDialogue talk;
        private float headStart = -1f; // below zero: no hunt is due
        private bool hunting;

        protected override void Awake()
        {
            base.Awake();
            talk = GetComponent<NPCDialogue>();
        }

        private void OnEnable() => StoryEvents.Raised += OnStoryEvent;
        private void OnDisable() => StoryEvents.Raised -= OnStoryEvent;

        private void OnStoryEvent(string id)
        {
            if (id == wrongAnswerEvent) headStart = warningSeconds;
        }

        public override string HudLabel => hunting ? "MEMUR SENİ GÖTÜRMEYE GELİYOR" : null;
        public override string HudHint => hunting ? "ondan uzak dur · bir süre sonra masasına döner" : null;
        public override string OnPlayerTaken() => "Memur kolundan tuttu, tek kelime etmeden seni hücrene götürdü.\n\"Yanlış beyan. Kayıt düzeltilecek.\"";

        public override void OnGuardReset() { hunting = false; headStart = -1f; }

        public override bool Think(float dt)
        {
            // Think only runs while the game is being played, so reading the dialogue costs no time.
            if (headStart >= 0f && (headStart -= dt) < 0f)
            {
                hunting = true;
                Guard.SightScale = 1f;
                Guard.ChasePlayer();
                HUDController.Notify("Memur masasından kalktı. Seni hücrene götürecek: ondan uzak dur.");
                return true;
            }

            if (Guard.State != GuardState.Post && talk != null) talk.LockFor(1f); // no talking away from the desk

            if (hunting)
            {
                if (Guard.State == GuardState.Return || Guard.State == GuardState.Patrol || Guard.State == GuardState.Idle) hunting = false;
                else if (Guard.State != GuardState.Chase || Guard.StateTime < huntSeconds) return false;
                else { hunting = false; Guard.GiveUp(); return true; }
            }

            // Off duty: blind and deaf, walking back or standing at the desk.
            Guard.SightScale = 0f;
            Guard.SetSuspicion(0f);
            if (Guard.State == GuardState.Return && !Guard.HasArrived) return true;
            if (Guard.State != GuardState.Post) Guard.Hold(GuardState.Post);
            if (talk == null || !talk.IsTalking) Guard.Turn(Guard.PostRotation, dt);
            return true;
        }
    }
}
