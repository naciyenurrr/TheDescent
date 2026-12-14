using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

public static class CasterProbe
{
    public static string Main()
    {
        var sb = new StringBuilder();
        var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(r => r.shadowCastingMode != ShadowCastingMode.Off).ToArray();
        sb.AppendLine("casters=" + rs.Length + " tmp=" + rs.Count(r => r.GetComponent<TMPro.TMP_Text>() != null));
        foreach (var g in rs.GroupBy(r => r.name.Split('_')[0]).OrderByDescending(g => g.Count()).Take(25))
        {
            var b = g.First().bounds.size;
            sb.AppendLine($"{g.Key} x{g.Count()} size={b} static={g.First().gameObject.isStatic}");
        }
        sb.AppendLine("occlusion umbra=" + UnityEditor.StaticOcclusionCulling.umbraDataSize + " running=" + UnityEditor.StaticOcclusionCulling.isRunning);
        return sb.ToString();
    }
}
