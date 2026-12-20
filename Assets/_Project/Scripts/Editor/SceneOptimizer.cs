using TheDescent.Animation;
using TheDescent.Elevator;
using TheDescent.NPC;
using TheDescent.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// Final optimisation pass over the generated scene:
    ///  1. Everything that never moves is marked static, so Unity merges it into a few big
    ///     batches (static batching) and can hide it behind walls (occlusion culling).
    ///  2. Objects whose shadows nobody can see stop casting shadows: floor and ceiling slabs
    ///     (light comes from above them) and small props (shadow smaller than a few pixels).
    ///  3. Occlusion culling is baked: stacked floors and the shaft walls hide each other.
    /// </summary>
    public static class SceneOptimizer
    {
        private const StaticEditorFlags StaticFlags =
            StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;

        public static void Optimize()
        {
            int madeStatic = 0, shadowsOff = 0;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool dynamic = IsDynamic(r.transform);
                if (dynamic)
                {
                    // Never leave a moving part batched (it would render frozen where it was at load).
                    StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                    if ((flags & (StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic)) != 0)
                        GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags & ~(StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic));
                }
                else
                {
                    StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                    // Small props hide nothing: occludee only.
                    StaticEditorFlags want = r.bounds.size.magnitude < 1.5f ? StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic : StaticFlags;
                    if ((flags & want) != want) { GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags | want); madeStatic++; }
                }

                if (dynamic && r.GetComponentInParent<ProceduralHumanoidAnimator>() != null) continue; // characters keep shadows
                Vector3 s = r.bounds.size;
                bool slab = s.y < 0.45f && s.x > 1.5f && s.z > 1.5f;
                bool small = s.magnitude < 0.6f;
                // Pipes, beams and ducts near the ceiling: every lamp hangs below them,
                // so their shadows only land on the ceiling where nobody looks.
                float heightAboveFloor = Mathf.Repeat(r.bounds.min.y + 0.01f, 14f);
                bool overhead = heightAboveFloor > 3.2f && s.y < 1.5f;
                if ((slab || small || overhead) && r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    shadowsOff++;
                }
            }
            Debug.Log($"[SceneOptimizer] static: +{madeStatic}, shadow casting disabled on {shadowsOff} renderers");
        }

        /// <summary>Anything under a moving or animated object must stay dynamic.</summary>
        private static bool IsDynamic(Transform t)
        {
            return t.GetComponentInParent<Rigidbody>(true) != null
                || t.GetComponentInParent<ElevatorDoors>(true) != null
                || t.GetComponentInParent<ElevatorController>(true) != null
                || t.GetComponentInParent<PlayerController>(true) != null
                || t.GetComponentInParent<NPCDialogue>(true) != null
                || t.GetComponentInParent<NavMeshAgent>(true) != null
                || t.GetComponentInParent<ProceduralHumanoidAnimator>(true) != null
                // Puzzle parts that move or animate (doors, wheels, levers, billboards):
                || t.GetComponentInParent<TheDescent.Core.KeepDynamic>(true) != null
                || t.GetComponentInParent<TheDescent.Core.SlidingDoor>(true) != null
                || t.GetComponentInParent<TheDescent.Core.Rotator>(true) != null
                || t.GetComponentInParent<TheDescent.Puzzles.Valve>(true) != null
                || t.GetComponentInParent<TheDescent.Puzzles.PumpLever>(true) != null
                || t.GetComponentInParent<TheDescent.Puzzles.SteamCloud>(true) != null
                || t.GetComponentInParent<TheDescent.Puzzles.PowerSwitch>(true) != null
                || t.GetComponentInParent<TheDescent.Puzzles.MainBreaker>(true) != null
                || t.GetComponentInParent<TheDescent.Puzzles.GeneratorCrank>(true) != null;
        }

        /// <summary>
        /// Environment FBX files get generated lightmap UVs (UV2). Needed for light baking, and the
        /// occlusion baker asserts when static meshes with and without UV2 are mixed.
        /// </summary>
        public static void PrepareModelImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Environment" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is ModelImporter mi && !mi.generateSecondaryUV)
                {
                    mi.generateSecondaryUV = true;
                    mi.SaveAndReimport();
                }
            }
        }

        public static void BakeOcclusion()
        {
            StaticOcclusionCulling.smallestOccluder = 1.5f;
            StaticOcclusionCulling.smallestHole = 0.25f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            bool ok = StaticOcclusionCulling.Compute();
            Debug.Log($"[SceneOptimizer] occlusion bake {(ok ? "done" : "FAILED")}, data size {StaticOcclusionCulling.umbraDataSize} bytes");
        }
    }
}
