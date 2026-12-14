using System.Text;
using UnityEngine;

public static class PlayState
{
    public static string Main()
    {
        var sb = new StringBuilder();
        sb.AppendLine("playing=" + Application.isPlaying + " frame=" + Time.frameCount + " t=" + Time.time.ToString("F1"));
        var p = GameObject.Find("Player");
        var cam = Camera.main;
        if (p != null)
        {
            sb.AppendLine("player pos=" + p.transform.position + " fwd=" + p.transform.forward);
            var target = p.transform.Find("CameraTarget");
            sb.AppendLine("cam pos=" + cam.transform.position + " dist to target=" + Vector3.Distance(cam.transform.position, target.position).ToString("F2"));
            foreach (var r in p.GetComponentsInChildren<Renderer>()) { sb.AppendLine("  renderer " + r.name + " enabled=" + r.enabled + " bounds=" + r.bounds.center); break; }
        }
        sb.AppendLine("state=" + (TheDescent.Core.GameStateManager.Instance != null ? TheDescent.Core.GameStateManager.Instance.State.ToString() : "none"));
        sb.AppendLine("floor=" + (TheDescent.Core.FloorManager.Instance?.Current?.data?.displayName));
        sb.AppendLine("objective=" + TheDescent.Core.ObjectiveManager.Instance?.CurrentObjective);
        sb.AppendLine("lights active=" + Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length + " ambient=" + RenderSettings.ambientLight);
        return sb.ToString();
    }
}
