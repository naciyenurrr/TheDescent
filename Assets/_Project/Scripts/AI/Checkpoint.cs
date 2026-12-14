using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>Trigger volume: walking through it moves the respawn point here.</summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (CaptureManager.Instance == null || other.GetComponent<TheDescent.Player.PlayerController>() == null) return;
            CaptureManager.Instance.SetCheckpoint(transform.position, transform.rotation);
        }
    }
}
