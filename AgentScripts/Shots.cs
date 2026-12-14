using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class Shots
{
    // Renders a few fixed viewpoints of the built scene to PNG files (Screenshots/shot_*.png).
    public static string Main()
    {
        var views = new (string name, Vector3 pos, Vector3 look)[]
        {
            ("cell", new Vector3(-12.6f, 1.7f, 0.6f), new Vector3(-15f, 0.6f, -2.5f)),
            ("hall", new Vector3(-10f, 3.2f, -15f), new Vector3(2f, 1f, -4f)),
            ("desk", new Vector3(0.5f, 1.7f, -12f), new Vector3(0f, 1.2f, -4f)),
            ("common", new Vector3(4f, 2.2f, -12f), new Vector3(11f, 0.8f, -6f)),
        };
        var go = new GameObject("TmpShotCam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 60; cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        Directory.CreateDirectory("Screenshots");
        foreach (var v in views)
        {
            go.transform.position = v.pos;
            go.transform.LookAt(v.look);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"Screenshots/shot_{v.name}.png", tex.EncodeToPNG());
        }
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
        return "ok";
    }
}
