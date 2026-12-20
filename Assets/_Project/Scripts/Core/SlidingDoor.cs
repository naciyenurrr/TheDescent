using System.Collections;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>A heavy door panel that slides sideways once, when <see cref="Open"/> is called.</summary>
    public class SlidingDoor : MonoBehaviour
    {
        [SerializeField] private Transform panel;
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 0f, 1.8f);
        [SerializeField] private float duration = 1.6f;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;
        [SerializeField] private Renderer statusLamp;
        [SerializeField] private Material openLampMaterial;

        public bool IsOpen { get; private set; }

        public void Configure(Transform doorPanel, Vector3 offset, AudioSource audio, AudioClip sound, Renderer lamp, Material lampOpen)
        {
            panel = doorPanel; openOffset = offset; source = audio; clip = sound; statusLamp = lamp; openLampMaterial = lampOpen;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            if (statusLamp != null && openLampMaterial != null) statusLamp.sharedMaterial = openLampMaterial;
            if (!isActiveAndEnabled)
            {
                // Restored while the floor is unloaded (save loaded on another floor): no sound, no animation.
                if (panel != null) panel.localPosition += openOffset;
                return;
            }
            if (source != null && clip != null) source.PlayOneShot(clip);
            StartCoroutine(Slide());
        }

        private IEnumerator Slide()
        {
            Vector3 a = panel.localPosition, b = a + openOffset;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                panel.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            panel.localPosition = b;
        }
    }
}
