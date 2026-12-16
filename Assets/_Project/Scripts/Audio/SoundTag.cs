using UnityEngine;

namespace TheDescent.Audio
{
    /// <summary>Marks an AudioSource as music or ambience. Untagged sources count as sound effects.</summary>
    public class SoundTag : MonoBehaviour
    {
        public SoundCategory category = SoundCategory.Sfx;
    }
}
