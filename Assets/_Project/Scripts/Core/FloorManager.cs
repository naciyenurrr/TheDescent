using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// Links a FloorData asset to the actual geometry in the scene.
    /// All seven floors live in ONE scene, stacked along the elevator shaft,
    /// so the elevator really travels downwards and progress never resets between floors.
    /// </summary>
    [Serializable]
    public class FloorEntry
    {
        public FloorData data;
        [Tooltip("Root object of this floor's geometry, NPCs and lights.")]
        public GameObject root;
        [Tooltip("Where the player appears when the game loads on this floor.")]
        public Transform spawnPoint;
    }

    [DefaultExecutionOrder(-80)]
    public class FloorManager : MonoBehaviour
    {
        public static FloorManager Instance { get; private set; }

        [Tooltip("Ordered from the top floor (7) to the bottom floor (1).")]
        [SerializeField] private List<FloorEntry> floors = new List<FloorEntry>();
        [SerializeField] private int startFloorNumber = 7;

        [Tooltip("Only the current floor and its neighbours stay active to save performance.")]
        [SerializeField] private bool cullDistantFloors = true;

        public void Configure(List<FloorEntry> entries, int startFloor)
        {
            floors = entries;
            startFloorNumber = startFloor;
        }

        public FloorEntry Current { get; private set; }
        public IReadOnlyList<FloorEntry> Floors => floors;

        /// <summary>Raised after the current floor changes.</summary>
        public event Action<FloorEntry> FloorChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start() => SetCurrentFloor(startFloorNumber);

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public FloorEntry GetFloor(int number) => floors.Find(f => f.data != null && f.data.floorNumber == number);

        /// <summary>The floor directly below the given one, or null for the bottom floor.</summary>
        public FloorEntry GetFloorBelow(int number) => GetFloor(number - 1);

        public void SetCurrentFloor(int number)
        {
            FloorEntry entry = GetFloor(number);
            if (entry == null)
            {
                Debug.LogWarning($"FloorManager: no floor with number {number}.");
                return;
            }

            Current = entry;
            if (cullDistantFloors)
            {
                foreach (FloorEntry f in floors)
                {
                    if (f.root == null) continue;
                    int distance = Mathf.Abs(f.data.floorNumber - number);
                    f.root.SetActive(distance <= 1);
                }
            }

            ApplyAtmosphere(entry.data);
            FloorChanged?.Invoke(entry);
        }

        public static void ApplyAtmosphere(FloorData data)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = data.fogColor;
            RenderSettings.fogDensity = data.fogDensity;
            // Written as a probe instead of one flat colour: soft light from everywhere and a little more from
            // above, so walls, floor and characters keep their shape outside the lamps.
            Color c = data.ambientColor.linear;
            var probe = new UnityEngine.Rendering.SphericalHarmonicsL2();
            probe.AddAmbientLight(c * 0.8f);
            probe.AddDirectionalLight(Vector3.up, c, 0.35f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Custom;
            RenderSettings.ambientLight = data.ambientColor;
            RenderSettings.ambientProbe = probe;
        }
    }
}
