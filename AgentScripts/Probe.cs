using System.Text;
using UnityEditor;
using UnityEngine;

public static class Probe
{
    // Reports how the Blender FBX files arrive in Unity: rotation, mesh bounds per part.
    public static string Main()
    {
        var sb = new StringBuilder();
        foreach (string name in new[] { "Environment/Models/SM_ElevatorCabin", "Environment/Models/SM_ElevatorCallPanel", "Environment/Models/SM_CellDoor", "Environment/Models/SM_Bed", "Characters/CH_Humanoid" })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/{name}.fbx");
            if (go == null) { sb.AppendLine("MISSING " + name); continue; }
            sb.AppendLine($"{name}: rot={go.transform.localRotation.eulerAngles} scale={go.transform.localScale}");
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var t = mf.transform;
                var b = mf.sharedMesh.bounds;
                sb.AppendLine($"   {t.name} lpos={t.localPosition} lrot={t.localRotation.eulerAngles} bounds c={b.center} s={b.size}");
            }
        }
        sb.AppendLine("TMP default font: " + (TMPro.TMP_Settings.instance != null && TMPro.TMP_Settings.defaultFontAsset != null ? TMPro.TMP_Settings.defaultFontAsset.name : "NONE"));
        return sb.ToString();
    }
}
