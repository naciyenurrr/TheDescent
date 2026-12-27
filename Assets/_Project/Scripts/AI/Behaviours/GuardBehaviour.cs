using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// The part of an enemy that is unique to its floor. <see cref="GuardAI"/> supplies the shared brain
    /// (sight, hearing, patrol, chase, capture); a behaviour adds its own states on top.
    ///
    /// At every think the guard asks its behaviour first. True means "I decided, skip the shared logic";
    /// false means "carry on as a normal guard".
    /// </summary>
    [RequireComponent(typeof(GuardAI))]
    public abstract class GuardBehaviour : MonoBehaviour
    {
        protected GuardAI Guard { get; private set; }

        protected virtual void Awake() => Guard = GetComponent<GuardAI>();

        public abstract bool Think(float dt);

        /// <summary>Shown under the threat bar instead of the posture text. Null = crouching helps, as usual.</summary>
        public virtual string HudHint => null;

        /// <summary>The words above the threat bar. Null = the usual ones.</summary>
        public virtual string HudLabel => null;

        /// <summary>The player was caught by this enemy. Do what it does to its catch and return the line for the black screen (null = the usual ones).</summary>
        public virtual string OnPlayerTaken() => null;

        /// <summary>Called for an alarm or a colleague's call. True = handled here.</summary>
        public virtual bool OnAlert(Vector3 position, GuardAI caller) => false;

        /// <summary>The player was caught and woke up at the checkpoint.</summary>
        public virtual void OnGuardReset() { }
    }
}
