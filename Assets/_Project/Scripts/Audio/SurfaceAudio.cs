using System.Collections.Generic;
using UnityEngine;

namespace TheDescent.Audio
{
    public enum FloorSurface { Concrete, Metal, Tile, Soil, Cloth }

    /// <summary>
    /// Knows which footstep samples belong to which floor. The surface is read from the material of the collider
    /// under the foot, and remembered per collider, so a step costs one short raycast.
    /// </summary>
    public class SurfaceAudio : MonoBehaviour
    {
        public static SurfaceAudio Instance { get; private set; }

        [SerializeField] private AudioClip[] metal, tile, soil, cloth;
        [SerializeField] private LayerMask ground;

        private readonly Dictionary<Collider, FloorSurface> known = new Dictionary<Collider, FloorSurface>();

        public void Configure(AudioClip[] metalSteps, AudioClip[] tileSteps, AudioClip[] soilSteps, AudioClip[] clothSteps, LayerMask groundMask)
        {
            metal = metalSteps; tile = tileSteps; soil = soilSteps; cloth = clothSteps; ground = groundMask;
        }

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Samples for the ground under <paramref name="feet"/>, or null for plain concrete (the walker's own clips).</summary>
        public AudioClip[] StepsAt(Vector3 feet)
        {
            switch (SurfaceAt(feet))
            {
                case FloorSurface.Metal: return metal;
                case FloorSurface.Tile: return tile;
                case FloorSurface.Soil: return soil;
                case FloorSurface.Cloth: return cloth;
                default: return null;
            }
        }

        public FloorSurface SurfaceAt(Vector3 feet)
        {
            if (!Physics.Raycast(feet + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1f, ground, QueryTriggerInteraction.Ignore)) return FloorSurface.Concrete;
            if (known.TryGetValue(hit.collider, out FloorSurface s)) return s;
            var r = hit.collider.GetComponentInChildren<Renderer>();
            s = r != null && r.sharedMaterial != null ? FromMaterial(r.sharedMaterial.name) : FloorSurface.Concrete;
            known[hit.collider] = s;
            return s;
        }

        private static FloorSurface FromMaterial(string material)
        {
            if (material.Contains("Tread") || material.Contains("Steel") || material.Contains("Grate")) return FloorSurface.Metal;
            if (material.Contains("Tile")) return FloorSurface.Tile;
            if (material.Contains("Soil")) return FloorSurface.Soil;
            if (material.Contains("Blanket") || material.Contains("Fabric") || material.Contains("Carpet") || material.Contains("Rug")) return FloorSurface.Cloth;
            return FloorSurface.Concrete;
        }
    }
}
