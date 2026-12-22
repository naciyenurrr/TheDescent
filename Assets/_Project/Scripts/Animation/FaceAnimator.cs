using UnityEngine;

namespace TheDescent.Animation
{
    /// <summary>
    /// Small life signs in the face: blinking, and the jaw moving while the character talks.
    /// Runs after the Animator, which does not touch these bones.
    /// </summary>
    [RequireComponent(typeof(CharacterAnimator))]
    public class FaceAnimator : MonoBehaviour
    {
        [SerializeField] private float blinkSeconds = 0.16f;
        [SerializeField] private float jawDegrees = 9f;
        [SerializeField] private float lidDegrees = 26f;

        private CharacterAnimator body;
        private Transform jaw, lidL, lidR;
        private Quaternion jawRest, lidLRest, lidRRest;
        private float nextBlink, jawOpen;

        private void Awake()
        {
            body = GetComponent<CharacterAnimator>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Jaw") { jaw = t; jawRest = t.localRotation; }
                else if (t.name == "LeftOrbicularisTop") { lidL = t; lidLRest = t.localRotation; }
                else if (t.name == "RightOrbicularisTop") { lidR = t; lidRRest = t.localRotation; }
            }
            nextBlink = Time.time + Random.Range(0.5f, 4f);
        }

        private void LateUpdate()
        {
            float t = Time.time;
            float lid = 0f;
            if (t > nextBlink)
            {
                float phase = (t - nextBlink) / blinkSeconds;
                if (phase >= 1f) nextBlink = t + Random.Range(2f, 6f);
                else lid = Mathf.Sin(phase * Mathf.PI);
            }
            // Two sines of different length read as syllables, not as a machine.
            float target = body.IsTalking ? Mathf.Abs(Mathf.Sin(t * 9.5f)) * (0.55f + 0.45f * Mathf.Sin(t * 3.1f)) : 0f;
            jawOpen = Mathf.Lerp(jawOpen, target, 1f - Mathf.Exp(-22f * Time.deltaTime));

            Bend(jaw, jawRest, jawOpen * jawDegrees);
            Bend(lidL, lidLRest, lid * lidDegrees);
            Bend(lidR, lidRRest, lid * lidDegrees);
        }

        /// <summary>Rotates a bone downwards around the head's left-right axis.</summary>
        private void Bend(Transform bone, Quaternion rest, float degrees)
        {
            if (bone == null) return;
            bone.localRotation = rest;
            if (degrees > 0.01f) bone.rotation = Quaternion.AngleAxis(degrees, body.Head.rotation * body.HeadRight) * bone.rotation;
        }
    }
}
