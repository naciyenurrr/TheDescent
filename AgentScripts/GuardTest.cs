using System.Reflection;
using System.Text;
using TheDescent.AI;
using TheDescent.Core;
using TheDescent.Player;
using UnityEngine;

// Play-mode test driver for the guard AI. Each stage is a separate run; the play session persists.
public static class GuardTest
{
    const float Y6 = -14f;

    public static string Main(string stage)
    {
        var sb = new StringBuilder();
        var p = PlayerController.Instance;
        GuardAI g = GuardAI.All.Count > 0 ? GuardAI.All[0] : null;
        if (p == null || g == null) return "missing player or guard; guards=" + GuardAI.All.Count;

        switch (stage)
        {
            case "setup":
                var tut = Object.FindFirstObjectByType<TheDescent.UI.TutorialGuide>();
                if (tut != null) typeof(TheDescent.UI.TutorialGuide).GetMethod("OnContinue", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(tut, null);
                FloorManager.Instance.SetCurrentFloor(6);
                GameStateManager.Instance.SetState(GameState.Playing);
                // Corner far from the route, facing the wall.
                p.Teleport(new Vector3(7.4f, Y6, -3.9f), Quaternion.Euler(0, 0, 0));
                SetCrouch(p, true);
                break;
            case "noise":
                // Behind the guard, out of the cone, then a loud running noise.
                Vector3 behind = new Vector3(-6.8f, Y6, -13.3f); // behind the planters, out of the cone
                p.Teleport(behind, Quaternion.identity);
                NoiseSystem.Emit(behind, 12f, NoiseKind.Footstep);
                break;
            case "crouchfar":
                // Crouched 9 m in front: beyond the crouch sight range (12 × 0.6 = 7.2 m).
                GameStateManager.Instance.SetState(GameState.Playing);
                Vector3 far = g.transform.position + g.transform.forward * 9f; far.y = Y6;
                p.Teleport(far, Quaternion.identity);
                SetCrouch(p, true);
                break;
            case "standnear":
                // Standing 5 m in front: should be seen, chased and captured.
                SetCrouch(p, false);
                Vector3 near = g.transform.position + g.transform.forward * 5f; near.y = Y6;
                p.Teleport(near, Quaternion.identity);
                break;
            case "stand":
                SetCrouch(p, false);
                break;
            case "report":
                break;
        }

        sb.AppendLine($"stage={stage} t={Time.time:F1} state={GameStateManager.Instance.State} floor={FloorManager.Instance.Current.data.floorNumber}");
        sb.AppendLine($"guard state={g.State} susp={g.Suspicion:F2} sees={g.CanSeePlayerNow} pos={g.transform.position} fwd={g.transform.forward} dist={g.DistanceToPlayer:F1}");
        var agent = g.GetComponent<UnityEngine.AI.NavMeshAgent>();
        sb.AppendLine($"agent enabled={agent.enabled} onMesh={agent.isOnNavMesh} dest={(agent.isOnNavMesh ? agent.destination.ToString() : "-")} speed={agent.speed} vel={agent.velocity.magnitude:F2}");
        var cm = CaptureManager.Instance;
        sb.AppendLine($"player pos={p.transform.position} crouch={p.IsCrouching} blend={p.CrouchBlend:F2} height={p.GetComponent<CharacterController>().height:F2}");
        sb.AppendLine($"capture count={cm.CaptureCount} capturing={cm.IsCapturing} threat={cm.Threat:F2} hunted={cm.Hunted}");
        return sb.ToString();
    }

    static void SetCrouch(PlayerController p, bool on)
    {
        if (p.IsCrouching == on) return;
        typeof(PlayerController).GetMethod("ToggleCrouch", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, null);
    }
}
