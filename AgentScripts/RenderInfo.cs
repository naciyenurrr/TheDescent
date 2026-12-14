using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class RenderInfo
{
    public static string Main()
    {
        var sb = new StringBuilder();
        sb.AppendLine("quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()] + " all=" + string.Join(",", QualitySettings.names));
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        sb.AppendLine("rp=" + rp?.name + " renderScale=" + rp?.renderScale + " hdr=" + rp?.supportsHDR + " addLights=" + rp?.additionalLightsRenderingMode + " perObj=" + rp?.maxAdditionalLightsCount);
        sb.AppendLine("screen=" + Screen.width + "x" + Screen.height);
        sb.AppendLine("lightsUseLinear=" + GraphicsSettings.lightsUseLinearIntensity);
        return sb.ToString();
    }
}
