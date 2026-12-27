using System.Collections.Generic;
using TheDescent.Core;
using TheDescent.Player;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// A danger that is not somebody walking around: the Eye on its rail (floor 6), the vine under the soil (5),
    /// the current in the floor (4), the roll call (3). Walking enemies use <see cref="GuardAI"/> instead.
    ///
    /// Each threat decides for itself what it senses. What they share is only this: a level from 0 to 1 that the HUD,
    /// the heartbeat and the music read, and a reset when the player wakes up after being caught.
    /// </summary>
    public abstract class FloorThreat : MonoBehaviour
    {
        private static readonly List<FloorThreat> ActiveThreats = new List<FloorThreat>();
        /// <summary>All switched-on threats. The floors next to the player's are on too, so check <see cref="Here"/>.</summary>
        public static IReadOnlyList<FloorThreat> Active => ActiveThreats;

        /// <summary>0 = nothing noticed, 1 = the worst is happening. Fills the bar on the HUD.</summary>
        public abstract float Level { get; }
        /// <summary>True while the player is in acute danger (red bar, fast heartbeat).</summary>
        public virtual bool Hunting => false;
        /// <summary>The words above the bar.</summary>
        public abstract string Label { get; }
        /// <summary>What helps against this enemy.</summary>
        public abstract string Hint { get; }

        /// <summary>The player is on this threat's floor.</summary>
        public bool Here => Player != null && SameFloor(transform.position, Player.transform.position);
        /// <summary>Floors are 14 m apart.</summary>
        public static bool SameFloor(Vector3 a, Vector3 b) => Mathf.Abs(a.y - b.y) < 7f;

        protected virtual void OnEnable() => ActiveThreats.Add(this);
        protected virtual void OnDisable() => ActiveThreats.Remove(this);

        /// <summary>The player was caught (by anything) and is about to wake up: forget everything.</summary>
        public abstract void ResetThreat();

        protected static bool Playing => GameStateManager.Instance == null || GameStateManager.Instance.IsPlaying;
        protected static PlayerController Player => PlayerController.Instance;
        /// <summary>Just woken up: nothing may hurt the player yet.</summary>
        protected static bool Grace => Time.time < CaptureManager.GraceUntil;

        /// <summary>Two points on the player that have to be hidden: chest and head.</summary>
        protected static bool SeesPlayer(Vector3 eye, LayerMask blockers)
        {
            Vector3 feet = Player.transform.position;
            bool low = Player.IsCrouching;
            return Clear(eye, feet + Vector3.up * (low ? 0.7f : 1.2f), blockers) || Clear(eye, feet + Vector3.up * (low ? 1f : 1.65f), blockers);
        }

        private static bool Clear(Vector3 from, Vector3 to, LayerMask blockers)
        {
            Vector3 d = to - from;
            float length = d.magnitude;
            return !Physics.Raycast(from, d / length, length - 0.2f, blockers, QueryTriggerInteraction.Ignore);
        }
    }
}
