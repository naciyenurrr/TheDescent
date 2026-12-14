using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// Cheap atmosphere: makes a light (and optionally an emissive mesh) flicker irregularly.
    /// Uses Perlin noise instead of Random so the flicker is organic, not strobing.
    /// An "alarm" mode temporarily tints the light red and flickers hard.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlickeringLight : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float flickerAmount = 0.15f;
        [SerializeField] private float flickerSpeed = 6f;
        [Tooltip("Chance per second of a short black-out (0 = never).")]
        [SerializeField, Range(0f, 1f)] private float dropoutChance = 0.05f;
        [SerializeField] private Color alarmColor = new Color(1f, 0.12f, 0.08f);

        private Light lightSource;
        private float baseIntensity;
        private Color baseColor;
        private float seed;
        private float dropoutUntil;
        private float alarmUntil;

        public void Configure(float amount, float speed, float dropout)
        {
            flickerAmount = amount; flickerSpeed = speed; dropoutChance = dropout;
        }

        private void Awake()
        {
            lightSource = GetComponent<Light>();
            baseIntensity = lightSource.intensity;
            baseColor = lightSource.color;
            seed = Random.value * 100f;
        }

        /// <summary>Red alarm flicker for a few seconds (wrong answers, detection).</summary>
        public void TriggerAlarm(float seconds) => alarmUntil = Time.time + seconds;

        public void TriggerAlarmDefault() => TriggerAlarm(4f);

        private void Update()
        {
            bool alarm = Time.time < alarmUntil;
            float noise = Mathf.PerlinNoise(seed, Time.time * flickerSpeed * (alarm ? 3f : 1f));
            float amount = alarm ? 0.8f : flickerAmount;
            float intensity = baseIntensity * (1f - amount + amount * 2f * noise);

            if (Time.time > dropoutUntil && Random.value < dropoutChance * Time.deltaTime)
                dropoutUntil = Time.time + Random.Range(0.05f, 0.25f);
            if (Time.time < dropoutUntil) intensity *= 0.1f;

            lightSource.intensity = intensity;
            lightSource.color = alarm ? alarmColor : baseColor;
        }
    }
}
