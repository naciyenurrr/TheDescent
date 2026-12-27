using TheDescent.Player;
using UnityEngine;

namespace TheDescent.Animation
{
    /// <summary>
    /// People look at the player when the player comes close, and hold the look longer while talking.
    /// Only decides WHO is looked at; <see cref="CharacterAnimator"/> turns the head.
    /// </summary>
    [RequireComponent(typeof(CharacterAnimator))]
    public class Gaze : MonoBehaviour
    {
        [SerializeField] private float noticeDistance = 5f;
        [SerializeField] private float interval = 0.25f;

        private CharacterAnimator body;
        private Transform eyes;
        private float next, lookAwayUntil;

        private void Awake() => body = GetComponent<CharacterAnimator>();

        private void Update()
        {
            if (Time.time < next) return;
            next = Time.time + interval;
            if (eyes == null)
            {
                if (PlayerController.Instance == null) return;
                eyes = PlayerController.Instance.transform.Find("Eye");
                if (eyes == null) return;
            }
            bool near = (eyes.position - transform.position).sqrMagnitude < noticeDistance * noticeDistance;
            if (body.IsTalking) lookAwayUntil = 0f;
            else if (near && body.LookTarget != null && Random.value < 0.03f) lookAwayUntil = Time.time + Random.Range(1f, 2.5f); // nobody stares forever
            body.LookTarget = near && Time.time >= lookAwayUntil ? eyes : null;
        }
    }
}
