using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// Creates the four graphics quality levels (Düşük / Orta / Yüksek / Ultra).
    /// Each level has its own URP asset so shadows, SSAO, HDR and render scale can differ.
    /// Low and Medium use a renderer copy with SSAO switched off (it is a full-screen effect).
    /// Safe to run repeatedly: assets are overwritten in place, never duplicated.
    /// Menu: The Descent > Setup Graphics Quality Levels
    /// </summary>
    public static class GraphicsSetup
    {
        private const string Folder = "Assets/_Project/Settings/Quality";
        private const string SourceAsset = "Assets/Settings/PC_RPAsset.asset";
        private const string SourceRenderer = "Assets/Settings/PC_Renderer.asset";

        private struct Tier
        {
            public string name;
            public bool ssao, softShadows, hdr, addShadows;
            public int shadowAtlas, mainShadowRes, textureLimit, aniso;
            public float shadowDistance, renderScale, lodBias;
        }

        private static readonly Tier[] Tiers =
        {
            new Tier { name = "Düşük",  ssao = false, softShadows = false, hdr = false, addShadows = true, shadowAtlas = 512,  mainShadowRes = 512,  shadowDistance = 15f, renderScale = 0.85f, textureLimit = 1, aniso = 0, lodBias = 0.6f },
            new Tier { name = "Orta",   ssao = false, softShadows = false, hdr = true,  addShadows = true, shadowAtlas = 1024, mainShadowRes = 1024, shadowDistance = 22f, renderScale = 1f,    textureLimit = 0, aniso = 1, lodBias = 1f },
            new Tier { name = "Yüksek", ssao = true,  softShadows = true,  hdr = true,  addShadows = true, shadowAtlas = 2048, mainShadowRes = 2048, shadowDistance = 30f, renderScale = 1f,    textureLimit = 0, aniso = 1, lodBias = 1.5f },
            new Tier { name = "Ultra",  ssao = true,  softShadows = true,  hdr = true,  addShadows = true, shadowAtlas = 4096, mainShadowRes = 2048, shadowDistance = 40f, renderScale = 1f,    textureLimit = 0, aniso = 2, lodBias = 2f },
        };

        public const int DefaultLevel = 2; // Yüksek

        [MenuItem("The Descent/Setup Graphics Quality Levels")]
        public static void Setup()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project/Settings", "Quality");

            // Renderer without SSAO for the cheaper tiers.
            string litePath = $"{Folder}/Renderer_Lite.asset";
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(litePath) == null) AssetDatabase.CopyAsset(SourceRenderer, litePath);
            var lite = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(litePath);
            foreach (ScriptableRendererFeature f in lite.rendererFeatures) f.SetActive(false);
            EditorUtility.SetDirty(lite);
            var full = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(SourceRenderer);
            ConfigureSsao(full);

            var assets = new UniversalRenderPipelineAsset[Tiers.Length];
            for (int i = 0; i < Tiers.Length; i++)
            {
                Tier t = Tiers[i];
                string path = $"{Folder}/RP_{i}_{Ascii(t.name)}.asset";
                if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path) == null) AssetDatabase.CopyAsset(SourceAsset, path);
                var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                var so = new SerializedObject(rp);
                SetObjectArray(so, "m_RendererDataList", t.ssao ? (Object)full : lite);
                SetBool(so, "m_SupportsHDR", t.hdr);
                SetFloat(so, "m_RenderScale", t.renderScale);
                SetInt(so, "m_MSAA", 1);
                SetBool(so, "m_AdditionalLightShadowsSupported", t.addShadows);
                SetInt(so, "m_AdditionalLightsShadowmapResolution", t.shadowAtlas);
                SetInt(so, "m_MainLightShadowmapResolution", t.mainShadowRes);
                SetFloat(so, "m_ShadowDistance", t.shadowDistance);
                SetInt(so, "m_ShadowCascadeCount", 1); // no directional sun underground: cascades are wasted work
                SetBool(so, "m_SoftShadowsSupported", t.softShadows);
                SetInt(so, "m_AdditionalLightsShadowResolutionTierLow", t.shadowAtlas / 8);
                SetInt(so, "m_AdditionalLightsShadowResolutionTierMedium", t.shadowAtlas / 4);
                SetInt(so, "m_AdditionalLightsShadowResolutionTierHigh", t.shadowAtlas / 2);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rp);
                assets[i] = rp;
            }

            // Quality levels in ProjectSettings/QualitySettings.asset
            var qsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            var qs = new SerializedObject(qsAsset);
            SerializedProperty levels = qs.FindProperty("m_QualitySettings");
            int template = Mathf.Max(0, levels.arraySize - 1); // the original "PC" level
            while (levels.arraySize < Tiers.Length) levels.InsertArrayElementAtIndex(template);
            while (levels.arraySize > Tiers.Length) levels.DeleteArrayElementAtIndex(levels.arraySize - 1);
            for (int i = 0; i < Tiers.Length; i++)
            {
                SerializedProperty q = levels.GetArrayElementAtIndex(i);
                q.FindPropertyRelative("name").stringValue = Tiers[i].name;
                q.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
                q.FindPropertyRelative("vSyncCount").intValue = 1;
                q.FindPropertyRelative("globalTextureMipmapLimit").intValue = Tiers[i].textureLimit;
                q.FindPropertyRelative("anisotropicTextures").intValue = Tiers[i].aniso;
                q.FindPropertyRelative("lodBias").floatValue = Tiers[i].lodBias;
                SerializedProperty excluded = q.FindPropertyRelative("excludedTargetPlatforms");
                if (excluded != null) excluded.ClearArray(); // the old "Mobile" level was hidden on PC, shifting every index
                SerializedProperty rr = q.FindPropertyRelative("realtimeReflectionProbes");
                if (rr != null) rr.boolValue = false;
            }
            qs.FindProperty("m_CurrentQuality").intValue = DefaultLevel;
            SerializedProperty perPlatform = qs.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < perPlatform.arraySize; i++)
                perPlatform.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = DefaultLevel;
            qs.ApplyModifiedPropertiesWithoutUndo();

            QualitySettings.SetQualityLevel(DefaultLevel, true);

            // Player: pause when the window loses focus (no wasted frames behind other windows).
            PlayerSettings.runInBackground = false;
            PlayerSettings.enableFrameTimingStats = true; // CPU/GPU frame times for the F3 overlay and -benchmark
            PlayerSettings.productName = "The Descent";
            PlayerSettings.companyName = "TheDescent";

            AssetDatabase.SaveAssets();
            Debug.Log("[GraphicsSetup] 4 quality levels configured. Default: " + Tiers[DefaultLevel].name);
        }

        /// <summary>Cheaper SSAO: half resolution, low blur. Visually almost identical in dark scenes.</summary>
        private static void ConfigureSsao(UniversalRendererData data)
        {
            foreach (ScriptableRendererFeature f in data.rendererFeatures)
            {
                if (f == null || !f.GetType().Name.Contains("AmbientOcclusion")) continue;
                var so = new SerializedObject(f);
                SerializedProperty s = so.FindProperty("m_Settings");
                if (s == null) continue;
                SetRel(s, "Downsample", p => p.boolValue = true);
                SetRel(s, "BlurQuality", p => p.enumValueIndex = 2);  // Low
                SetRel(s, "Samples", p => p.enumValueIndex = 2);      // Low
                SetRel(s, "SampleCount", p => p.intValue = 2);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(f);
            }
        }

        private static string Ascii(string s) => s.Replace("ü", "u").Replace("ş", "s").Replace("Ü", "U").Replace("ı", "i");

        private static void SetRel(SerializedProperty parent, string name, System.Action<SerializedProperty> set)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p != null) set(p);
        }

        private static SerializedProperty Find(SerializedObject so, string name)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) Debug.LogWarning($"[GraphicsSetup] property {name} not found on {so.targetObject.name}");
            return p;
        }

        private static void SetBool(SerializedObject so, string n, bool v) { var p = Find(so, n); if (p != null) p.boolValue = v; }
        private static void SetInt(SerializedObject so, string n, int v) { var p = Find(so, n); if (p != null) p.intValue = v; }
        private static void SetFloat(SerializedObject so, string n, float v) { var p = Find(so, n); if (p != null) p.floatValue = v; }

        private static void SetObjectArray(SerializedObject so, string n, Object v)
        {
            var p = Find(so, n);
            if (p == null) return;
            p.arraySize = 1;
            p.GetArrayElementAtIndex(0).objectReferenceValue = v;
        }
    }
}
