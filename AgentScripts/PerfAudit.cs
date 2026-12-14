using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Performance audit helper.
///  "static": render pipeline / quality / light inventory of the open scene.
///  "start" : (Play mode) attach a sampler that records frame timings for a few seconds.
///  "read"  : (Play mode) print the sampler's results.
/// </summary>
public static class PerfAudit
{
    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        if (stage == "static")
        {
            var rp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            sb.AppendLine($"RP={rp.name} HDR={rp.supportsHDR} MSAA={rp.msaaSampleCount} renderScale={rp.renderScale}");
            sb.AppendLine($"mainShadows={rp.supportsMainLightShadows} addShadows={rp.supportsAdditionalLightShadows} shadowDist={rp.shadowDistance} cascades={rp.shadowCascadeCount} atlas={rp.additionalLightsShadowmapResolution} softShadows={rp.supportsSoftShadows}");
            var rd = rp.rendererDataList[0] as UniversalRendererData;
            sb.AppendLine($"renderer={rd.name} mode={rd.renderingMode} depthPriming={rd.depthPrimingMode} features=[{string.Join(", ", rd.rendererFeatures.Select(f => f.name + (f.isActive ? "" : "(off)")))}]");
            sb.AppendLine($"vSync={QualitySettings.vSyncCount} targetFPS={Application.targetFrameRate} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} levels={QualitySettings.names.Length}");
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine($"lights total={lights.Length} active={lights.Count(l => l.isActiveAndEnabled)} shadowed={lights.Count(l => l.shadows != LightShadows.None)} shadowedActive={lights.Count(l => l.isActiveAndEnabled && l.shadows != LightShadows.None)} point={lights.Count(l => l.type == LightType.Point)} spot={lights.Count(l => l.type == LightType.Spot)} realtime={lights.Count(l => l.lightmapBakeType == LightmapBakeType.Realtime)}");
            foreach (var l in lights.Where(l => l.shadows != LightShadows.None)) sb.AppendLine($"   shadow light: {l.name} {l.type} active={l.isActiveAndEnabled} range={l.range}");
            var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine($"renderers={rends.Length} active={rends.Count(r => r.isVisible || r.gameObject.activeInHierarchy)} static={rends.Count(r => r.gameObject.isStatic)} materials={rends.SelectMany(r => r.sharedMaterials).Distinct().Count()} shadowCasting={rends.Count(r => r.shadowCastingMode != ShadowCastingMode.Off)}");
            sb.AppendLine($"lightmaps={LightmapSettings.lightmaps.Length} lightProbes={(LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0)} occlusionData={StaticOcclusionCulling.umbraDataSize}");
            sb.AppendLine($"agents={Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None).Length} audioSources={Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length} monoBehaviours={Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Length}");
            var vol = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            foreach (var v in vol) sb.AppendLine($"volume {v.name}: [{string.Join(", ", v.sharedProfile.components.Where(c => c.active).Select(c => c.GetType().Name))}]");
            sb.AppendLine($"camera: {string.Join(", ", Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Select(c => c.name + " pp=" + c.GetUniversalAdditionalCameraData().renderPostProcessing + " aa=" + c.GetUniversalAdditionalCameraData().antialiasing + " far=" + c.farClipPlane + " occl=" + c.useOcclusionCulling))}");
        }
        else if (stage == "start")
        {
            System.IO.File.Delete("Screenshots/perf.txt");
            var go = new GameObject("PerfSampler");
            go.AddComponent<PerfSampler>();
            sb.AppendLine("sampling");
        }
        else if (stage == "read")
        {
            sb.AppendLine(System.IO.File.Exists("Screenshots/perf.txt") ? System.IO.File.ReadAllText("Screenshots/perf.txt") : "not finished");
            sb.AppendLine($"UnityStats: batches={UnityStats.batches} setPass={UnityStats.setPassCalls} drawCalls={UnityStats.drawCalls} tris={UnityStats.triangles} verts={UnityStats.vertices} shadowCasters={UnityStats.shadowCasters} visibleSkinned={UnityStats.visibleSkinnedMeshes} rtMem={UnityStats.renderTextureBytes / 1048576}MB");
        }
        return sb.ToString();
    }
}

public class PerfSampler : MonoBehaviour
{
    public static string Report = "not finished";
    ProfilerRecorder mainThread, gcAlloc, gcCount, sysMem, gfxMem, renderThread, scripts, physics;
    readonly System.Collections.Generic.List<float> frames = new System.Collections.Generic.List<float>();
    long gcTotal; int gcCollections;
    float start;

    void OnEnable()
    {
        mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
        renderThread = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Render Thread", 15);
        gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count");
        sysMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
        gfxMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
        scripts = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "BehaviourUpdate");
        physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Processing");
        start = Time.realtimeSinceStartup;
    }

    double scriptMs, physMs, mainMs, renderMs; int n;

    void Update()
    {
        frames.Add(Time.unscaledDeltaTime * 1000f);
        gcTotal += gcAlloc.LastValue;
        if (gcAlloc.LastValue > 0) gcCollections++;
        scriptMs += scripts.LastValue * 1e-6; physMs += physics.LastValue * 1e-6; mainMs += mainThread.LastValue * 1e-6; renderMs += renderThread.LastValue * 1e-6; n++;
        if (Time.realtimeSinceStartup - start > 6f) Finish();
    }

    void Finish()
    {
        frames.Sort();
        float avg = frames.Average();
        Report = $"frames={frames.Count} avgFrame={avg:F2}ms (~{1000f / avg:F0} FPS) p50={frames[frames.Count / 2]:F2} p99={frames[(int)(frames.Count * 0.99f)]:F2} max={frames[frames.Count - 1]:F2}\n" +
                 $"mainThread avg={mainMs / n:F2}ms renderThread avg={renderMs / n:F2}ms scripts(BehaviourUpdate) avg={scriptMs / n:F3}ms physics avg={physMs / n:F3}ms\n" +
                 $"GC alloc total={gcTotal / 1024}KB over {n} frames, frames with alloc={gcCollections}\n" +
                 $"systemMem={sysMem.LastValue / 1048576}MB gfxMem={gfxMem.LastValue / 1048576}MB";
        System.IO.File.WriteAllText("Screenshots/perf.txt", Report);
        mainThread.Dispose(); renderThread.Dispose(); gcAlloc.Dispose(); gcCount.Dispose(); sysMem.Dispose(); gfxMem.Dispose(); scripts.Dispose(); physics.Dispose();
        Destroy(gameObject);
    }
}
