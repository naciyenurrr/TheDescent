using System;

namespace TheDescent.Core
{
    /// <summary>
    /// A tiny global event bus for one-shot story moments ("F7_WRONG_ANSWER", "ALARM").
    /// Unlike flags, events are not remembered: they simply notify whoever is listening right now.
    /// Data assets (dialogue) can raise them by id without knowing anything about the scene.
    /// </summary>
    public static class StoryEvents
    {
        public static event Action<string> Raised;

        public static void Raise(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            Raised?.Invoke(id);
        }
    }
}

