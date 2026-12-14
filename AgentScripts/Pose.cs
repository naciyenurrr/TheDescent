using TheDescent.CameraSystem; using TheDescent.Core; using TheDescent.Player; using UnityEngine;
public static class Pose { public static string Main(string a) {
  var v = a.Split(','); float x = float.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture), z = float.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture), yaw = float.Parse(v[2], System.Globalization.CultureInfo.InvariantCulture);
  var tut = Object.FindFirstObjectByType<TheDescent.UI.TutorialGuide>();
  if (tut != null && (bool)typeof(TheDescent.UI.TutorialGuide).GetField("introOpen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(tut))
    typeof(TheDescent.UI.TutorialGuide).GetMethod("OnContinue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(tut, null);
  var p = PlayerController.Instance; p.Teleport(new Vector3(x, p.transform.position.y, z), Quaternion.Euler(0, yaw, 0));
  Object.FindFirstObjectByType<PlayerCameraRig>().SetYaw(yaw);
  if (v.Length > 3 && v[3] == "keypad") Object.FindFirstObjectByType<TheDescent.Puzzles.CameraLoopTerminal>().Interact(Object.FindFirstObjectByType<TheDescent.Interaction.PlayerInteractor>());
  if (v.Length > 3 && v[3] == "close") TheDescent.UI.KeypadUI.Instance.Close();
  return "ok " + p.transform.position + " state=" + GameStateManager.Instance.State; } }
