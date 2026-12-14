using UnityEngine;
using UnityEngine.Events;

namespace TheDescent.Core
{
    /// <summary>
    /// Scene-side receiver: when the story event with <see cref="eventId"/> is raised,
    /// the UnityEvent fires. Lets designers hook up lights, sounds and doors in the Inspector.
    /// </summary>
    public class StoryEventListener : MonoBehaviour
    {
        [SerializeField] private string eventId;
        [SerializeField] private UnityEvent onRaised = new UnityEvent();

        public string EventId { get => eventId; set => eventId = value; }
        public UnityEvent OnRaised => onRaised;

        private void OnEnable() => StoryEvents.Raised += HandleRaised;
        private void OnDisable() => StoryEvents.Raised -= HandleRaised;

        private void HandleRaised(string id)
        {
            if (id == eventId) onRaised.Invoke();
        }
    }
}
