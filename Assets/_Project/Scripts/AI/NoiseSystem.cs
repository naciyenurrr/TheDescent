using System.Collections.Generic;
using UnityEngine;

namespace TheDescent.AI
{
    public enum NoiseKind { Footstep, Landing, Object, Alarm }

    /// <summary>Anything that can hear (guards). Registered with <see cref="NoiseSystem"/>.</summary>
    public interface INoiseListener
    {
        Vector3 ListenPosition { get; }
        /// <summary>Called when a noise reaches this listener. loudness 0..1 at the listener's position.</summary>
        void OnNoiseHeard(Vector3 position, NoiseKind kind, float loudness);
    }

    /// <summary>
    /// Very small sound-propagation model for stealth: a noise has a radius (how far it carries)
    /// and every registered listener inside that radius hears it, louder when closer.
    /// Walls are not simulated on purpose: concrete corridors carry sound, and the player can
    /// always predict the rule ("running is heard far away, crouching barely").
    /// No allocations: listeners live in a plain list.
    /// </summary>
    public static class NoiseSystem
    {
        private static readonly List<INoiseListener> Listeners = new List<INoiseListener>(16);

        /// <summary>Most recent noise, for debugging and the HUD.</summary>
        public static float LastNoiseRadius { get; private set; }
        public static float LastNoiseTime { get; private set; } = -10f;

        public static void Register(INoiseListener l) { if (!Listeners.Contains(l)) Listeners.Add(l); }
        public static void Unregister(INoiseListener l) => Listeners.Remove(l);

        public static void Emit(Vector3 position, float radius, NoiseKind kind)
        {
            if (radius <= 0f) return;
            LastNoiseRadius = radius;
            LastNoiseTime = Time.time;
            float r2 = radius * radius;
            for (int i = Listeners.Count - 1; i >= 0; i--)
            {
                INoiseListener l = Listeners[i];
                float d2 = (l.ListenPosition - position).sqrMagnitude;
                if (d2 > r2) continue;
                l.OnNoiseHeard(position, kind, 1f - Mathf.Sqrt(d2) / radius);
            }
        }
    }
}
