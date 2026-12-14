using System.Collections.Generic;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// Keeps real-time lighting cheap without making the scene look worse:
    ///  - lights far from the camera (hidden by fog anyway) are switched off;
    ///  - only the few shadow-casting lights closest to the camera actually render shadows.
    /// Runs 5 times per second, not every frame, and never allocates after the light list is built.
    /// The light list is rebuilt when the floor changes.
    /// </summary>
    [DefaultExecutionOrder(-70)]
    public class LightBudget : MonoBehaviour
    {
        public static LightBudget Instance { get; private set; }

        [SerializeField] private Transform viewer;
        [Tooltip("Extra distance beyond a light's range before it is switched off.")]
        [SerializeField] private float cullMargin = 22f;
        [SerializeField] private float interval = 0.2f;

        // index = shadow quality (0 off, 1 low, 2 medium, 3 high)
        private static readonly int[] MaxShadowLights = { 0, 2, 4, 6 };
        private static readonly float[] ShadowDistance = { 0f, 12f, 18f, 26f };
        private static readonly LightShadows[] ShadowType = { LightShadows.None, LightShadows.Hard, LightShadows.Hard, LightShadows.Soft };

        private struct Entry
        {
            public Light light;
            public Transform transform;
            public bool wantsShadows;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<int> shadowCandidates = new List<int>(32);
        private readonly List<float> candidateDistances = new List<float>(32);
        private int shadowQuality = 3;
        private float nextUpdate;

        public int ActiveLights { get; private set; }
        public int ShadowedLights { get; private set; }

        public void Configure(Transform cameraTransform) => viewer = cameraTransform;

        private void Awake() => Instance = this;

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            if (FloorManager.Instance != null) FloorManager.Instance.FloorChanged += _ => Rebuild();
            Rebuild();
        }

        public void SetShadowQuality(int quality)
        {
            shadowQuality = Mathf.Clamp(quality, 0, 3);
            nextUpdate = 0f;
        }

        /// <summary>Collect every light under active floors. Called on floor change (rare).</summary>
        public void Rebuild()
        {
            // Restore lights we turned off so they can be found and re-evaluated.
            foreach (Entry e in entries) if (e.light != null) e.light.enabled = true;
            entries.Clear();
            foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) continue;
                // Point-light shadows cost 6 shadow maps each: only spot lights may cast shadows.
                bool wants = l.shadows != LightShadows.None && l.type == LightType.Spot;
                entries.Add(new Entry { light = l, transform = l.transform, wantsShadows = wants });
                if (l.type != LightType.Spot) l.shadows = LightShadows.None;
            }
            nextUpdate = 0f;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextUpdate || viewer == null) return;
            nextUpdate = Time.unscaledTime + interval;

            Vector3 eye = viewer.position;
            shadowCandidates.Clear();
            candidateDistances.Clear();
            int active = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                if (e.light == null) continue;
                float d = Vector3.Distance(eye, e.transform.position);
                bool on = d < e.light.range + cullMargin;
                if (e.light.enabled != on) e.light.enabled = on;
                if (on) active++;

                if (on && e.wantsShadows && d < ShadowDistance[shadowQuality] + e.light.range * 0.5f)
                {
                    // insertion sort by distance (lists are tiny)
                    int at = candidateDistances.Count;
                    while (at > 0 && candidateDistances[at - 1] > d) at--;
                    candidateDistances.Insert(at, d);
                    shadowCandidates.Insert(at, i);
                }
                else if (e.light.shadows != LightShadows.None) e.light.shadows = LightShadows.None;
            }

            int budget = MaxShadowLights[shadowQuality];
            for (int k = 0; k < shadowCandidates.Count; k++)
            {
                Light l = entries[shadowCandidates[k]].light;
                LightShadows want = k < budget ? ShadowType[shadowQuality] : LightShadows.None;
                if (l.shadows != want) l.shadows = want;
            }
            ActiveLights = active;
            ShadowedLights = Mathf.Min(budget, shadowCandidates.Count);
        }
    }
}
