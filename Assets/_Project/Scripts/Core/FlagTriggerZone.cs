using TheDescent.Player;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>Trigger volume: the player walking in sets a flag (optionally only once another flag is set).</summary>
    [RequireComponent(typeof(Collider))]
    public class FlagTriggerZone : MonoBehaviour
    {
        [SerializeField] private string flag;
        [SerializeField] private string requiredFlag;

        public void Configure(string flagId, string required = null) { flag = flagId; requiredFlag = required; }

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController>() == null || ProgressionManager.Instance == null) return;
            if (!string.IsNullOrEmpty(requiredFlag) && !ProgressionManager.Instance.HasFlag(requiredFlag)) return;
            ProgressionManager.Instance.SetFlag(flag);
        }
    }
}
