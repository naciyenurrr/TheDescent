using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>Slow constant rotation (searchlights, fans). Can be stopped by story events.</summary>
    public class Rotator : MonoBehaviour
    {
        [SerializeField] private Vector3 degreesPerSecond = new Vector3(0f, 25f, 0f);
        [SerializeField] private Light tintLight;

        public void Configure(Vector3 speed, Light light) { degreesPerSecond = speed; tintLight = light; }

        private void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, Space.World);

        /// <summary>Freeze and recolour: the cameras are looping, the tower is "looking" at a recording.</summary>
        public void StopAndTint(Color color)
        {
            enabled = false;
            if (tintLight != null) tintLight.color = color;
        }

        public void StopGreen() => StopAndTint(new Color(0.35f, 0.9f, 0.55f));
    }
}
