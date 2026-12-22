using System;
using System.Collections.Generic;
using System.IO;
using TheDescent.Animation;
using UnityEditor;
using UnityEngine;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// Turns the Blender characters (Art/Characters/Models, made by Tools/Blender/Characters) into game characters:
    /// humanoid import settings, PBR materials from characters.json, LODGroup, Animator and face movement.
    /// </summary>
    public static class CharacterFactory
    {
        private const string Root = "Assets/_Project/Art/Characters";
        private const float ReferenceHeight = 1.79f; // the body the motion clips were made on

        [Serializable] private class Slot { public string slot, kind, diffuse, normal; public float[] color; }
        [Serializable] private class Entry { public string name; public float height; public Slot[] materials; }
        [Serializable] private class Manifest { public Entry[] characters; }

        private static Dictionary<string, Entry> cast;
        private static RuntimeAnimatorController controller;

        /// <summary>Import settings, materials and the Animator Controller. Called once at the start of a build.</summary>
        public static void Prepare()
        {
            cast = new Dictionary<string, Entry>();
            foreach (Entry e in JsonUtility.FromJson<Manifest>(File.ReadAllText(Root + "/characters.json")).characters) cast[e.name] = e;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Textures" })) ImportTexture(AssetDatabase.GUIDToAssetPath(guid));
            foreach (string name in cast.Keys) ImportModel($"{Root}/Models/CH_{name}.fbx", false);
            ImportModel(Root + "/Models/AN_Humanoid.fbx", true);
            controller = AnimatorFactory.Build(Root + "/Models/AN_Humanoid.fbx");
        }

        public static float Height(string who) => cast[who].height;

        /// <summary>Places the character "who" under parent, facing +z, feet at the parent's origin.</summary>
        public static CharacterAnimator Create(string who, Transform parent, int layer)
        {
            Entry entry = cast[who];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/CH_{who}.fbx");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            model.name = "Model";
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            var materials = new Dictionary<string, Material>();
            foreach (Slot s in entry.materials) materials[s.slot] = MaterialFor(who, s);
            var lods = new LOD[3];
            float[] screenHeight = { 0.30f, 0.10f, 0.008f };
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = materials[mats[i].name];
                r.sharedMaterials = mats;
                r.quality = SkinQuality.Bone4;
                int level = r.name[r.name.Length - 1] - '0';
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                lods[level] = new LOD(screenHeight[level], new Renderer[] { r });
            }
            var group = model.GetComponent<LODGroup>(); // the importer adds one when meshes are called _LOD0, _LOD1 ...
            if (group == null) group = model.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();

            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var anim = model.AddComponent<CharacterAnimator>();
            anim.StrideScale = entry.height / ReferenceHeight;
            model.AddComponent<FaceAnimator>();
            return anim;
        }

        private static void ImportTexture(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            bool normal = path.EndsWith("_N.jpg"), alpha = path.EndsWith(".png");
            TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType == type && ti.alphaIsTransparency == alpha && ti.maxTextureSize == 2048) return;
            ti.textureType = type; ti.alphaIsTransparency = alpha; ti.maxTextureSize = 2048;
            ti.mipmapEnabled = true; ti.mipMapsPreserveCoverage = alpha; ti.alphaTestReferenceValue = 0.4f;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        private static void ImportModel(string path, bool clips)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            if (mi.userData == "descent-2") return;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = clips;
            mi.importBlendShapes = false; mi.importCameras = false; mi.importLights = false;
            mi.isReadable = false;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.SaveAndReimport();

            // The jaw is moved by FaceAnimator, so the humanoid rig must leave that bone alone.
            HumanDescription d = mi.humanDescription;
            var human = new List<HumanBone>(d.human);
            human.RemoveAll(b => b.humanName == "Jaw" || b.humanName == "LeftEye" || b.humanName == "RightEye");
            d.human = human.ToArray();
            mi.humanDescription = d;
            if (clips)
            {
                ModelImporterClipAnimation[] list = mi.defaultClipAnimations;
                foreach (ModelImporterClipAnimation c in list)
                {
                    c.name = c.name.Substring(c.name.LastIndexOf('|') + 1);
                    bool loop = c.name != "Reach";
                    c.loopTime = loop;
                    // The clips walk on the spot; the character controller or the NavMeshAgent moves the body.
                    c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                    c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
                }
                mi.clipAnimations = list;
                mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            }
            mi.userData = "descent-2";
            mi.SaveAndReimport();
            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(path);
            if (avatar == null || !avatar.isValid || !avatar.isHuman) throw new InvalidOperationException("Humanoid avatar is not valid: " + path);
        }

        private static Material MaterialFor(string who, Slot s)
        {
            string path = $"{Root}/Materials/M_{who}_{s.slot}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            Texture2D Tex(string file) => string.IsNullOrEmpty(file) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{file}");
            m.SetTexture("_BaseMap", Tex(s.diffuse));
            // the values in characters.json are linear light; material colours are stored as sRGB
            m.SetColor("_BaseColor", new Color(s.color[0], s.color[1], s.color[2]).gamma);
            Texture2D normal = Tex(s.normal);
            m.SetTexture("_BumpMap", normal);
            if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", s.kind == "Eyes" ? 0.85f : s.kind == "Skin" ? 0.36f : s.kind == "Teeth" ? 0.6f : s.kind == "Hair" ? 0.32f : 0.16f);

            bool cutout = s.kind == "Hair" || s.kind == "Eyes", blended = s.kind == "Brow" || s.kind == "Lash";
            m.SetFloat("_Cull", s.kind == "Skin" || s.kind == "Teeth" || s.kind == "Eyes" ? 2f : 0f); // cloth and hair are single sheets
            m.doubleSidedGI = false;
            m.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            m.SetFloat("_Cutoff", s.kind == "Eyes" ? 0.1f : 0.4f);
            if (cutout) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Surface", blended ? 1f : 0f);
            m.SetFloat("_SrcBlend", blended ? 5f : 1f); m.SetFloat("_DstBlend", blended ? 10f : 0f);
            m.SetFloat("_ZWrite", blended ? 0f : 1f);
            if (blended) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", blended ? "Transparent" : cutout ? "TransparentCutout" : "Opaque");
            m.renderQueue = blended ? 3000 : cutout ? 2450 : 2000;

            if (who == "Golge" && s.kind == "Eyes") // two pale eyes: the only thing visible far out in the dark
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", new Color(0.85f, 0.95f, 1f) * 3.5f);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
