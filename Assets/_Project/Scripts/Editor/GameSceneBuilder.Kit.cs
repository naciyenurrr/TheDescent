using System.Collections.Generic;
using TheDescent.AI;
using TheDescent.Core;
using TheDescent.Interaction;
using TheDescent.Inventory;
using TheDescent.Puzzles;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TheDescent.EditorTools.SceneKit;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// Building blocks for furnishing the floors with the models from Tools/Blender/Props/make_kit.py:
    /// materials, single props, pipes along a path, door leaves, sign plates, drawers, locked safes.
    /// The floors themselves are furnished in GameSceneBuilder.Dressing.cs.
    /// </summary>
    public static partial class GameSceneBuilder
    {
        private const string ScreenRoot = "Assets/_Project/Art/Textures/Screens/";

        private static void CreateKitMaterials()
        {
            // every floor walks on something else
            M["Floor_6"] = Surface("M_Floor6_Asphalt", "ConcreteFloor", new Color(0.5f, 0.55f, 0.64f), 0.5f);
            M["Floor_3"] = Surface("M_Floor3_Tile", "Tiles", new Color(0.62f, 0.52f, 0.38f), 0.35f);
            M["Floor_2"] = Surface("M_Floor2_Wood", "Wood", new Color(0.42f, 0.33f, 0.28f), 0.4f);
            M["Floor_1"] = Surface("M_Floor1_Slab", "ConcreteFloor", new Color(0.55f, 0.6f, 0.68f), 0.17f);
            M["M_RugRed"] = Surface("M_RugRed", "Fabric", new Color(0.3f, 0.1f, 0.08f), 1f);
            M["M_FloorPaint"] = Mat("M_FloorPaint", new Color(0.85f, 0.6f, 0.12f), 0f, 0.3f);
            M["M_Plastic"] = Mat("M_Plastic", new Color(0.66f, 0.62f, 0.52f), 0f, 0.45f);
            M["M_Black"] = Mat("M_Black", new Color(0.05f, 0.05f, 0.055f), 0f, 0.4f);
            M["M_Enamel"] = Surface("M_Enamel", "PaintedMetal", new Color(0.86f, 0.88f, 0.86f), 1f);
            M["M_Card"] = Surface("M_Card", "Fabric", new Color(0.6f, 0.45f, 0.29f), 1f, 0.4f);
            M["M_Folder"] = Mat("M_Folder", new Color(0.72f, 0.58f, 0.34f), 0f, 0.15f);
            M["M_Leather"] = Surface("M_Leather", "Fabric", new Color(0.3f, 0.14f, 0.09f), 2f);
            M["M_Terracotta"] = Mat("M_Terracotta", new Color(0.6f, 0.28f, 0.16f), 0f, 0.15f);
            M["M_DryLeaf"] = Surface("M_DryLeaf", "Leaf", new Color(0.62f, 0.42f, 0.2f), 1f);
            M["M_ValveRed"] = Surface("M_ValveRed", "PaintedMetal", new Color(0.66f, 0.1f, 0.07f), 1f);
            M["M_Copper"] = Mat("M_Copper", new Color(0.78f, 0.42f, 0.24f), 0.95f, 0.65f);
            M["M_Mirror"] = Mat("M_Mirror", new Color(0.75f, 0.8f, 0.82f), 1f, 0.93f);
            M["M_Glass"] = Mat("M_Glass", new Color(0.05f, 0.1f, 0.1f), 0.2f, 0.92f);
            M["M_GlassPort"] = Mat("M_GlassPort", new Color(0.08f, 0.11f, 0.13f), 0.3f, 0.94f);
            M["M_CoreGlow"] = Mat("M_CoreGlow", Color.white, 0f, 0.8f, emission: new Color(0.75f, 0.9f, 1f) * 3.2f);
            M["M_GlassClear"] = ClearGlass("M_GlassClear", new Color(0.75f, 0.9f, 0.9f, 0.22f));
            M["M_Dust"] = TransparentUnlit("M_Dust", new Color(1f, 0.97f, 0.88f, 0.55f), SoftPuffTexture());
            M["M_Smoke"] = TransparentUnlit("M_Smoke", new Color(0.015f, 0.015f, 0.02f, 0.55f), SoftPuffTexture());
            string[] lines = { "A", "B", "C", "D" };
            Color[] paint = { new Color(0.75f, 0.2f, 0.16f), new Color(0.2f, 0.4f, 0.75f), new Color(0.85f, 0.68f, 0.18f), new Color(0.25f, 0.6f, 0.35f) };
            for (int i = 0; i < 4; i++) M["Line_" + lines[i]] = Surface("M_Line" + lines[i], "PaintedMetal", paint[i], 1f);
            M["M_TermScreen"] = Screen("M_TermScreen", "T_ScreenTerminal", new Color(0.35f, 1f, 0.55f), 1.5f);
            for (int i = 0; i < 6; i++) M["M_Feed" + i] = Screen("M_Feed" + i, "T_Feed" + i, new Color(0.35f, 0.5f, 0.85f), 1.1f);

            CreateEnemyMaterials();
            var remap = new Dictionary<string, Material>();
            foreach (var kv in M) if (kv.Key.StartsWith("M_") && kv.Key != "M_Smoke" && kv.Key != "M_Steam" && kv.Key != "M_Arc") remap[kv.Key] = kv.Value;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Environment" }))
                    RemapModelMaterials(AssetDatabase.GUIDToAssetPath(guid), remap);
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        /// <summary>A lit screen: the picture is the emission map. Without the picture file it glows in one colour.</summary>
        private static Material Screen(string name, string texture, Color colour, float strength)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ScreenRoot + texture + ".png");
            Material m = Mat(name, new Color(0.02f, 0.025f, 0.03f), 0f, 0.85f, emission: (tex != null ? Color.white : colour) * strength);
            m.SetTexture("_EmissionMap", tex);
            return m;
        }

        private static Material ClearGlass(string name, Color colour)
        {
            Material m = Mat(name, colour, 0f, 0.95f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        // ------------------------------------------------------------------ props
        /// <summary>One model of the kit. Its front looks along +z at yaw 0. Solid ones get a box collider.</summary>
        private static GameObject Kit(Transform parent, string name, float x, float y, float z, float yaw, bool solid = false)
        {
            GameObject go = Model("SM_" + name, parent, new Vector3(x, y, z), yaw, solid);
            if (name == "FileCabinet") Kit(go.transform, "FileDrawer", 0, 0.705f, 0, 0f);
            CullWhenTiny(go);
            return go;
        }

        /// <summary>A cup across the hall is two pixels wide: small props stop being drawn once they are that small on screen.</summary>
        private static void CullWhenTiny(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0 || go.GetComponentInChildren<LODGroup>() != null) return;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (size > 1.1f) return;
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(size < 0.5f ? 0.018f : 0.012f, renderers) });
            group.RecalculateBounds();
        }

        /// <summary>Keeps a box as collider only; a model shows what it is.</summary>
        private static void Invisible(GameObject box) => box.GetComponent<Renderer>().enabled = false;

        private static readonly Vector3 Up = Vector3.up;

        /// <summary>A round pipe through the given points. kind: "" rust, "Steel", "Brass", or a material key.</summary>
        private static void Pipe(Transform parent, string kind, float diameter, params Vector3[] points)
        {
            bool model = kind == "" || kind == "Steel" || kind == "Brass";
            for (int i = 0; i + 1 < points.Length; i++)
            {
                Vector3 d = points[i + 1] - points[i];
                Transform seg = Group("Pipe", parent, points[i]).transform;
                seg.localRotation = Quaternion.FromToRotation(Up, d.normalized);
                seg.localScale = new Vector3(diameter, d.magnitude, diameter);
                GameObject g = Kit(seg, model ? "PipeLen" + kind : "PipeLen", 0, 0, 0, 0f);
                if (!model) foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = M[kind];
                if (i == 0 || diameter < 0.05f) continue;
                Transform joint = Group("Joint", parent, points[i]).transform;
                joint.localScale = Vector3.one * diameter;
                GameObject j = Kit(joint, "PipeJoint", 0, 0, 0, 0f);
                if (kind != "") foreach (Renderer r in j.GetComponentsInChildren<Renderer>()) r.sharedMaterial = model ? M["M_" + kind] : M[kind];
            }
        }

        private static void Flange(Transform parent, Vector3 at, Vector3 axis, float diameter)
        {
            Transform t = Group("Flange", parent, at).transform;
            t.localRotation = Quaternion.FromToRotation(Up, axis);
            t.localScale = Vector3.one * diameter;
            Kit(t, "PipeFlange", 0, 0, 0, 0f);
        }

        /// <summary>A loose cable between two points, hanging through in the middle.</summary>
        private static void Wire(Transform parent, Vector3 a, Vector3 b, float sag)
        {
            const int n = 7;
            var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; p[i] = Vector3.Lerp(a, b, t) + Vector3.down * (4f * sag * t * (1f - t)); }
            Pipe(parent, "M_Black", 0.035f, p);
        }

        /// <summary>Moving door leaf: a box collider of the given size with the steel door model stretched into it.</summary>
        private static GameObject DoorLeaf(Transform root, Vector3 center, Vector3 size, float yaw)
        {
            GameObject g = Group("Panel", root, center);
            g.layer = LayerEnvironment;
            g.AddComponent<BoxCollider>().size = size;
            g.AddComponent<KeepDynamic>();
            Transform leaf = Group("Leaf", g.transform, new Vector3(0, -size.y * 0.5f, 0)).transform;
            leaf.localRotation = Quaternion.Euler(0, yaw, 0);
            leaf.localScale = new Vector3(Mathf.Max(size.x, size.z) / 1.8f, size.y / 2.8f, 1f);
            Kit(leaf, "DoorPanel", 0, 0, 0, 0f);
            return g;
        }

        /// <summary>World text on a screwed-on metal plate. Large floor titles stay plain stencil paint.</summary>
        private static void SignText(Transform f, string name, string text, Vector3 pos, float yaw, float size, Color color)
        {
            WorldText(f, name, text, pos, yaw, size, color);
            if (size >= 3.5f) return;
            Transform plate = Group(name + "_Plate", f, pos).transform;
            plate.localRotation = Quaternion.Euler(0, yaw + 180f, 0);
            plate.localScale = new Vector3((text.Length * size * 0.068f + 0.35f) / 1.5f, (size * 0.12f + 0.12f) / 0.34f, 1f);
            Kit(plate, "Sign", 0, 0, -0.045f, 0f);
        }

        /// <summary>A sheet of paper pinned to a wall, with a few written words. yaw = the direction it faces.</summary>
        private static void Note(Transform f, string text, Vector3 pos, float yaw, float w, float h, float size, Color ink)
        {
            Transform t = Group("Note", f, pos).transform;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            Object.DestroyImmediate(Box("Sheet", t, Vector3.zero, new Vector3(w, h, 0.006f), M["M_Paper"]).GetComponent<Collider>());
            WorldText(t, "Text", text, new Vector3(0, 0, 0.006f), 180f, size, ink);
            t.Find("Text").GetComponent<RectTransform>().sizeDelta = new Vector2(w * 0.92f, h * 0.92f);
        }

        private static AudioSource Speaker(GameObject go, float near, float far)
        {
            var s = go.AddComponent<AudioSource>();
            s.spatialBlend = 1f; s.playOnAwake = false; s.minDistance = near; s.maxDistance = far;
            return s;
        }

        // ------------------------------------------------------------------ interactive pieces
        /// <summary>File cabinet whose third drawer opens and shows what is in it.</summary>
        private static void Drawer(Transform f, string name, Vector3 pos, float yaw, string title, string body, ClueData clue, string flag)
        {
            Transform root = Group(name, f, pos).transform;
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            Model("SM_FileCabinet", root, Vector3.zero, 0f);
            Transform slide = Group("Drawer", root, new Vector3(0, 0.705f, 0)).transform;
            slide.gameObject.AddComponent<KeepDynamic>();
            Kit(slide, "FileDrawer", 0, 0, 0.03f, 0f); // stands out a finger's width: this one can be opened
            GameObject hit = Group("Interact", root, new Vector3(0, 0.95f, 0.45f));
            hit.layer = LayerInteractable;
            var col = hit.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(0.5f, 0.7f, 0.5f);
            hit.AddComponent<OpenableContainer>().Configure("Çekmeceyi", slide, new Vector3(0, 0, 0.42f), Vector3.zero, title, body, clue, flag, Speaker(hit, 1.5f, 10f), A["SFX_Drawer"]);
        }

        /// <summary>A safe with a number lock (<see cref="CodeLock"/>). Optional: it only ever holds hidden records.</summary>
        private static void Stash(Transform f, string id, Vector3 pos, float yaw, ContentFactory.Secret secret)
        {
            Transform root = Group("Safe_" + id, f, pos).transform;
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            Kit(root, "Safe", 0, 0, 0, 0f, true);
            Transform hinge = Group("Hinge", root, new Vector3(0.26f, 0.05f, 0.25f)).transform;
            hinge.gameObject.AddComponent<KeepDynamic>();
            Kit(hinge, "SafeDoor", 0, 0, 0, 0f);
            GameObject hit = Group("Lock", root, new Vector3(0, 0.45f, 0.5f));
            hit.layer = LayerInteractable;
            var col = hit.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(0.8f, 0.9f, 0.7f);
            AudioSource audio = Speaker(hit, 1.5f, 12f);
            var door = hinge.gameObject.AddComponent<OpenableContainer>();
            door.Configure("Kasayı", hinge, Vector3.zero, new Vector3(0, 115f, 0), secret.clue.title, secret.clue.description, secret.clue, "SECRET_READ_" + id, audio, A["SFX_SafeOpen"]);
            hit.AddComponent<CodeLock>().Configure("Kasanın kilidini incele", secret.riddle, secret.code, "SECRET_OPEN_" + id, door, audio, A["SFX_AccessDenied"], A["SFX_KeypadBeep"]);
        }

        private static void GlassPatch(Transform f, float x, float z)
        {
            GameObject g = Group("GlassPatch", f, new Vector3(x, 0, z));
            for (int i = 0; i < 3; i++) Kit(g.transform, "BrokenGlass", (i - 1) * 0.55f, 0.012f, (i % 2) * 0.5f - 0.25f, i * 130f);
            var col = g.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = Vector3.up * 0.5f; col.size = new Vector3(2.1f, 1f, 1.6f);
            g.AddComponent<NoiseTrap>().Configure(Speaker(g, 2f, 18f), new[] { A["SFX_GlassCrunch_1"], A["SFX_GlassCrunch_2"], A["SFX_GlassCrunch_3"] });
        }
    }
}
