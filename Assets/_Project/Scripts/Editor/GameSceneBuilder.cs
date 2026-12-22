using System.Collections.Generic;
using TheDescent.AI;
using TheDescent.Animation;
using TheDescent.Audio;
using TheDescent.CameraSystem;
using TheDescent.Core;
using TheDescent.Dialogue;
using TheDescent.Elevator;
using TheDescent.Interaction;
using TheDescent.Inventory;
using TheDescent.NPC;
using TheDescent.Player;
using TheDescent.Puzzles;
using TheDescent.UI;
using TMPro;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static TheDescent.EditorTools.SceneKit;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// Builds the whole playable game scene from code: menu "The Descent > Build Game Scene".
    ///
    /// Why generate the scene instead of placing everything by hand?
    /// - It is reproducible: if something breaks, rebuild in one click.
    /// - Every number (room size, light colour, camera distance) is visible and explainable.
    /// - The result is still a normal Unity scene you can open and tweak by hand.
    /// </summary>
    public static class GameSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Game/Game.unity";
        public const float FloorSpacing = 14f;     // vertical distance between floors
        public const float HallHeight = 6f;
        public const float ShaftHalf = 3.0f;       // inner half-width of the shaft
        public const float WallT = 0.4f;           // wall thickness
        public const float DoorHalf = 1.4f;        // half-width of the landing doorway
        public const float DoorHeight = 3.2f;

        /// <summary>Counter height of SM_RegistrarDesk. Its lamp reaches 1.65 m, above the player's eyes (1.6 m).</summary>
        private const float DeskTop = 1.15f;

        public static float FloorY(int floor) => -(7 - floor) * FloorSpacing;

        private static Dictionary<string, Material> M;
        private static Dictionary<string, AudioClip> A;

        [MenuItem("The Descent/Build Game Scene", priority = 1)]
        public static void Build()
        {
            EnsureLayers("Environment", "Interactable", "Player", "NPC");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Scenes/Game"))
                AssetDatabase.CreateFolder("Assets/_Project/Scenes", "Game");
            ConfigureRenderer();
            GraphicsSetup.Setup();
            SceneOptimizer.PrepareModelImports();
            CreateMaterials();
            LoadAudio();
            ContentFactory.Content content = ContentFactory.CreateAll();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------- systems ----------------
            GameObject systems = new GameObject("[Systems]");
            systems.AddComponent<GameStateManager>();
            systems.AddComponent<ProgressionManager>();
            InventoryManager inventory = systems.AddComponent<InventoryManager>();
            foreach (ClueData c in content.allClues) inventory.RegisterClue(c);
            FloorManager floorManager = systems.AddComponent<FloorManager>();
            systems.AddComponent<ObjectiveManager>();
            systems.AddComponent<DialogueManager>();
            AudioSource ambience = systems.AddComponent<AudioSource>();
            ambience.clip = A["AMB_FacilityDrone"]; ambience.loop = true; ambience.playOnAwake = true; ambience.volume = 0.35f; ambience.spatialBlend = 0f;
            systems.AddComponent<SoundTag>().category = SoundCategory.Ambient;
            systems.AddComponent<AudioSettingsManager>();
            systems.AddComponent<SaveManager>();

            // ---------------- world ----------------
            Transform world = new GameObject("[World]").transform;
            Transform shaft = Group("Shaft", world).transform;
            BuildShaft(shaft);

            GameObject floor7 = Group("Floor_07_Registry", world, new Vector3(0, FloorY(7), 0));
            GameObject floor6 = Group("Floor_06_Surveillance", world, new Vector3(0, FloorY(6), 0));
            GameObject floor5 = Group("Floor_05_Garden", world, new Vector3(0, FloorY(5), 0));
            GameObject floor4 = Group("Floor_04_Machine", world, new Vector3(0, FloorY(4), 0));
            GameObject floor3 = Group("Floor_03_Ward", world, new Vector3(0, FloorY(3), 0));
            GameObject floor2 = Group("Floor_02_Archive", world, new Vector3(0, FloorY(2), 0));
            GameObject floor1 = Group("Floor_01_Foundation", world, new Vector3(0, FloorY(1), 0));

            // ---------------- player & camera ----------------
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Input/DescentControls.inputactions");
            Vector3 spawn = new Vector3(-14f, FloorY(7), -1.6f);
            (GameObject player, PlayerInputReader input, PlayerInteractor interactor, Transform camTarget) = BuildPlayer(actions, spawn, 90f);
            (Camera cam, CinemachineImpulseSource impulse) = BuildCamera(camTarget, player.GetComponent<PlayerCameraRig>());
            player.GetComponent<PlayerController>().CameraTransform = cam.transform;
            interactor.Configure(input, cam.transform, player.transform.Find("Eye"), 1 << LayerInteractable | 1 << LayerNPC, 1 << LayerEnvironment);

            // ---------------- elevator ----------------
            ElevatorController elevator = BuildElevator(world, impulse);

            // ---------------- floors ----------------
            Transform spawn7 = Group("PlayerSpawn", floor7.transform, spawn - floor7.transform.position).transform;
            BuildFloor7(floor7.transform, content, elevator, player.transform);
            Transform spawn6 = Group("PlayerSpawn", floor6.transform, new Vector3(0, 0, -5.6f)).transform;
            spawn6.localRotation = Quaternion.Euler(0, 180f, 0);
            BuildFloor6(floor6.transform, content, player.transform);
            Transform spawn5 = Group("PlayerSpawn", floor5.transform, new Vector3(0, 0, -5.6f)).transform;
            spawn5.localRotation = Quaternion.Euler(0, 180f, 0);
            BuildFloor5(floor5.transform, content);
            Transform spawn4 = Group("PlayerSpawn", floor4.transform, new Vector3(0, 0, -5.6f)).transform;
            spawn4.localRotation = Quaternion.Euler(0, 180f, 0);
            BuildFloor4(floor4.transform, content);
            Transform spawn3 = Group("PlayerSpawn", floor3.transform, new Vector3(0, 0, -5.6f)).transform;
            spawn3.localRotation = Quaternion.Euler(0, 180f, 0);
            BuildFloor3(floor3.transform, content);
            Transform spawn2 = Group("PlayerSpawn", floor2.transform, new Vector3(0, 0, -5.6f)).transform;
            spawn2.localRotation = Quaternion.Euler(0, 180f, 0);
            BuildFloor2(floor2.transform, content);
            Transform spawn1 = Group("PlayerSpawn", floor1.transform, new Vector3(0, 0, -5.6f)).transform;
            spawn1.localRotation = Quaternion.Euler(0, 180f, 0);
            BuildFloor1(floor1.transform, content);

            floorManager.Configure(new List<FloorEntry>
            {
                new FloorEntry { data = content.floor7, root = floor7, spawnPoint = spawn7 },
                new FloorEntry { data = content.floor6, root = floor6, spawnPoint = spawn6 },
                new FloorEntry { data = content.floor5, root = floor5, spawnPoint = spawn5 },
                new FloorEntry { data = content.floor4, root = floor4, spawnPoint = spawn4 },
                new FloorEntry { data = content.floor3, root = floor3, spawnPoint = spawn3 },
                new FloorEntry { data = content.floor2, root = floor2, spawnPoint = spawn2 },
                new FloorEntry { data = content.floor1, root = floor1, spawnPoint = spawn1 },
            }, 7);

            // ---------------- post-processing ----------------
            BuildVolume();

            // ---------------- performance & graphics options ----------------
            systems.AddComponent<LightBudget>().Configure(cam.transform);
            systems.AddComponent<GraphicsSettingsManager>().Configure(Object.FindFirstObjectByType<Volume>(), cam);

            // ---------------- UI ----------------
            BuildUI(input, interactor);
            BuildStealthUI(systems, player);
            BuildKeypadUI();
            BuildMainMenu();

            systems.AddComponent<FlagEndingTrigger>().Configure(ContentFactory.EndingSurface, "SON — YÜZEY",
                "Merdivenin son basamağında rüzgâr var. Gerçek rüzgâr.\n\n" +
                "Arkanda tesis susuyor. Hücre 41'de bu gece kimse uyanmayacak. Kırk bir iniş, tek bir çıkış.\n\n" +
                "Bir süre sonra merdivende ikinci bir ayak sesi duyuyorsun. Dönüp bakmıyorsun; kim olduğunu biliyorsun. " +
                "14 Mart'ta verilen söz tutuldu.\n\nAdın aklına geliyor. Bu sefer unutmuyorsun.");
            systems.AddComponent<FlagEndingTrigger>().Configure(ContentFactory.Ending42, "SON — KAYIT 42",
                "Işık beyaza dönüyor. Bir ses, senin sesin, numaranı son kez okuyor.\n\n" +
                "Çok yukarıda bir kapı açılıyor ve Mara güneşe çıkıyor. Arkasına bakmıyor.\n\n" +
                "Hücre 41'de bir yatak gıcırdıyor. Duvarda kırk bir çentik var. Masada bir kâğıt: YENİDEN KAYIT.\n\n" +
                "<i>\"Kayıt 42'ye izin verme.\"</i> Bu sefer de unuttun.");

            // ---------------- navigation ----------------
            BakeNavMesh(floor7);
            BakeNavMesh(floor6);
            BakeNavMesh(floor5);
            BakeNavMesh(floor4);
            BakeNavMesh(floor3);
            BakeNavMesh(floor2);
            BakeNavMesh(floor1);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = content.floor7.ambientColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = content.floor7.fogColor;
            RenderSettings.fogDensity = content.floor7.fogDensity;

            // ---------------- static batching, shadow casters ----------------
            SceneOptimizer.Optimize();

            // Clue database for the save system: every ClueData asset on disk, written through SerializedObject
            // (filling the list at AddComponent time did not survive into the saved scene).
            FillClueDatabase(inventory);

            System.IO.Directory.CreateDirectory("Assets/_Project/Scenes/Game");
            EditorSceneManager.SaveScene(scene, ScenePath);
            SceneOptimizer.ClearOcclusion();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[TheDescent] Game scene built: " + ScenePath);
        }

        /// <summary>
        /// Forward+ removes URP's "4 lights per object" limit: big floor slabs are lit by every
        /// nearby lamp instead of only the four closest ones.
        /// </summary>
        private static void ConfigureRenderer()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (data != null && data.renderingMode != RenderingMode.ForwardPlus)
            {
                data.renderingMode = RenderingMode.ForwardPlus;
                EditorUtility.SetDirty(data);
            }
        }

        // =====================================================================================
        //  MATERIALS & AUDIO
        // =====================================================================================
        private static void CreateMaterials()
        {
            Texture2D concrete = ConcreteTexture("T_Concrete_Wall", new Color(0.62f, 0.61f, 0.58f), 0.8f, 11, false);
            Texture2D floorTex = ConcreteTexture("T_Concrete_Floor", new Color(0.45f, 0.45f, 0.46f), 1f, 23, true);
            Texture2D concreteN = NormalFromHeight(concrete, "T_Concrete_Wall_N", 0.08f);
            Texture2D floorN = NormalFromHeight(floorTex, "T_Concrete_Floor_N", 0.06f);

            M = new Dictionary<string, Material>
            {
                ["Concrete"] = Mat("M_ConcreteWall", Color.white, 0f, 0.15f, concrete, concreteN, new Vector2(0.25f, 0.25f)),
                ["Floor"] = Mat("M_ConcreteFloor", Color.white, 0f, 0.35f, floorTex, floorN, new Vector2(0.25f, 0.25f)),
                ["ConcreteDark"] = Mat("M_ConcreteDark", new Color(0.45f, 0.45f, 0.47f), 0f, 0.1f, concrete, concreteN, new Vector2(0.2f, 0.2f)),
                ["M_Concrete"] = Mat("M_Concrete", new Color(0.55f, 0.54f, 0.52f), 0f, 0.15f, concrete, concreteN, Vector2.one),
                ["M_Steel"] = Mat("M_Steel", Palette.Steel, 0.85f, 0.55f),
                ["M_Rust"] = Mat("M_Rust", Palette.Rust, 0.5f, 0.25f),
                ["M_Fabric"] = Mat("M_Fabric", Palette.Canvas, 0f, 0.05f),
                ["M_Dark"] = Mat("M_Dark", Palette.Graphite, 0.3f, 0.4f),
                ["M_Amber"] = Mat("M_Amber", Palette.Amber, 0f, 0.6f, emission: Palette.Amber * 2.5f),
                ["M_LightPanel"] = Mat("M_LightPanel", Palette.ColdLight, 0f, 0.7f, emission: Palette.ColdLight * 3f),
                ["M_Wood"] = Mat("M_Wood", Palette.Wood, 0f, 0.2f),
                ["M_Paper"] = Mat("M_Paper", Palette.Paper, 0f, 0.05f),
                ["M_Suit"] = Mat("M_Suit", Palette.Canvas, 0f, 0.1f),
                ["M_Skin"] = Mat("M_Skin", Palette.Skin, 0f, 0.35f),
                ["M_Boot"] = Mat("M_Boot", Palette.Graphite, 0.2f, 0.5f),
                ["M_Patch"] = Mat("M_Patch", Palette.Amber, 0f, 0.4f, emission: Palette.Amber * 0.6f),
                ["M_Suit_Player"] = Mat("M_Suit_Player", Palette.PlayerSuit, 0f, 0.15f),
                ["M_Suit_Registrar"] = Mat("M_Suit_Registrar", Palette.RegistrarSuit, 0.1f, 0.35f),
                ["M_Plant"] = Mat("M_Plant", Palette.Moss, 0f, 0.2f),
                ["M_Suit_Guard"] = Mat("M_Suit_Guard", new Color(0.13f, 0.15f, 0.18f), 0.1f, 0.3f),
                ["M_Suit_Budayici"] = Mat("M_Suit_Budayici", new Color(0.12f, 0.24f, 0.13f), 0f, 0.2f),
                ["M_Suit_Golge"] = Mat("M_Suit_Golge", new Color(0.03f, 0.03f, 0.04f), 0f, 0.05f),
                ["M_Suit_Gozcu"] = Mat("M_Suit_Gozcu", new Color(0.62f, 0.62f, 0.6f), 0f, 0.15f),
                ["M_Suit_Teo"] = Mat("M_Suit_Teo", new Color(0.33f, 0.36f, 0.3f), 0f, 0.1f),
                ["M_Monitor"] = Mat("M_Monitor", new Color(0.05f, 0.08f, 0.15f), 0f, 0.8f, emission: new Color(0.18f, 0.32f, 0.85f) * 0.8f),
                ["M_MonitorDim"] = Mat("M_MonitorDim", new Color(0.03f, 0.04f, 0.06f), 0f, 0.8f, emission: new Color(0.18f, 0.32f, 0.85f) * 0.25f),
                ["M_TermScreen"] = Mat("M_TermScreen", new Color(0.02f, 0.06f, 0.03f), 0f, 0.8f, emission: new Color(0.35f, 1f, 0.55f) * 1.4f),
                ["M_CamLED"] = Mat("M_CamLED", Color.black, 0f, 0.5f, emission: new Color(1f, 0.1f, 0.08f) * 4f),
                ["M_LampRed"] = Mat("M_LampRed", Color.black, 0f, 0.5f, emission: new Color(1f, 0.15f, 0.1f) * 3f),
                ["M_LampGreen"] = Mat("M_LampGreen", Color.black, 0f, 0.5f, emission: new Color(0.3f, 1f, 0.45f) * 3f),
                // Floor 5 (garden / infirmary)
                ["M_ClinicWall"] = Mat("M_ClinicWall", new Color(0.78f, 0.82f, 0.8f), 0f, 0.35f, concrete, concreteN, new Vector2(0.25f, 0.25f)),
                ["M_Tile"] = Mat("M_Tile", new Color(0.82f, 0.86f, 0.85f), 0f, 0.6f, floorTex, floorN, new Vector2(0.5f, 0.5f)),
                ["M_Soil"] = Mat("M_Soil", new Color(0.2f, 0.15f, 0.1f), 0f, 0.1f, floorTex, floorN, new Vector2(0.3f, 0.3f)),
                ["M_Leaf"] = Mat("M_Leaf", new Color(0.22f, 0.5f, 0.2f), 0f, 0.35f),
                ["M_LeafDark"] = Mat("M_LeafDark", new Color(0.1f, 0.3f, 0.14f), 0f, 0.3f),
                ["M_GrowLamp"] = Mat("M_GrowLamp", Color.black, 0f, 0.5f, emission: new Color(0.6f, 1f, 0.65f) * 2.2f),
                ["M_GlassPanel"] = Mat("M_GlassPanel", new Color(0.12f, 0.2f, 0.16f), 0.1f, 0.92f, emission: new Color(0.45f, 0.7f, 0.5f) * 0.9f),
                ["M_Brass"] = Mat("M_Brass", new Color(0.72f, 0.56f, 0.28f), 0.9f, 0.6f),
                ["M_Bottle"] = Mat("M_Bottle", new Color(0.35f, 0.25f, 0.15f), 0.1f, 0.85f),
                ["M_PillGreen"] = Mat("M_PillGreen", new Color(0.2f, 0.5f, 0.3f), 0f, 0.8f, emission: new Color(0.3f, 0.9f, 0.45f) * 0.5f),
                ["M_Suit_Selin"] = Mat("M_Suit_Selin", new Color(0.9f, 0.92f, 0.9f), 0f, 0.25f),
                // Floor 4 (machine floor)
                ["M_Grate"] = Mat("M_Grate", new Color(0.34f, 0.31f, 0.28f), 0.1f, 0.3f, floorTex, floorN, new Vector2(0.6f, 0.6f)),
                ["M_GenPaint"] = Mat("M_GenPaint", new Color(0.26f, 0.32f, 0.27f), 0.1f, 0.35f),
                ["M_Sodium"] = Mat("M_Sodium", Color.black, 0f, 0.5f, emission: new Color(1f, 0.45f, 0.12f) * 1.6f),
                ["M_SodiumOff"] = Mat("M_SodiumOff", new Color(0.12f, 0.1f, 0.08f), 0.2f, 0.5f),
                ["M_IndGreen"] = Mat("M_IndGreen", new Color(0.1f, 0.5f, 0.2f), 0f, 0.5f, emission: new Color(0.2f, 0.9f, 0.35f) * 0.9f),
                ["M_IndRed"] = Mat("M_IndRed", new Color(0.5f, 0.08f, 0.05f), 0f, 0.5f, emission: new Color(1f, 0.15f, 0.1f) * 0.9f),
                ["M_IndOff"] = Mat("M_IndOff", new Color(0.08f, 0.08f, 0.08f), 0.1f, 0.6f),
                ["M_Fire"] = Mat("M_Fire", Color.black, 0f, 0.3f, emission: new Color(1f, 0.4f, 0.1f) * 4f),
                ["M_Suit_Bekir"] = Mat("M_Suit_Bekir", new Color(0.24f, 0.3f, 0.38f), 0f, 0.15f),
                ["M_Suit_Kazanci"] = Mat("M_Suit_Kazanci", new Color(0.32f, 0.21f, 0.12f), 0.7f, 0.45f),
                // Floor 3 (ward)
                ["M_WarmWall"] = Mat("M_WarmWall", new Color(0.8f, 0.72f, 0.56f), 0f, 0.15f),
                ["M_Blanket"] = Mat("M_Blanket", new Color(0.55f, 0.16f, 0.14f), 0f, 0.05f),
                ["M_BlanketBlue"] = Mat("M_BlanketBlue", new Color(0.2f, 0.27f, 0.42f), 0f, 0.05f),
                ["M_Locker"] = Mat("M_Locker", new Color(0.36f, 0.42f, 0.36f), 0.2f, 0.35f),
                ["M_Linen"] = Mat("M_Linen", new Color(0.82f, 0.8f, 0.74f), 0f, 0.3f),
                ["M_Suit_Defne"] = Mat("M_Suit_Defne", new Color(0.5f, 0.38f, 0.42f), 0f, 0.15f),
                ["M_Suit_Kaan"] = Mat("M_Suit_Kaan", new Color(0.35f, 0.33f, 0.24f), 0f, 0.15f),
                ["M_Steam"] = TransparentUnlit("M_Steam", new Color(0.92f, 0.96f, 0.95f, 0.4f), SoftPuffTexture()),
            };

            // Point every FBX's Blender material slots at these URP materials.
            var remap = new Dictionary<string, Material>();
            foreach (string key in new[] { "M_Concrete", "M_Steel", "M_Rust", "M_Fabric", "M_Dark", "M_Amber", "M_LightPanel", "M_Wood", "M_Paper", "M_Suit", "M_Skin", "M_Boot", "M_Patch" })
                remap[key] = M[key];
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art" }))
                RemapModelMaterials(AssetDatabase.GUIDToAssetPath(guid), remap);
        }

        /// <summary>URP Unlit, alpha-blended (steam puffs). Alpha is driven per renderer by MaterialPropertyBlock.</summary>
        /// <summary>64×64 soft radial blob (white, alpha falls off smoothly), for steam billboards.</summary>
        private static Texture2D SoftPuffTexture()
        {
            string path = "Assets/_Project/Art/Textures/T_SoftPuff.png";
            if (!System.IO.File.Exists(path))
            {
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
                var noise = new System.Random(5);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - r);
                        a = a * a * (3f - 2f * a);                           // smoothstep falloff
                        a *= 0.85f + 0.15f * (float)noise.NextDouble();      // a little grain
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material TransparentUnlit(string name, Color color, Texture2D map = null)
        {
            string path = $"Assets/_Project/Art/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetTexture("_BaseMap", map);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void LoadAudio()
        {
            A = new Dictionary<string, AudioClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio" }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                A[clip.name] = clip;
            }
        }

        // =====================================================================================
        //  SHAFT (all seven floors)
        // =====================================================================================
        private static void BuildShaft(Transform shaft)
        {
            float outer = ShaftHalf + WallT;
            float top = FloorY(7) + HallHeight;
            float bottom = FloorY(1) - 2f;

            // Pit floor
            BoxMinMax("Pit", shaft, new Vector3(-outer, bottom - 0.5f, -outer), new Vector3(outer, bottom, outer), M["ConcreteDark"]);
            // North, east, west walls run the whole height
            BoxMinMax("Wall_N", shaft, new Vector3(-outer, bottom, ShaftHalf), new Vector3(outer, top, outer), M["ConcreteDark"]);
            BoxMinMax("Wall_W", shaft, new Vector3(-outer, bottom, -outer), new Vector3(-ShaftHalf, top, ShaftHalf), M["ConcreteDark"]);
            BoxMinMax("Wall_E", shaft, new Vector3(ShaftHalf, bottom, -outer), new Vector3(outer, top, ShaftHalf), M["ConcreteDark"]);

            // South wall: one segment per floor with a doorway, so every landing has an opening.
            for (int f = 7; f >= 1; f--)
            {
                float y0 = f == 1 ? bottom : FloorY(f) - FloorSpacing + HallHeight; // fill down to the floor below's ceiling
                y0 = f == 1 ? bottom : FloorY(f - 1) + HallHeight;
                float y1 = f == 7 ? top : FloorY(f) + HallHeight;
                float fy = FloorY(f);
                Transform seg = Group($"SouthWall_F{f}", shaft).transform;
                BoxMinMax("Left", seg, new Vector3(-outer, y0, -outer), new Vector3(-DoorHalf, y1, -ShaftHalf), M["Concrete"]);
                BoxMinMax("Right", seg, new Vector3(DoorHalf, y0, -outer), new Vector3(outer, y1, -ShaftHalf), M["Concrete"]);
                BoxMinMax("Lintel", seg, new Vector3(-DoorHalf, fy + DoorHeight, -outer), new Vector3(DoorHalf, y1, -ShaftHalf), M["Concrete"]);
                BoxMinMax("Below", seg, new Vector3(-DoorHalf, y0, -outer), new Vector3(DoorHalf, fy - 0.4f, -ShaftHalf), M["Concrete"]);
                // Sill: bridges the gap between the landing and the cabin so nobody falls in.
                BoxMinMax("Sill", seg, new Vector3(-DoorHalf, fy - 0.4f, -outer), new Vector3(DoorHalf, fy, -2.15f), M["M_Steel"]);
                // Amber floor number painted above every doorway.
                var label = new GameObject($"FloorNumber_{f}");
                label.transform.SetParent(seg, false);
                label.transform.position = new Vector3(0, fy + DoorHeight + 0.55f, -outer - 0.02f);
                var tmp = label.AddComponent<TextMeshPro>();
                tmp.font = UIFont; tmp.text = f.ToString(); tmp.fontSize = 9; tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Palette.Amber; tmp.rectTransform.sizeDelta = new Vector2(2, 1.2f);
            }

            // Steel frame inside the shaft: visible while riding through the open cabin.
            for (int f = 7; f >= 1; f--)
            {
                GameObject frame = Model("SM_ShaftFrame", shaft, new Vector3(0, FloorY(f) - FloorSpacing + HallHeight, 0), 0f, false);
                frame.transform.localScale = new Vector3(0.9f, 1f, 0.9f);
                frame.name = $"ShaftFrame_F{f}";
            }

            // Dim work lights down the shaft so the descent reads visually.
            for (int f = 7; f >= 1; f--)
                PointLight($"ShaftLight_F{f}", shaft, new Vector3(2.6f, FloorY(f) - 5f, 2.6f), Palette.Amber, 12f, 10f);
        }

        // =====================================================================================
        //  ELEVATOR
        // =====================================================================================
        private static ElevatorController BuildElevator(Transform world, CinemachineImpulseSource impulse)
        {
            GameObject root = Group("Elevator", world);
            ElevatorController controller = root.AddComponent<ElevatorController>();

            GameObject cabin = Group("Cabin", root.transform, new Vector3(0, FloorY(7), 0));
            Model("SM_ElevatorCabin", cabin.transform, Vector3.zero, 180f, false); // model front faces +Z; opening must face the landing (-Z)
            Material inv = null; // colliders only
            _ = inv;
            // Colliders: floor, back, sides, roof. The front (-Z) stays open.
            AddCollider(cabin, new Vector3(0, -0.075f, 0), new Vector3(4.2f, 0.15f, 4.2f));
            AddCollider(cabin, new Vector3(0, 1.7f, 2.05f), new Vector3(4.2f, 3.4f, 0.1f));
            AddCollider(cabin, new Vector3(-2.05f, 1.7f, 0), new Vector3(0.1f, 3.4f, 4.2f));
            AddCollider(cabin, new Vector3(2.05f, 1.7f, 0), new Vector3(0.1f, 3.4f, 4.2f));
            AddCollider(cabin, new Vector3(0, 3.5f, 0), new Vector3(4.2f, 0.2f, 4.2f));
            var body = cabin.AddComponent<Rigidbody>();
            body.isKinematic = true; // moving collider: kinematic rigidbody keeps physics happy

            // Interior trigger
            GameObject trig = Group("InsideTrigger", cabin.transform, new Vector3(0, 1.4f, 0.2f));
            var box = trig.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = new Vector3(3.8f, 2.6f, 3.4f);
            trig.AddComponent<ElevatorCabinTrigger>().Configure(controller);

            // Control panel inside, right-hand wall near the door
            GameObject panel = Model("SM_ElevatorControlPanel", cabin.transform, new Vector3(1.95f, 1.3f, -1.2f), 180f, false, LayerInteractable);
            panel.name = "CabinPanel";
            var pc = panel.AddComponent<BoxCollider>(); pc.isTrigger = true; pc.size = new Vector3(0.4f, 0.8f, 0.6f);
            panel.AddComponent<ElevatorCabinPanel>();

            // Cabin light travels with the cabin
            PointLight("CabinLight", cabin.transform, new Vector3(0, 3.0f, 0), Palette.ColdLight, 8f, 7f);

            AudioSource cabinAudio = cabin.AddComponent<AudioSource>();
            cabinAudio.spatialBlend = 1f; cabinAudio.playOnAwake = false; cabinAudio.minDistance = 3f; cabinAudio.maxDistance = 30f;
            AudioSource hum = Group("Hum", cabin.transform).AddComponent<AudioSource>();
            hum.clip = A["SFX_ElevatorHum"]; hum.loop = true; hum.playOnAwake = false; hum.spatialBlend = 0.6f; hum.volume = 0.7f;

            controller.Configure(cabin.transform, cabinAudio, hum, A["SFX_AccessDenied"], A["SFX_ElevatorStart"], A["SFX_ElevatorArrive"], impulse);

            // A stop + landing doors for every built floor.
            foreach (int f in new[] { 7, 6, 5, 4, 3, 2, 1 })
            {
                Transform stop = Group($"Stop_F{f}", root.transform, new Vector3(0, FloorY(f), 0)).transform;
                ElevatorDoors doors = BuildLandingDoors(root.transform, f);
                controller.Stops.Add(new ElevatorStop { floorNumber = f, stopPoint = stop, doors = doors });
            }
            return controller;
        }

        private static void AddCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center; c.size = size;
        }

        private static ElevatorDoors BuildLandingDoors(Transform parent, int floor)
        {
            float z = -(ShaftHalf + WallT) - 0.06f;
            GameObject group = Group($"LandingDoors_F{floor}", parent, new Vector3(0, FloorY(floor), z));
            GameObject left = Model("SM_ElevatorDoor", group.transform, new Vector3(-0.7f, 0, 0), 180f, true);
            GameObject right = Model("SM_ElevatorDoor", group.transform, new Vector3(0.7f, 0, 0), 180f, true);
            left.name = "Left"; right.name = "Right";
            AudioSource src = group.AddComponent<AudioSource>();
            src.spatialBlend = 1f; src.playOnAwake = false; src.minDistance = 2f; src.maxDistance = 25f;
            ElevatorDoors doors = group.AddComponent<ElevatorDoors>();
            doors.Configure(left.transform, right.transform, src, A["SFX_DoorSlide"]);

            // Call panel to the right of the doors, on the shaft wall
            GameObject call = Model("SM_ElevatorCallPanel", parent, new Vector3(2.15f, FloorY(floor) + 1.4f, z + 0.02f), 180f, false, LayerInteractable);
            call.name = $"CallPanel_F{floor}";
            var cc = call.AddComponent<BoxCollider>(); cc.isTrigger = true; cc.size = new Vector3(0.5f, 0.7f, 0.4f);
            Renderer lamp = null;
            foreach (Renderer r in call.GetComponentsInChildren<Renderer>()) lamp = r;
            call.AddComponent<ElevatorCallPanel>().Configure(floor, lamp);
            PointLight("CallPanelGlow", call.transform, new Vector3(0, 0.3f, -0.4f), Palette.Amber, 1.5f, 2.5f);
            return doors;
        }

        // =====================================================================================
        //  FLOOR 7 — THE REGISTRY
        // =====================================================================================
        private static void BuildFloor7(Transform f, ContentFactory.Content content, ElevatorController elevator, Transform player)
        {
            float o = ShaftHalf + WallT;
            Transform geo = Group("Geometry", f).transform;

            // Hall: x -16..16, z -18..10, floor slab with a hole for the shaft
            BoxMinMax("Floor_S", geo, new Vector3(-16, -0.4f, -18), new Vector3(16, 0, -o), M["Floor"]);
            BoxMinMax("Floor_N", geo, new Vector3(-16, -0.4f, o), new Vector3(16, 0, 10), M["Floor"]);
            BoxMinMax("Floor_W", geo, new Vector3(-16, -0.4f, -o), new Vector3(-o, 0, o), M["Floor"]);
            BoxMinMax("Floor_E", geo, new Vector3(o, -0.4f, -o), new Vector3(16, 0, o), M["Floor"]);
            BoxMinMax("Ceiling", geo, new Vector3(-16.4f, HallHeight, -18.4f), new Vector3(16.4f, HallHeight + 0.4f, 10.4f), M["ConcreteDark"]);
            BoxMinMax("Wall_W", geo, new Vector3(-16.4f, 0, -18.4f), new Vector3(-16, HallHeight, 10.4f), M["Concrete"]);
            BoxMinMax("Wall_E", geo, new Vector3(16, 0, -18.4f), new Vector3(16.4f, HallHeight, 10.4f), M["Concrete"]);
            BoxMinMax("Wall_S", geo, new Vector3(-16, 0, -18.4f), new Vector3(16, HallHeight, -18), M["Concrete"]);
            BoxMinMax("Wall_N", geo, new Vector3(-16, 0, 10), new Vector3(16, HallHeight, 10.4f), M["Concrete"]);

            // Brutalist ribs: concrete pilasters every 4 m give the walls rhythm and depth.
            for (float x = -12; x <= 12; x += 4)
            {
                BoxMinMax("Rib_S", geo, new Vector3(x - 0.3f, 0, -18), new Vector3(x + 0.3f, HallHeight, -17.5f), M["Concrete"]);
                BoxMinMax("Rib_N", geo, new Vector3(x - 0.3f, 0, 9.5f), new Vector3(x + 0.3f, HallHeight, 10), M["Concrete"]);
            }
            for (float z = -14; z <= 6; z += 4)
                BoxMinMax("Rib_E", geo, new Vector3(15.5f, 0, z - 0.3f), new Vector3(16, HallHeight, z + 0.3f), M["Concrete"]);
            // Ceiling beams
            for (float z = -14; z <= 6; z += 6)
                BoxMinMax("Beam", geo, new Vector3(-16, HallHeight - 0.6f, z - 0.25f), new Vector3(16, HallHeight, z + 0.25f), M["ConcreteDark"]);
            // Baseboard trim along walls
            BoxMinMax("Trim_E", geo, new Vector3(15.85f, 0, -18), new Vector3(16, 0.25f, 10), M["M_Dark"]);
            BoxMinMax("Trim_S", geo, new Vector3(-16, 0, -18), new Vector3(16, 0.25f, -17.85f), M["M_Dark"]);
            BoxMinMax("Trim_N", geo, new Vector3(-16, 0, 9.85f), new Vector3(16, 0.25f, 10), M["M_Dark"]);
            // Painted safety line around the elevator landing
            BoxMinMax("SafetyLine", geo, new Vector3(-3.2f, 0, -5.4f), new Vector3(3.2f, 0.01f, -5.2f), M["M_Amber"]);

            BuildCells(f, geo, content);

            // Registrar desk in front of the elevator landing (the guardian blocks the way, symbolically)
            Transform props = Group("Props", f).transform;
            Model("SM_RegistrarDesk", props, new Vector3(0, 0, -7.2f), 180f, colliderTop: DeskTop);
            Model("SM_Cabinet", props, new Vector3(-2.2f, 0, -5.9f), 180f);
            Model("SM_Cabinet", props, new Vector3(2.4f, 0, -6.0f), 180f);

            // Common area (east)
            Model("SM_Table", props, new Vector3(10f, 0, -7.5f), 90f);
            Model("SM_Chair", props, new Vector3(9.2f, 0, -8.2f), 70f);
            Model("SM_Chair", props, new Vector3(10.9f, 0, -6.6f), 250f);
            Model("SM_Chair", props, new Vector3(11.2f, 0, -9.0f), 200f);
            Model("SM_Table", props, new Vector3(10f, 0, 1.5f), 0f);
            Model("SM_Chair", props, new Vector3(9.5f, 0, 0.6f), 10f);
            // Storage clutter (north-east)
            Model("SM_Crate", props, new Vector3(13.6f, 0, 7.4f), 10f);
            Model("SM_Crate", props, new Vector3(14.6f, 0, 5.9f), -20f);
            Model("SM_Crate", props, new Vector3(13.9f, 1f, 7.2f), 35f);
            Model("SM_Crate", props, new Vector3(-13.5f, 0, 8.3f), 5f);
            for (int i = 0; i < 5; i++) Model("SM_Cabinet", props, new Vector3(-8f + i * 0.55f, 0, 9.4f), 180f);
            // Pipes along the north wall and ceiling
            for (int i = 0; i < 16; i++)
            {
                Model("SM_Pipe", props, new Vector3(-15f + i * 2f, 5.1f, 9.2f), 0f, false);
                Model("SM_Pipe", props, new Vector3(-15f + i * 2f, 5.5f, 8.7f), 0f, false);
            }
            for (int i = 0; i < 13; i++) Model("SM_Pipe", props, new Vector3(15.3f, 4.8f, -17f + i * 2f), 90f, false);

            // Sealed north door: environmental storytelling
            BoxMinMax("SealedDoor", geo, new Vector3(-1.8f, 0, 9.7f), new Vector3(1.8f, 4.2f, 10f), M["M_Rust"]);
            BoxMinMax("SealedDoorBar", geo, new Vector3(-2.2f, 1.9f, 9.55f), new Vector3(2.2f, 2.3f, 9.7f), M["M_Steel"]);
            Inspect(f, "SealedDoorNote", new Vector3(0, 1.6f, 9.3f), new Vector3(1.6f, 1.6f, 0.4f), "İncele",
                "Mühürlü Kapı",
                "Kapının üstünde kaynakla yazılmış: <b>KAT 7 — DIŞARI ÇIKIŞ: YOK</b>.\nİçeriden atılmış gibi duran, eğri kaynak dikişleri. Biri kapıyı açmak değil, kapatmak için uğraşmış.",
                null, "F7_SAW_SEALED_DOOR");

            // Rules plaque on the shaft wall, left of the elevator doors
            Transform plaque = BoxMinMax("RulesPlaque", f, new Vector3(-3.0f, 1.2f, -o - 0.08f), new Vector3(-1.8f, 2.2f, -o), M["M_Paper"]).transform;
            BoxMinMax("RulesPlaqueFrame", f, new Vector3(-3.06f, 1.14f, -o - 0.05f), new Vector3(-1.74f, 2.26f, -o), M["M_Amber"]);
            Inspect(f, "RulesPlaque_Interact", new Vector3(-2.4f, 1.7f, -o - 0.2f), new Vector3(1.2f, 1.0f, 0.3f), "Levhayı oku",
                "TESİS KURALLARI", content.rules.description, content.rules, ContentFactory.F7ReadRules);
            _ = plaque;

            // ---------------- NPCs ----------------
            Transform npcs = Group("NPCs", f).transform;
            // Mara (Denek 17): wandering prisoner
            Transform[] spots =
            {
                Group("Spot_Table", npcs, new Vector3(9.0f, 0, -5.8f)).transform,
                Group("Spot_Corner", npcs, new Vector3(12.8f, 0, -12.5f)).transform,
                Group("Spot_North", npcs, new Vector3(7.5f, 0, 4.5f)).transform,
                Group("Spot_Cells", npcs, new Vector3(-9.5f, 0, -10f)).transform,
            };
            GameObject mara = Character("NPC_Mara_17", npcs, new Vector3(9.4f, 0, -5.5f), 200f, M["M_Suit"], 0.95f, 8f);
            AddNpcBody(mara, true);
            var maraTalk = mara.AddComponent<NPCDialogue>();
            maraTalk.Configure("17", mara.transform.Find("TalkPoint"));
            maraTalk.Conversations.AddRange(content.mara);
            mara.AddComponent<PrisonerBehaviour>().Configure(spots, player);

            // The Registrar: guardian of floor 7, stands behind the desk
            GameObject registrar = Character("NPC_Registrar", npcs, new Vector3(0, 0, -6.3f), 180f, M["M_Suit_Registrar"], 1.08f, -3f);
            AddNpcBody(registrar, false);
            var regTalk = registrar.AddComponent<NPCDialogue>();
            regTalk.Configure("Kayıt Memuru", registrar.transform.Find("TalkPoint"));
            regTalk.Conversations.AddRange(content.registrar);
            // After a false statement he leaves the desk and takes the player back to the cell.
            GuardConfig memurCfg = GuardAsset("Guard_Memur", c =>
            {
                c.displayName = "Kayıt Memuru";
                c.viewDistance = 16f; c.viewAngle = 150f; c.peripheralDistance = 1.8f; c.crouchVisibility = 0.5f;
                c.secondsToDetect = 0.6f; c.suspicionDecay = 0.3f; c.investigateThreshold = 0.35f;
                c.hearing = 0.7f; c.hearingThreshold = 0.2f; c.noiseSuspicion = 0f;
                c.patrolSpeed = 1.6f; c.investigateSpeed = 2.2f; c.chaseSpeed = 3.4f; c.waitAtPoint = 2f;
                c.loseSightTime = 3f; c.searchDuration = 8f; c.searchRadius = 5f; c.captureDistance = 1.3f;
                c.alertRadius = 0f; c.torch = false; c.idleSoundInterval = 0f;
            });
            AddGuardBrain(registrar, npcs, memurCfg, new Vector3[0]);
            registrar.AddComponent<RegistrarBehaviour>();
            SpotLight("RegistrarKey", f, new Vector3(0, 4.6f, -8.6f), new Vector3(55, 0, 0), Palette.Amber, 30f, 12f, 50f);

            // ---------------- guardian challenge consequences ----------------
            var challenge = Group("GuardianChallenge", f).AddComponent<GuardianChallenge>();
            challenge.Configure(regTalk, ContentFactory.F7WrongAnswer, ContentFactory.F7Registered);
            AudioSource alarm = challenge.gameObject.AddComponent<AudioSource>();
            alarm.clip = A["SFX_Alarm"]; alarm.playOnAwake = false; alarm.spatialBlend = 0f; alarm.volume = 0.5f;
            UnityEventTools.AddVoidPersistentListener(challenge.OnWrongAnswer, alarm.Play);

            // ---------------- lighting ----------------
            Transform lights = Group("Lights", f).transform;
            var lampSpots = new[]
            {
                new Vector3(-8, 0, -13), new Vector3(0, 0, -13), new Vector3(8, 0, -13),
                new Vector3(-8, 0, -4), new Vector3(8, 0, -4),
                new Vector3(-8, 0, 5), new Vector3(0, 0, 6), new Vector3(8, 0, 5), new Vector3(13, 0, -8),
            };
            int index = 0;
            foreach (Vector3 p in lampSpots)
            {
                Model("SM_CeilingLamp", lights, new Vector3(p.x, HallHeight - 0.6f, p.z), 0f, false);
                // Downward spots: hard pools of cold light with darkness between them (the art bible).
                Light l = SpotLight("Lamp_" + index, lights, new Vector3(p.x, HallHeight - 0.8f, p.z), new Vector3(90, 0, 0), Palette.ColdLight, 75f, 18f, 120f, true); // LightBudget lets only the nearest few cast shadows
                var flicker = l.gameObject.AddComponent<FlickeringLight>();
                flicker.Configure(index == 4 ? 0.5f : 0.08f, 6f, index == 4 ? 0.6f : 0.03f);
                UnityEventTools.AddVoidPersistentListener(challenge.OnWrongAnswer, flicker.TriggerAlarmDefault);
                index++;
            }
            PointLight("LandingGlow", lights, new Vector3(0, 3.8f, -4.5f), Palette.Amber, 10f, 9f);
        }

        private static void BuildCells(Transform f, Transform geo, ContentFactory.Content content)
        {
            Transform cells = Group("Cells", f).transform;
            float front = -12f;
            // Cell block: x -16..-12, z -16..4 with 5 cells of 4 m
            BoxMinMax("CellCeiling", geo, new Vector3(-16, 3.2f, -16.2f), new Vector3(front + 0.2f, 3.4f, 4.2f), M["ConcreteDark"]);
            int[] numbers = { 38, 39, 40, 41, 42 };
            for (int i = 0; i <= 5; i++)
            {
                float z = -16f + i * 4f;
                BoxMinMax("Partition", geo, new Vector3(-16, 0, z - 0.1f), new Vector3(front, 3.2f, z + 0.1f), M["Concrete"]);
            }
            for (int i = 0; i < 5; i++)
            {
                float zc = -14f + i * 4f;
                // Front wall with a doorway in the middle
                BoxMinMax("Front_A", geo, new Vector3(front, 0, zc - 2f), new Vector3(front + 0.2f, 3.2f, zc - 0.6f), M["Concrete"]);
                BoxMinMax("Front_B", geo, new Vector3(front, 0, zc + 0.6f), new Vector3(front + 0.2f, 3.2f, zc + 2f), M["Concrete"]);
                BoxMinMax("Front_Lintel", geo, new Vector3(front, 2.4f, zc - 0.6f), new Vector3(front + 0.2f, 3.2f, zc + 0.6f), M["Concrete"]);

                int number = numbers[i];
                bool isPlayerCell = number == 41;
                // Cell door hinged at the doorway edge; only the player's door stands open.
                float yaw = isPlayerCell ? 190f : 90f; // door extends along local -X from its hinge
                GameObject door = Model("SM_CellDoor", cells, new Vector3(front + 0.1f, 0, zc - 0.6f), yaw, true);
                door.name = $"CellDoor_{number}";

                // Number plate above the doorway
                var plate = new GameObject($"CellNumber_{number}");
                plate.transform.SetParent(cells, false);
                plate.transform.position = new Vector3(front + 0.22f, 2.75f, zc);
                plate.transform.rotation = Quaternion.Euler(0, 270f, 0); // text is read from its -z side: face the hall (east)
                var tmp = plate.AddComponent<TextMeshPro>();
                tmp.font = UIFont; tmp.text = number.ToString(); tmp.fontSize = 4.5f; tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = isPlayerCell ? Palette.Amber : Palette.Canvas * 0.7f; tmp.rectTransform.sizeDelta = new Vector2(1.2f, 0.6f);

                Model("SM_Bed", cells, new Vector3(-15.45f, 0, zc + 0.4f), 0f);
                // Downward spot instead of a point light: spot shadows cost 1 shadow map, point shadows cost 6.
                Light cellLight = SpotLight($"CellLight_{number}", cells, new Vector3(-14f, 2.9f, zc), new Vector3(90, 0, 0), Palette.ColdLight, isPlayerCell ? 22f : 9f, 7f, 150f, isPlayerCell);
                cellLight.gameObject.AddComponent<FlickeringLight>().Configure(0.1f, 4f, isPlayerCell ? 0.02f : 0.1f);
            }

            // Player cell (41) details: the intake form on a small table, scratches behind the bed.
            Model("SM_Table", cells, new Vector3(-13.0f, 0, -3.1f), 90f);
            BoxMinMax("IntakeForm", cells, new Vector3(-13.25f, 0.765f, -3.35f), new Vector3(-12.85f, 0.775f, -3.0f), M["M_Paper"]);
            Inspect(f, "IntakeForm_Interact", new Vector3(-13.05f, 0.85f, -3.15f), new Vector3(0.6f, 0.3f, 0.6f), "Kâğıdı oku",
                "TESİS KABUL FORMU", content.intakeForm.description, content.intakeForm, ContentFactory.F7ReadForm);
            BoxMinMax("Scratches", cells, new Vector3(-15.99f, 0.7f, -1.2f), new Vector3(-15.97f, 1.4f, -0.2f), M["M_Dark"]);
            Inspect(f, "Scratches_Interact", new Vector3(-15.8f, 1.05f, -0.7f), new Vector3(0.4f, 0.8f, 1.1f), "Duvarı incele",
                "Duvardaki Çentikler", content.scratches.description, content.scratches, "F7_FOUND_SCRATCHES");
        }

        private static void Inspect(Transform parent, string name, Vector3 pos, Vector3 size, string prompt, string title, string body, ClueData clue, string flag)
        {
            GameObject go = Group(name, parent, pos);
            go.layer = LayerInteractable;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true; col.size = size;
            go.AddComponent<InspectableObject>().Configure(prompt, title, body, clue, flag);
        }

        // =====================================================================================
        //  FLOOR 6 — placeholder landing for milestone 1
        // =====================================================================================
        // =====================================================================================
        //  FLOOR 6 — SURVEILLANCE ("Gözetim Katı")
        //  Layout (local, +z = north, shaft at the origin):
        //    vestibule (spawn)  x -5..5,   z -9..-3.4     → doors west (archive) and east (control room)
        //    control room       x 3.4..14, z -9..3.4      → terminal, monitor wall, maintenance log
        //    corridor           x -5..14,  z 3.6..7.4     → Teo hides in the nook west of the shaft
        //    archive            x -14..-5, z -9..0        → locked until the camera loop is set
        //    courtyard          x -14..14, z -26..-9      → tower with searchlight, 4 camera posts, Gözcü
        // =====================================================================================
        private static void BuildFloor6(Transform f, ContentFactory.Content content, Transform player)
        {
            float o = ShaftHalf + WallT;
            const float RoomH = 4.5f, YardH = 8f;
            Transform geo = Group("Geometry", f).transform;
            Material wall = M["Concrete"], dark = M["ConcreteDark"], floorM = M["Floor"];

            // ---- floor slabs (hole for the shaft) ----
            BoxMinMax("Floor_S", geo, new Vector3(-14, -0.4f, -26), new Vector3(14, 0, -o), floorM);
            BoxMinMax("Floor_W", geo, new Vector3(-14, -0.4f, -o), new Vector3(-o, 0, 7.4f), floorM);
            BoxMinMax("Floor_E", geo, new Vector3(o, -0.4f, -o), new Vector3(14, 0, 7.4f), floorM);
            BoxMinMax("Floor_N", geo, new Vector3(-o, -0.4f, o), new Vector3(o, 0, 7.4f), floorM);

            // ---- outer walls ----
            BoxMinMax("Wall_N", geo, new Vector3(-14.4f, 0, 7.4f), new Vector3(14.4f, RoomH, 7.8f), wall);
            BoxMinMax("Wall_E_Rooms", geo, new Vector3(14, 0, -9), new Vector3(14.4f, RoomH, 7.4f), wall);
            BoxMinMax("Wall_W_Archive", geo, new Vector3(-14.4f, 0, -9), new Vector3(-14, RoomH, 0.2f), wall);
            BoxMinMax("Ceiling_Rooms", geo, new Vector3(-14.4f, RoomH, -9.2f), new Vector3(14.4f, RoomH + 0.4f, 7.8f), dark);

            // ---- courtyard shell ----
            BoxMinMax("Yard_S", geo, new Vector3(-14.4f, 0, -26.4f), new Vector3(14.4f, YardH, -26), wall);
            BoxMinMax("Yard_W", geo, new Vector3(-14.4f, 0, -26), new Vector3(-14, YardH, -9.4f), wall);
            BoxMinMax("Yard_E", geo, new Vector3(14, 0, -26), new Vector3(14.4f, YardH, -9.4f), wall);
            BoxMinMax("Yard_Ceiling", geo, new Vector3(-14.4f, YardH, -26.4f), new Vector3(14.4f, YardH + 0.4f, -9.2f), dark);
            // North wall of the yard = south wall of the rooms, with one opening from the vestibule.
            BoxMinMax("Yard_N_W", geo, new Vector3(-14.4f, 0, -9.4f), new Vector3(-1.6f, YardH, -9f), wall);
            BoxMinMax("Yard_N_E", geo, new Vector3(1.6f, 0, -9.4f), new Vector3(14.4f, YardH, -9f), wall);
            BoxMinMax("Yard_N_Lintel", geo, new Vector3(-1.6f, 3f, -9.4f), new Vector3(1.6f, YardH, -9f), wall);
            // Pilasters along the yard walls: rhythm, and something to read distance by in the dark.
            for (float z = -24f; z <= -11f; z += 4.3f)
            {
                BoxMinMax("Rib_W", geo, new Vector3(-14, 0, z - 0.3f), new Vector3(-13.5f, YardH, z + 0.3f), wall);
                BoxMinMax("Rib_E", geo, new Vector3(13.5f, 0, z - 0.3f), new Vector3(14, YardH, z + 0.3f), wall);
            }

            // ---- vestibule partitions ----
            BoxMinMax("Vest_W_S", geo, new Vector3(-5.2f, 0, -9), new Vector3(-5, RoomH, -7.2f), wall);
            BoxMinMax("Vest_W_N", geo, new Vector3(-5.2f, 0, -5.4f), new Vector3(-5, RoomH, 7.4f), wall); // continues as the corridor's west end
            BoxMinMax("Vest_W_Lintel", geo, new Vector3(-5.2f, 2.8f, -7.2f), new Vector3(-5, RoomH, -5.4f), wall);
            BoxMinMax("Vest_E_S", geo, new Vector3(5, 0, -9), new Vector3(5.2f, RoomH, -7.2f), wall);
            BoxMinMax("Vest_E_N", geo, new Vector3(5, 0, -5.4f), new Vector3(5.2f, RoomH, -3.4f), wall);
            BoxMinMax("Vest_E_Lintel", geo, new Vector3(5, 2.8f, -7.2f), new Vector3(5.2f, RoomH, -5.4f), wall);
            BoxMinMax("Vest_N_W", geo, new Vector3(-5, 0, -3.6f), new Vector3(-o, RoomH, -3.4f), wall);
            BoxMinMax("Vest_N_E", geo, new Vector3(o, 0, -3.6f), new Vector3(5, RoomH, -3.4f), wall);
            // Archive north wall, control room / corridor wall
            BoxMinMax("Archive_N", geo, new Vector3(-14, 0, 0), new Vector3(-5.2f, RoomH, 0.2f), wall);
            BoxMinMax("Ctrl_N_W", geo, new Vector3(o, 0, 3.4f), new Vector3(9f, RoomH, 3.6f), wall);
            BoxMinMax("Ctrl_N_E", geo, new Vector3(10.6f, 0, 3.4f), new Vector3(14, RoomH, 3.6f), wall);
            BoxMinMax("Ctrl_N_Lintel", geo, new Vector3(9f, 2.8f, 3.4f), new Vector3(10.6f, RoomH, 3.6f), wall);
            BoxMinMax("SafetyLine", geo, new Vector3(-3.2f, 0, -5.4f), new Vector3(3.2f, 0.01f, -5.2f), M["M_Amber"]);

            Transform props = Group("Props", f).transform;
            Transform lights = Group("Lights", f).transform;

            // ---------------- signs ----------------
            WorldText(f, "Sign_Floor", "KAT 6 — GÖZETİM", new Vector3(0, 3.6f, -8.95f), 180f, 5f, new Color(0.55f, 0.7f, 1f));
            WorldText(f, "Sign_Ctrl", "KONTROL", new Vector3(4.95f, 3.2f, -6.3f), 90f, 3f, Palette.Canvas * 0.8f);
            WorldText(f, "Sign_Archive", "ARŞİV", new Vector3(-4.95f, 3.2f, -6.3f), -90f, 3f, Palette.Canvas * 0.8f);
            WorldText(f, "Sign_Quiet", "SESSİZ OL", new Vector3(0, 4.2f, -9.45f), 0f, 4f, new Color(0.8f, 0.25f, 0.2f));

            // ---------------- control room ----------------
            // Monitor wall: a grid of blue screens on the east wall (emissive, no extra lights needed).
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 5; col++)
                {
                    float z = -7.6f + col * 2.0f, y = 1.2f + row * 0.95f;
                    BoxMinMax("MonitorFrame", props, new Vector3(13.75f, y - 0.42f, z - 0.9f), new Vector3(14f, y + 0.42f, z + 0.9f), M["M_Dark"]);
                    BoxMinMax("Monitor", props, new Vector3(13.72f, y - 0.36f, z - 0.82f), new Vector3(13.75f, y + 0.36f, z + 0.82f),
                        (row + col) % 4 == 1 ? M["M_MonitorDim"] : M["M_Monitor"]);
                }
            Model("SM_Table", props, new Vector3(12.2f, 0, -3.6f), 90f);
            Model("SM_Chair", props, new Vector3(11.2f, 0, -3.4f), 270f);
            Model("SM_Table", props, new Vector3(7.6f, 0, 1.6f), 0f);
            Model("SM_Cabinet", props, new Vector3(4.2f, 0, 2.6f), 90f);
            Model("SM_Cabinet", props, new Vector3(4.2f, 0, 1.9f), 90f);
            Model("SM_Crate", props, new Vector3(6.2f, 0, -8.2f), 15f);

            // Terminal: a console box on the desk with a green screen
            BoxMinMax("TerminalBody", props, new Vector3(12.0f, 0.76f, -4.1f), new Vector3(12.6f, 1.1f, -3.1f), M["M_Dark"]);
            BoxMinMax("TerminalScreen", props, new Vector3(12.05f, 1.1f, -4.0f), new Vector3(12.15f, 1.55f, -3.2f), M["M_TermScreen"]);
            GameObject term = Group("CameraLoopTerminal", f, new Vector3(12.0f, 1.2f, -3.6f));
            term.layer = LayerInteractable;
            var termCol = term.AddComponent<BoxCollider>(); termCol.isTrigger = true; termCol.size = new Vector3(0.9f, 0.9f, 1.2f);
            var terminal = term.AddComponent<CameraLoopTerminal>();
            var entries = new List<CameraLoopTerminal.CameraEntry>();
            foreach (var cam in ContentFactory.F6Cameras)
                entries.Add(new CameraLoopTerminal.CameraEntry
                {
                    id = cam.id, code = cam.code, required = cam.required,
                    rejectReason = cam.required ? "" : "SİNYAL YOK. Bu kamera kayıt dışı; döngü kurulamaz.",
                });
            AudioSource alarm = term.AddComponent<AudioSource>();
            alarm.clip = A["SFX_Alarm"]; alarm.playOnAwake = false; alarm.spatialBlend = 0.3f; alarm.volume = 0.6f;
            terminal.Configure(entries, ContentFactory.F6LoopSet, alarm);
            PointLight("TerminalGlow", lights, new Vector3(11.6f, 1.6f, -3.6f), new Color(0.4f, 1f, 0.6f), 2f, 3f);

            Inspect(f, "MaintenanceLog", new Vector3(7.6f, 0.85f, 1.6f), new Vector3(1.0f, 0.4f, 0.7f), "Defteri oku",
                "BAKIM DEFTERİ", content.maintenanceLog.description, content.maintenanceLog, "F6_READ_LOG");
            BoxMinMax("LogBook", props, new Vector3(7.35f, 0.765f, 1.4f), new Vector3(7.85f, 0.79f, 1.8f), M["M_Paper"]);

            SpotLight("Ctrl_Lamp", lights, new Vector3(11f, RoomH - 0.3f, -4f), new Vector3(90, 0, 0), new Color(0.6f, 0.7f, 1f), 30f, 10f, 110f, true);
            SpotLight("Ctrl_Lamp2", lights, new Vector3(7.5f, RoomH - 0.3f, 1f), new Vector3(90, 0, 0), Palette.ColdLight, 16f, 8f, 110f, false);
            PointLight("MonitorWash", lights, new Vector3(12.6f, 2.2f, -3.6f), new Color(0.35f, 0.5f, 1f), 5f, 8f);

            // ---------------- maintenance corridor + Teo's nook ----------------
            for (int i = 0; i < 9; i++) Model("SM_Pipe", props, new Vector3(-4f + i * 2f, 3.9f, 7.1f), 0f, false);
            Model("SM_Crate", props, new Vector3(12.8f, 0, 6.4f), 10f);
            Model("SM_Crate", props, new Vector3(-4.3f, 0, 6.6f), -15f);
            Model("SM_Bed", props, new Vector3(-4.6f, 0, -1.6f), 0f); // Teo sleeps behind the shaft
            SpotLight("Corridor_Lamp1", lights, new Vector3(9.8f, RoomH - 0.3f, 5.5f), new Vector3(90, 0, 0), Palette.ColdLight, 14f, 8f, 120f, false);
            SpotLight("Corridor_Lamp2", lights, new Vector3(2f, RoomH - 0.3f, 5.5f), new Vector3(90, 0, 0), Palette.ColdLight, 10f, 8f, 120f, false)
                .gameObject.AddComponent<FlickeringLight>().Configure(0.3f, 5f, 0.2f);
            PointLight("Nook_Candle", lights, new Vector3(-4.2f, 0.9f, 1.6f), Palette.Amber, 6f, 5.5f);

            Transform npcs = Group("NPCs", f).transform;
            GameObject teo = Character("NPC_Teo_29", npcs, new Vector3(-4.2f, 0, 2.4f), 10f, M["M_Suit_Teo"], 0.98f, 16f);
            AddNpcBody(teo, false);
            var teoTalk = teo.AddComponent<NPCDialogue>();
            teoTalk.Configure("Teo (29)", teo.transform.Find("TalkPoint"));
            teoTalk.Conversations.AddRange(content.teo);

            // ---------------- archive ----------------
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 6; i++)
                    Model("SM_Cabinet", props, new Vector3(-13.3f + i * 0.6f, 0, -7.8f + row * 2.8f), 0f);
            Model("SM_Table", props, new Vector3(-8f, 0, -1.6f), 0f);
            BoxMinMax("ArchiveMonitor", props, new Vector3(-8.5f, 0.76f, -1.4f), new Vector3(-7.5f, 1.5f, -1.3f), M["M_Dark"]);
            BoxMinMax("ArchiveScreen", props, new Vector3(-8.42f, 0.82f, -1.43f), new Vector3(-7.58f, 1.44f, -1.4f), M["M_Monitor"]);
            Inspect(f, "Tape39", new Vector3(-8f, 1.1f, -1.7f), new Vector3(1.2f, 0.8f, 0.6f), "Kaydı izle",
                "ARŞİV — İNİŞ 39", content.tape39.description, content.tape39, ContentFactory.F6SawTapes);
            // On top of the last cabinet row (1.3 m high), so it can be seen and reached from both aisles.
            BoxMinMax("TapeBox", props, new Vector3(-12.4f, 1.31f, -2.35f), new Vector3(-12.0f, 1.41f, -2.05f), M["M_Rust"]);
            Inspect(f, "Tape40", new Vector3(-12.2f, 1.5f, -2.2f), new Vector3(0.8f, 0.5f, 0.8f), "Kaseti incele",
                "ARŞİV — İNİŞ 40", content.tape40.description, content.tape40, "F6_SAW_TAPE40");
            SpotLight("Archive_Lamp", lights, new Vector3(-9.5f, RoomH - 0.3f, -3.5f), new Vector3(90, 0, 0), Palette.ColdLight, 18f, 9f, 120f, false)
                .gameObject.AddComponent<FlickeringLight>().Configure(0.15f, 4f, 0.08f);
            PointLight("ArchiveScreenGlow", lights, new Vector3(-8f, 1.3f, -2.2f), new Color(0.35f, 0.5f, 1f), 3f, 4f);

            // Archive door: heavy steel panel in the vestibule's west doorway, red lamp until the loop is set.
            GameObject doorRoot = Group("ArchiveDoor", f, new Vector3(-5.1f, 0, -6.3f));
            GameObject panel = Box("Panel", doorRoot.transform, new Vector3(0, 1.4f, 0), new Vector3(0.14f, 2.8f, 1.85f), M["M_Steel"], false);
            GameObject lamp = Box("Lamp", doorRoot.transform, new Vector3(0.12f, 3.05f, 0), new Vector3(0.06f, 0.14f, 0.3f), M["M_LampRed"], false);
            AudioSource doorAudio = doorRoot.AddComponent<AudioSource>();
            doorAudio.spatialBlend = 1f; doorAudio.playOnAwake = false; doorAudio.minDistance = 2f; doorAudio.maxDistance = 20f;
            var door = doorRoot.AddComponent<SlidingDoor>();
            door.Configure(panel.transform, new Vector3(0, 0, 1.9f), doorAudio, A["SFX_DoorSlide"], lamp.GetComponent<Renderer>(), M["M_LampGreen"]);

            // ---------------- courtyard ----------------
            // Tower: concrete core, a steel cab on top, a rotating searchlight.
            BoxMinMax("Tower", geo, new Vector3(-1.5f, 0, -19f), new Vector3(1.5f, 6.2f, -16f), wall);
            BoxMinMax("TowerCab", geo, new Vector3(-1.9f, 6.2f, -19.4f), new Vector3(1.9f, 7.2f, -15.6f), M["M_Steel"]);
            BoxMinMax("TowerSlit", props, new Vector3(-1.92f, 6.5f, -18.8f), new Vector3(1.92f, 6.8f, -16.2f), M["M_Monitor"]);
            GameObject pivot = Group("SearchlightPivot", f, new Vector3(0, 7.6f, -17.5f));
            Light search = SpotLight("Searchlight", pivot.transform, new Vector3(0, 0, 0.6f), new Vector3(38, 0, 0), new Color(0.85f, 0.9f, 1f), 160f, 22f, 28f, true);
            var rot = pivot.AddComponent<Rotator>();
            rot.Configure(new Vector3(0, 22f, 0), search);

            // Low concrete barriers: something to weave between, and the guard's route goes around them.
            BoxMinMax("Barrier_1", geo, new Vector3(-9f, 0, -15.5f), new Vector3(-6.5f, 1.0f, -15f), wall);
            BoxMinMax("Barrier_2", geo, new Vector3(6.5f, 0, -20.5f), new Vector3(9f, 1.0f, -20f), wall);
            Model("SM_Crate", props, new Vector3(-10.5f, 0, -19.5f), 20f);
            Model("SM_Crate", props, new Vector3(10.8f, 0, -13.2f), -10f);
            Model("SM_Crate", props, new Vector3(4.5f, 0, -24.8f), 40f);

            // Camera posts with the loop codes. LED + red glow make them findable in the dark.
            Vector3[] postPos = { new Vector3(-12.6f, 0, -11f), new Vector3(-12.6f, 0, -24.6f), new Vector3(12.6f, 0, -24.6f), new Vector3(0f, 0, -25.4f) };
            float[] postYaw = { 120f, 45f, -45f, 0f };
            for (int i = 0; i < ContentFactory.F6Cameras.Length; i++)
            {
                var cam = ContentFactory.F6Cameras[i];
                Transform post = Group("CameraPost_" + cam.id, f, postPos[i]).transform;
                post.localRotation = Quaternion.Euler(0, postYaw[i], 0);
                Box("Pole", post, new Vector3(0, 1.75f, 0), new Vector3(0.18f, 3.5f, 0.18f), M["M_Steel"]);
                Box("Head", post, new Vector3(0, 3.55f, 0.25f), new Vector3(0.35f, 0.3f, 0.6f), M["M_Dark"], false);
                Box("LED", post, new Vector3(0.1f, 3.62f, 0.56f), new Vector3(0.06f, 0.06f, 0.02f), M["M_CamLED"], false);
                Box("Plate", post, new Vector3(0, 1.45f, 0.1f), new Vector3(0.5f, 0.35f, 0.03f), M["M_Paper"], false);
                var label = new GameObject("PlateText");
                label.transform.SetParent(post, false);
                label.transform.localPosition = new Vector3(0, 1.45f, 0.125f);
                label.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                var tmp = label.AddComponent<TextMeshPro>();
                tmp.font = UIFont; tmp.text = cam.id; tmp.fontSize = 1.6f; tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Palette.Ink; tmp.rectTransform.sizeDelta = new Vector2(0.5f, 0.3f);
                PointLight("CamGlow_" + cam.id, lights, postPos[i] + new Vector3(0, 3.2f, 0), new Color(1f, 0.2f, 0.15f), 2.5f, 3.5f);
                Inspect(post, "Plate_Interact", new Vector3(0, 1.45f, 0.3f), new Vector3(0.9f, 0.8f, 0.6f), "Plakayı oku",
                    $"KAMERA {cam.id}", $"DÖNGÜ KODU\n<size=150%><b>{cam.code}</b></size>\n\n<size=80%>Konum: {cam.where}</size>",
                    content.cameraCodes[i], "F6_READ_" + cam.id);
            }

            var yardLamps = new[] { new Vector3(-8f, 0, -12f), new Vector3(8f, 0, -23f), new Vector3(8f, 0, -12f), new Vector3(-8f, 0, -23f) };
            var yardFlickers = new List<FlickeringLight>();
            for (int i = 0; i < yardLamps.Length; i++)
            {
                Light l = SpotLight("Yard_Lamp_" + i, lights, yardLamps[i] + Vector3.up * (YardH - 0.4f), new Vector3(90, 0, 0), new Color(0.55f, 0.65f, 1f), 65f, 13f, 110f, i < 2);
                var fl = l.gameObject.AddComponent<FlickeringLight>(); fl.Configure(0.08f, 5f, 0.03f);
                yardFlickers.Add(fl);
            }
            SpotLight("Vest_Lamp", lights, new Vector3(0, RoomH - 0.3f, -6.5f), new Vector3(90, 0, 0), Palette.ColdLight, 30f, 9f, 120f, true);

            // ---------------- the guardian: Gözcü (blind, hunts by ear) ----------------
            GuardConfig gozcu = GuardAsset("Guard_Gozcu", c =>
            {
                c.displayName = "Gözcü";
                c.viewDistance = 0f; c.peripheralDistance = 1.6f;
                c.hearing = 1.8f; c.hearingThreshold = 0.1f; c.noiseSuspicion = 0.55f; c.suspicionDecay = 0.12f;
                c.patrolSpeed = 1.1f; c.investigateSpeed = 1.9f; c.chaseSpeed = 3.8f; c.waitAtPoint = 3f;
                c.loseSightTime = 4f; c.searchDuration = 14f; c.searchRadius = 5f; c.captureDistance = 1.2f;
                c.alertRadius = 0f; c.torch = false; c.idleSoundInterval = 2.6f;
            });
            GuardAI gozcuAI = Guard("Gozcu", f, new Vector3(-6f, 0, -12.5f), 90f, gozcu,
                new[] { new Vector3(-6f, 0, -12.5f), new Vector3(6f, 0, -12.5f), new Vector3(7.5f, 0, -22.8f), new Vector3(-7.5f, 0, -22.8f) },
                M["M_Suit_Gozcu"]);
            gozcuAI.transform.localScale = Vector3.one * 1.08f;
            gozcuAI.SetIdleSound(A["SFX_GozcuClick"]);

            // ---------------- story reactions ----------------
            var onLoop = Group("OnLoopSet", f).AddComponent<FlagReaction>();
            onLoop.Configure(ContentFactory.F6LoopSet);
            UnityEventTools.AddVoidPersistentListener(onLoop.OnSet, door.Open);
            UnityEventTools.AddVoidPersistentListener(onLoop.OnSet, rot.StopGreen);
            foreach (FlickeringLight fl in yardFlickers) UnityEventTools.AddVoidPersistentListener(terminal.OnAlarm, fl.TriggerAlarmDefault);
            _ = player;
        }

        // =====================================================================================
        //  FLOOR 5 — THE GARDEN ("Bahçe": infirmary + greenhouse)
        //  Layout (local, +z = north, shaft at the origin):
        //    reception (spawn)   x -5..5,    z -9..-3.4   → doors west (exam wing), east (drug lab), south (greenhouse)
        //    exam corridor       x -9..-5.2, z -9..3.2    → exam rooms 1/2 to the west, hydraulic door north
        //    record room         x -14..-5.2, z 3.4..7.4  → sealed until the irrigation pressure is right
        //    drug lab            x 5.2..14,  z -9..3.4    → calendar (today), SK-7 dose ledger
        //    greenhouse          x -14..14,  z -26..-9.4  → 4 plant beds with labels, Selin, valve manifold (SE)
        // =====================================================================================
        private static void BuildFloor5(Transform f, ContentFactory.Content content)
        {
            float o = ShaftHalf + WallT;
            const float RoomH = 4.5f, GH = 7f;
            Transform geo = Group("Geometry", f).transform;
            Transform props = Group("Props", f).transform;
            Transform lights = Group("Lights", f).transform;
            Material wall = M["M_ClinicWall"], tile = M["M_Tile"], dark = M["ConcreteDark"];
            Color growGreen = new Color(0.55f, 1f, 0.6f), clinicWhite = new Color(0.9f, 0.96f, 1f);

            // ---- floor slabs ----
            BoxMinMax("Floor_Reception", geo, new Vector3(-5.2f, -0.4f, -9.4f), new Vector3(5.2f, 0, -o), tile);
            BoxMinMax("Floor_West", geo, new Vector3(-14, -0.4f, -9.4f), new Vector3(-5.2f, 0, 7.4f), tile);
            BoxMinMax("Floor_East", geo, new Vector3(5.2f, -0.4f, -9.4f), new Vector3(14, 0, 3.4f), tile);
            BoxMinMax("Floor_Greenhouse", geo, new Vector3(-14, -0.4f, -26), new Vector3(14, 0, -9.4f), M["M_Soil"]);
            BoxMinMax("Path_Main", geo, new Vector3(-1.4f, 0, -26), new Vector3(1.4f, 0.02f, -9.4f), tile);
            BoxMinMax("Path_Cross", geo, new Vector3(-14, 0, -18.4f), new Vector3(14, 0.02f, -16.6f), tile);

            // ---- outer walls & ceilings (rooms) ----
            BoxMinMax("Wall_W", geo, new Vector3(-14.4f, 0, -9.4f), new Vector3(-14, RoomH, 7.8f), wall);
            BoxMinMax("Wall_N_Records", geo, new Vector3(-14.4f, 0, 7.4f), new Vector3(-5, RoomH, 7.8f), wall);
            BoxMinMax("Wall_E_Records", geo, new Vector3(-5.2f, 0, 3.4f), new Vector3(-5f, RoomH, 7.4f), wall);
            BoxMinMax("Wall_E", geo, new Vector3(14, 0, -9.4f), new Vector3(14.4f, RoomH, 3.8f), wall);
            BoxMinMax("Wall_N_Lab", geo, new Vector3(5f, 0, 3.4f), new Vector3(14.4f, RoomH, 3.8f), wall);
            BoxMinMax("Wall_N_Core", geo, new Vector3(-5f, 0, 3.4f), new Vector3(5f, RoomH, 3.6f), wall);
            BoxMinMax("Ceiling_West", geo, new Vector3(-14.4f, RoomH, -9.4f), new Vector3(-5f, RoomH + 0.4f, 7.8f), dark);
            BoxMinMax("Ceiling_Reception", geo, new Vector3(-5f, RoomH, -9.4f), new Vector3(5f, RoomH + 0.4f, -o), dark);
            BoxMinMax("Ceiling_East", geo, new Vector3(5f, RoomH, -9.4f), new Vector3(14.4f, RoomH + 0.4f, 3.8f), dark);

            // ---- reception partitions (doors west / east, opening south) ----
            BoxMinMax("Rec_W_S", geo, new Vector3(-5.2f, 0, -9.4f), new Vector3(-5, RoomH, -7.2f), wall);
            BoxMinMax("Rec_W_N", geo, new Vector3(-5.2f, 0, -5.4f), new Vector3(-5, RoomH, 3.4f), wall);
            BoxMinMax("Rec_W_Lintel", geo, new Vector3(-5.2f, 2.8f, -7.2f), new Vector3(-5, RoomH, -5.4f), wall);
            BoxMinMax("Rec_E_S", geo, new Vector3(5, 0, -9.4f), new Vector3(5.2f, RoomH, -7.2f), wall);
            BoxMinMax("Rec_E_N", geo, new Vector3(5, 0, -5.4f), new Vector3(5.2f, RoomH, 3.4f), wall);
            BoxMinMax("Rec_E_Lintel", geo, new Vector3(5, 2.8f, -7.2f), new Vector3(5.2f, RoomH, -5.4f), wall);
            BoxMinMax("Rec_N_W", geo, new Vector3(-5, 0, -3.6f), new Vector3(-o, RoomH, -3.4f), wall);
            BoxMinMax("Rec_N_E", geo, new Vector3(o, 0, -3.6f), new Vector3(5, RoomH, -3.4f), wall);
            BoxMinMax("SafetyLine", geo, new Vector3(-3.2f, 0, -5.4f), new Vector3(3.2f, 0.01f, -5.2f), M["M_Amber"]);
            Model("SM_RegistrarDesk", props, new Vector3(3.4f, 0, -7.8f), 180f, colliderTop: DeskTop);   // empty nurse's station
            Model("SM_Chair", props, new Vector3(-3.6f, 0, -8.4f), 20f);
            Model("SM_Chair", props, new Vector3(-2.8f, 0, -8.5f), 0f);

            // ---- greenhouse shell: tall walls, steel roof grid with grow lamps, frosted glass bands ----
            BoxMinMax("GH_N_W", geo, new Vector3(-14.4f, 0, -9.8f), new Vector3(-2f, GH, -9.4f), wall);
            BoxMinMax("GH_N_E", geo, new Vector3(2f, 0, -9.8f), new Vector3(14.4f, GH, -9.4f), wall);
            BoxMinMax("GH_N_Lintel", geo, new Vector3(-2f, 3.2f, -9.8f), new Vector3(2f, GH, -9.4f), wall);
            BoxMinMax("GH_S", geo, new Vector3(-14.4f, 0, -26.4f), new Vector3(14.4f, GH, -26), wall);
            BoxMinMax("GH_W", geo, new Vector3(-14.4f, 0, -26), new Vector3(-14, GH, -9.8f), wall);
            BoxMinMax("GH_E", geo, new Vector3(14, 0, -26), new Vector3(14.4f, GH, -9.8f), wall);
            BoxMinMax("GH_Roof", geo, new Vector3(-14.4f, GH + 0.3f, -26.4f), new Vector3(14.4f, GH + 0.6f, -9.4f), dark);
            for (float x = -12f; x <= 12f; x += 4f)
                BoxMinMax("RoofBeam", geo, new Vector3(x - 0.12f, GH - 0.2f, -26f), new Vector3(x + 0.12f, GH + 0.3f, -9.8f), M["M_Steel"]);
            for (float z = -24f; z <= -11f; z += 4f)
            {
                BoxMinMax("RoofCross", geo, new Vector3(-14f, GH - 0.1f, z - 0.08f), new Vector3(14f, GH + 0.3f, z + 0.08f), M["M_Steel"]);
                BoxMinMax("GrowLamp", props, new Vector3(-11f, GH - 0.6f, z + 1.6f), new Vector3(11f, GH - 0.5f, z + 1.8f), M["M_GrowLamp"], false);
            }
            for (float z = -24.5f; z <= -11f; z += 3f)
            {
                BoxMinMax("Glass_W", props, new Vector3(-13.98f, 1.6f, z - 1.2f), new Vector3(-13.94f, GH - 0.6f, z + 1.2f), M["M_GlassPanel"], false);
                BoxMinMax("Glass_E", props, new Vector3(13.94f, 1.6f, z - 1.2f), new Vector3(13.98f, GH - 0.6f, z + 1.2f), M["M_GlassPanel"], false);
            }

            // ---- signs ----
            WorldText(f, "Sign_Floor", "KAT 5 — BAHÇE", new Vector3(0, 3.6f, -9.35f), 180f, 5f, new Color(0.6f, 1f, 0.65f));
            WorldText(f, "Sign_Exam", "MUAYENE", new Vector3(-4.95f, 3.2f, -6.3f), -90f, 3f, Palette.Canvas * 0.8f);
            WorldText(f, "Sign_Lab", "LABORATUVAR", new Vector3(4.95f, 3.2f, -6.3f), 90f, 2.6f, Palette.Canvas * 0.8f);
            WorldText(f, "Sign_Records", "KAYIT ODASI — MÜHÜRLÜ", new Vector3(-7.1f, 3.4f, 3.15f), 0f, 2.2f, new Color(0.9f, 0.35f, 0.3f));
            WorldText(f, "Sign_Pump", "SULAMA", new Vector3(13.9f, 4.2f, -23f), 90f, 2.6f, new Color(0.6f, 1f, 0.65f));

            // ---------------- plant beds (each label = one irrigation line) ----------------
            Vector3[] bedPos = { new Vector3(-6.8f, 0, -13.2f), new Vector3(6.8f, 0, -13.2f), new Vector3(-6.8f, 0, -21.8f), new Vector3(6.8f, 0, -21.8f) };
            for (int i = 0; i < ContentFactory.F5Lines.Length; i++)
            {
                var line = ContentFactory.F5Lines[i];
                Transform bed = Group("Bed_" + line.valve, f, bedPos[i]).transform;
                Box("Planter", bed, new Vector3(0, 0.35f, 0), new Vector3(7f, 0.7f, 2.6f), M["M_ClinicWall"]);
                Box("Soil", bed, new Vector3(0, 0.71f, 0), new Vector3(6.7f, 0.04f, 2.3f), M["M_Soil"]);
                var rnd = new System.Random(31 + i);
                for (int p = 0; p < 7; p++)
                {
                    float px = -2.9f + p * 0.97f, pz = (float)(rnd.NextDouble() - 0.5) * 1.2f;
                    PlantShape(bed, new Vector3(px, 0.72f, pz), i, rnd);
                }
                // Label stake at the bed's end nearest the main path, card facing north (toward the entrance).
                float side = bedPos[i].x < 0 ? 1f : -1f;
                Transform stake = Group("LabelStake", bed, new Vector3(3.65f * side, 0, 1.45f)).transform;
                Box("Stake", stake, new Vector3(0, 0.45f, 0), new Vector3(0.04f, 0.9f, 0.04f), M["M_Steel"], false);
                Box("Card", stake, new Vector3(0, 0.95f, 0.03f), new Vector3(0.42f, 0.26f, 0.02f), M["M_Paper"], false);
                var label = new GameObject("CardText");
                label.transform.SetParent(stake, false);
                label.transform.localPosition = new Vector3(0, 0.95f, 0.045f);
                label.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                var tmp = label.AddComponent<TextMeshPro>();
                tmp.font = UIFont; tmp.text = $"<b>{line.valve}</b>\n<size=60%>{line.plant}</size>"; tmp.fontSize = 1.1f;
                tmp.alignment = TextAlignmentOptions.Center; tmp.color = Palette.Ink; tmp.rectTransform.sizeDelta = new Vector2(0.4f, 0.25f);
                Inspect(stake, "Label_Interact", new Vector3(0, 0.95f, 0.25f), new Vector3(0.8f, 0.8f, 0.6f), "Etiketi oku",
                    $"{line.plant.ToUpper()} — HAT {line.valve}", content.plantLabels[i].description, content.plantLabels[i], "F5_READ_LABEL_" + line.valve);
            }
            // Hanging vines and a potting table near the centre (Selin's spot).
            var vr = new System.Random(77);
            for (int v = 0; v < 26; v++)
            {
                float x = (float)(vr.NextDouble() * 26 - 13), z = (float)(vr.NextDouble() * -15 - 10.5), len = 1.2f + (float)vr.NextDouble() * 2.2f;
                Box("Vine", props, new Vector3(x, GH - 0.5f - len * 0.5f, z), new Vector3(0.08f, len, 0.08f), v % 3 == 0 ? M["M_LeafDark"] : M["M_Leaf"], false)
                    .GetComponent<Collider>().enabled = false;
            }
            Model("SM_Table", props, new Vector3(-2.6f, 0, -15.0f), 90f);
            for (int p = 0; p < 4; p++) PlantShape(props, new Vector3(-2.6f, 0.77f, -15.9f + p * 0.6f), p % 4, new System.Random(p));

            // ---------------- valve manifold (SE corner, on the east wall, facing west) ----------------
            Transform man = Group("ValveManifold", f, new Vector3(13.6f, 0, -23f)).transform;
            Box("Backplate", man, new Vector3(0.25f, 1.8f, 0), new Vector3(0.1f, 3.2f, 5.2f), M["M_Dark"]);
            Box("MainPipe", man, new Vector3(0.05f, 1.25f, 0), new Vector3(0.24f, 0.24f, 5f), M["M_Brass"]);
            Box("Riser", man, new Vector3(0.05f, 2.6f, -2.3f), new Vector3(0.2f, 2.8f, 0.2f), M["M_Brass"]);
            var valves = new Valve[ContentFactory.F5Lines.Length];
            for (int i = 0; i < valves.Length; i++)
            {
                float z = 1.8f - i * 1.2f;
                Transform vroot = Group("Valve_" + ContentFactory.F5Lines[i].valve, man, new Vector3(-0.15f, 1.25f, z)).transform;
                Box("Stem", vroot, new Vector3(0.05f, 0, 0), new Vector3(0.2f, 0.12f, 0.12f), M["M_Steel"], false);
                Transform wheelPivot = Group("WheelPivot", vroot, new Vector3(-0.08f, 0, 0)).transform;
                wheelPivot.localRotation = Quaternion.Euler(0, 90f, 0); // local z now points along -x: the wheel faces the player
                Transform wheel = Group("Wheel", wheelPivot).transform;
                Box("SpokeH", wheel, Vector3.zero, new Vector3(0.5f, 0.05f, 0.04f), M["M_LampRed"], false);
                Box("SpokeV", wheel, Vector3.zero, new Vector3(0.05f, 0.5f, 0.04f), M["M_LampRed"], false);
                Box("Rim", wheel, new Vector3(0, 0.24f, 0), new Vector3(0.5f, 0.04f, 0.05f), M["M_Steel"], false);
                Box("Rim", wheel, new Vector3(0, -0.24f, 0), new Vector3(0.5f, 0.04f, 0.05f), M["M_Steel"], false);
                Box("Rim", wheel, new Vector3(0.24f, 0, 0), new Vector3(0.04f, 0.5f, 0.05f), M["M_Steel"], false);
                Box("Rim", wheel, new Vector3(-0.24f, 0, 0), new Vector3(0.04f, 0.5f, 0.05f), M["M_Steel"], false);
                foreach (Collider c in vroot.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                WorldText(man, "ValveLetter_" + ContentFactory.F5Lines[i].valve, ContentFactory.F5Lines[i].valve, new Vector3(-0.17f, 1.75f, z), 90f, 3f, Palette.Paper);
                vroot.gameObject.layer = LayerInteractable;
                var col = vroot.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(0.6f, 0.8f, 0.8f);
                valves[i] = vroot.gameObject.AddComponent<Valve>();
                valves[i].Configure(null, i, ContentFactory.F5Lines[i].valve, wheel);
                GameObject valveLamp = Box("Indicator", vroot, new Vector3(-0.02f, 0.5f, 0.32f), new Vector3(0.1f, 0.14f, 0.14f), M["M_IndRed"], false);
                Object.DestroyImmediate(valveLamp.GetComponent<Collider>());
                valves[i].SetIndicator(valveLamp.GetComponent<Renderer>(), M["M_IndGreen"], M["M_IndRed"]);
            }
            // Gauge: dial face, a needle, and a readout under it.
            Transform gauge = Group("Gauge", man, new Vector3(-0.12f, 2.6f, -0.6f)).transform;
            gauge.localRotation = Quaternion.Euler(0, 90f, 0);
            Box("Dial", gauge, Vector3.zero, new Vector3(0.75f, 0.75f, 0.04f), M["M_Paper"], false);
            Box("Bezel", gauge, new Vector3(0, 0, 0.02f), new Vector3(0.82f, 0.82f, 0.02f), M["M_Brass"], false);
            Box("RedZone", gauge, new Vector3(0.26f, 0.12f, -0.025f), new Vector3(0.14f, 0.06f, 0.005f), M["M_LampRed"], false);
            Transform needlePivot = Group("NeedlePivot", gauge, new Vector3(0, 0, -0.03f)).transform;
            Box("Needle", needlePivot, new Vector3(0, 0.15f, 0), new Vector3(0.025f, 0.3f, 0.01f), M["M_Dark"], false);
            foreach (Collider c in gauge.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var readoutGo = new GameObject("Readout");
            readoutGo.transform.SetParent(gauge, false);
            readoutGo.transform.localPosition = new Vector3(0, -0.55f, -0.03f);
            var readout = readoutGo.AddComponent<TextMeshPro>();
            readout.font = UIFont; readout.fontSize = 2.4f; readout.alignment = TextAlignmentOptions.Center; readout.color = Palette.Paper;
            readout.rectTransform.sizeDelta = new Vector2(1.4f, 0.4f); readout.text = "0 bar";
            Box("PlateMetal", man, new Vector3(-0.13f, 2.6f, 1.3f), new Vector3(0.02f, 0.4f, 0.7f), M["M_Brass"], false);
            Inspect(man, "PumpPlate", new Vector3(-0.3f, 2.6f, 1.3f), new Vector3(0.5f, 0.6f, 0.9f), "Plakayı oku",
                "POMPA TALİMATI", content.pumpPlate.description, content.pumpPlate, "F5_READ_PUMP");
            // Pump lever
            Transform leverRoot = Group("PumpLever", man, new Vector3(-0.2f, 1.0f, -2.3f)).transform;
            Box("Base", leverRoot, Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), M["M_Dark"], false);
            Transform handle = Group("Handle", leverRoot, new Vector3(0, 0.1f, 0)).transform;
            Box("Arm", handle, new Vector3(0, 0.4f, 0), new Vector3(0.06f, 0.8f, 0.06f), M["M_Steel"], false);
            Box("Grip", handle, new Vector3(0, 0.82f, 0), new Vector3(0.12f, 0.12f, 0.12f), M["M_LampRed"], false);
            foreach (Collider c in leverRoot.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            leverRoot.gameObject.layer = LayerInteractable;
            var lcol = leverRoot.gameObject.AddComponent<BoxCollider>(); lcol.isTrigger = true; lcol.center = new Vector3(0, 0.4f, 0); lcol.size = new Vector3(0.7f, 1.2f, 0.7f);

            // Steam cloud: soft puffs + a blocker that keeps the player off the valves.
            Transform steamRoot = Group("Steam", man, new Vector3(-1.6f, 0, 0)).transform;
            var puffs = new List<Transform>();
            var sr = new System.Random(9);
            for (int p = 0; p < 16; p++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Quad);
                puff.name = "Puff";
                Object.DestroyImmediate(puff.GetComponent<Collider>());
                puff.transform.SetParent(steamRoot, false);
                puff.transform.localPosition = new Vector3((float)sr.NextDouble() * 2.4f - 1.0f, 0.6f + (float)sr.NextDouble() * 1.8f, (float)sr.NextDouble() * 5f - 2.5f);
                var pr = puff.GetComponent<Renderer>();
                pr.sharedMaterial = M["M_Steam"]; pr.shadowCastingMode = ShadowCastingMode.Off;
                puffs.Add(puff.transform);
            }
            var blocker = steamRoot.gameObject.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0.2f, 1.5f, 0); blocker.size = new Vector3(2.8f, 3f, 5.4f);
            steamRoot.gameObject.layer = LayerEnvironment;
            Light steamGlow = PointLight("SteamGlow", steamRoot, new Vector3(0, 1.8f, 0), new Color(0.9f, 0.97f, 1f), 3f, 6f);
            AudioSource hiss = steamRoot.gameObject.AddComponent<AudioSource>();
            hiss.clip = A["SFX_SteamHiss"]; hiss.loop = true; hiss.playOnAwake = false; hiss.spatialBlend = 1f; hiss.minDistance = 2f; hiss.maxDistance = 22f;
            var steam = steamRoot.gameObject.AddComponent<SteamCloud>();
            steam.Configure(puffs.ToArray(), blocker, steamGlow, hiss);

            AudioSource manAudio = man.gameObject.AddComponent<AudioSource>();
            manAudio.spatialBlend = 1f; manAudio.playOnAwake = false; manAudio.minDistance = 2f; manAudio.maxDistance = 25f;
            var manifold = man.gameObject.AddComponent<ValveManifold>();
            var bars = new float[ContentFactory.F5Lines.Length];
            for (int i = 0; i < bars.Length; i++) bars[i] = ContentFactory.F5Lines[i].bar;
            manifold.Configure(valves, (bool[])ContentFactory.F5Solution.Clone(), bars, needlePivot, readout, steam, manAudio,
                A["SFX_ValveTurn"], A["SFX_PumpStart"], A["SFX_PipeBurst"], A["SFX_HydraulicRelease"], ContentFactory.F5PressureOk);
            for (int i = 0; i < valves.Length; i++)
                valves[i].Configure(manifold, i, ContentFactory.F5Lines[i].valve, valves[i].transform.Find("WheelPivot/Wheel"));
            leverRoot.gameObject.AddComponent<PumpLever>().Configure(manifold, handle);
            SpotLight("Pump_Lamp", lights, new Vector3(11.5f, GH - 0.8f, -23f), new Vector3(90, 0, 0), clinicWhite, 70f, 10f, 80f, true);

            // ---------------- greenhouse light ----------------
            SpotLight("GH_Grow_N", lights, new Vector3(0, GH - 0.7f, -13f), new Vector3(90, 0, 0), growGreen, 150f, 16f, 130f, true);
            SpotLight("GH_Grow_S", lights, new Vector3(0, GH - 0.7f, -22f), new Vector3(90, 0, 0), growGreen, 150f, 16f, 130f, false);
            SpotLight("GH_Grow_W", lights, new Vector3(-9f, GH - 0.7f, -17.5f), new Vector3(90, 0, 0), growGreen, 100f, 14f, 120f, false);
            SpotLight("GH_Grow_E", lights, new Vector3(9f, GH - 0.7f, -17.5f), new Vector3(90, 0, 0), growGreen, 100f, 14f, 120f, false);
            PointLight("Selin_Warm", lights, new Vector3(-2.2f, 2.2f, -15f), new Color(1f, 0.92f, 0.8f), 3f, 5f);

            // ---------------- Dr. Selin Aras, the Gardener ----------------
            Transform npcs = Group("NPCs", f).transform;
            GameObject selin = Character("NPC_Selin_Aras", npcs, new Vector3(-1.6f, 0, -15.2f), 60f, M["M_Suit_Selin"], 0.96f, 4f);
            ReplaceMaterial(selin.transform.Find("Model").gameObject, "M_Patch", M["M_Suit_Selin"]); // a doctor, not a prisoner
            AddNpcBody(selin, false);
            var selinTalk = selin.AddComponent<NPCDialogue>();
            selinTalk.Configure("Dr. Selin Aras", selin.transform.Find("TalkPoint"));
            selinTalk.Conversations.AddRange(content.selin);

            // ---------------- the enemy: Budayıcı (hides between the beds, afraid of steam) ----------------
            GuardConfig budayiciCfg = GuardAsset("Guard_Budayici", c =>
            {
                c.displayName = "Budayıcı";
                c.viewDistance = 10f; c.viewAngle = 130f; c.peripheralDistance = 1.8f; c.crouchVisibility = 0.55f;
                c.secondsToDetect = 0.8f; c.suspicionDecay = 0.35f; c.investigateThreshold = 0.35f;
                c.hearing = 1f; c.hearingThreshold = 0.25f; c.noiseSuspicion = 0.2f;
                c.patrolSpeed = 1.8f; c.investigateSpeed = 2.4f; c.chaseSpeed = 4.4f; c.waitAtPoint = 2f;
                c.loseSightTime = 2f; c.searchDuration = 6f; c.searchRadius = 4f; c.captureDistance = 1.3f;
                c.alertRadius = 0f; c.torch = false; c.idleSoundInterval = 5f;
            });
            Transform[] hiding =
            {
                Spot("Hide_NW", npcs, new Vector3(-9f, 0, -10.9f), 100f),
                Spot("Hide_NE", npcs, new Vector3(10.5f, 0, -10.9f), 260f),
                Spot("Hide_SW", npcs, new Vector3(-9f, 0, -24.6f), 60f),
            };
            GuardAI budayici = Guard("Budayici", f, new Vector3(-9f, 0, -10.9f), 100f, budayiciCfg, new Vector3[0], M["M_Suit_Budayici"]);
            budayici.SetIdleSound(A["SFX_Switch"]); // the snip of his shears tells where he hides
            Box("Shears", budayici.transform, new Vector3(0.34f, 0.85f, 0.22f), new Vector3(0.05f, 0.06f, 0.5f), M["M_Steel"], false).GetComponent<Collider>().enabled = false;
            budayici.gameObject.AddComponent<AmbushBehaviour>().Configure(hiding, steam,
                Spot("Greenhouse_Centre", npcs, new Vector3(0, 0, -17.7f), 0f), ContentFactory.F5MetSelin);

            // ---------------- reception light ----------------
            SpotLight("Rec_Lamp", lights, new Vector3(0, RoomH - 0.3f, -6.5f), new Vector3(90, 0, 0), clinicWhite, 50f, 9f, 120f, false);
            BoxMinMax("Rec_Panel", props, new Vector3(-1.2f, RoomH - 0.05f, -7.2f), new Vector3(1.2f, RoomH, -5.8f), M["M_LightPanel"], false);

            // ---------------- drug lab ----------------
            Model("SM_Table", props, new Vector3(9.5f, 0, -6.0f), 0f);
            Model("SM_Table", props, new Vector3(9.5f, 0, -1.5f), 0f);
            Model("SM_Chair", props, new Vector3(8.4f, 0, -1.2f), 90f);
            for (int i = 0; i < 5; i++) Model("SM_Cabinet", props, new Vector3(13.4f, 0, -7.6f + i * 0.7f), -90f);
            for (int row = 0; row < 3; row++)
            {
                BoxMinMax("Shelf", props, new Vector3(6f, 0.9f + row * 0.6f, 2.9f), new Vector3(13f, 0.94f + row * 0.6f, 3.4f), M["M_ClinicWall"]);
                for (int b = 0; b < 14; b++)
                    Box("Bottle", props, new Vector3(6.3f + b * 0.5f, 1.06f + row * 0.6f, 3.15f), new Vector3(0.12f, 0.24f, 0.12f),
                        (b + row) % 3 == 0 ? M["M_PillGreen"] : M["M_Bottle"], false).GetComponent<Collider>().enabled = false;
            }
            Box("Calendar", props, new Vector3(5.24f, 1.7f, -1.2f), new Vector3(0.02f, 0.7f, 0.55f), M["M_Paper"], false);
            Box("CalendarMark", props, new Vector3(5.25f, 1.6f, -1.1f), new Vector3(0.02f, 0.08f, 0.1f), M["M_LampRed"], false);
            Inspect(f, "Calendar_Interact", new Vector3(5.5f, 1.7f, -1.2f), new Vector3(0.6f, 0.9f, 0.8f), "Takvime bak",
                "LABORATUVAR TAKVİMİ", content.labCalendar.description, content.labCalendar, "F5_READ_CALENDAR");
            BoxMinMax("Ledger", props, new Vector3(9.25f, 0.765f, -6.2f), new Vector3(9.75f, 0.79f, -5.8f), M["M_Paper"]);
            Inspect(f, "Ledger_Interact", new Vector3(9.5f, 0.85f, -6.0f), new Vector3(1.0f, 0.4f, 0.8f), "Defteri oku",
                "SK-7 DOZ DEFTERİ", content.doseLedger.description, content.doseLedger, "F5_READ_LEDGER");
            SpotLight("Lab_Lamp", lights, new Vector3(9.5f, RoomH - 0.3f, -3.5f), new Vector3(90, 0, 0), clinicWhite, 55f, 10f, 125f, false);
            PointLight("Lab_ShelfGlow", lights, new Vector3(9.5f, 1.8f, 2.4f), new Color(0.5f, 1f, 0.6f), 2f, 4.5f);

            // ---------------- exam wing ----------------
            BoxMinMax("Exam_E_1", geo, new Vector3(-9.2f, 0, -9.4f), new Vector3(-9f, RoomH, -6.6f), wall);
            BoxMinMax("Exam_E_2", geo, new Vector3(-9.2f, 0, -5.2f), new Vector3(-9f, RoomH, -0.6f), wall);
            BoxMinMax("Exam_E_3", geo, new Vector3(-9.2f, 0, 0.8f), new Vector3(-9f, RoomH, 3.2f), wall);
            BoxMinMax("Exam_E_L1", geo, new Vector3(-9.2f, 2.8f, -6.6f), new Vector3(-9f, RoomH, -5.2f), wall);
            BoxMinMax("Exam_E_L2", geo, new Vector3(-9.2f, 2.8f, -0.6f), new Vector3(-9f, RoomH, 0.8f), wall);
            BoxMinMax("Exam_Split", geo, new Vector3(-14f, 0, -3.2f), new Vector3(-9.2f, RoomH, -3f), wall);
            // Record room south wall with the hydraulic doorway (x -7.9..-6.3).
            BoxMinMax("Rec_S_W", geo, new Vector3(-14f, 0, 3.2f), new Vector3(-7.9f, RoomH, 3.4f), wall);
            BoxMinMax("Rec_S_E", geo, new Vector3(-6.3f, 0, 3.2f), new Vector3(-5.2f, RoomH, 3.4f), wall);
            BoxMinMax("Rec_S_L", geo, new Vector3(-7.9f, 2.8f, 3.2f), new Vector3(-6.3f, RoomH, 3.4f), wall);

            Model("SM_Bed", props, new Vector3(-12.4f, 0, -7.2f), 90f);
            Model("SM_Cabinet", props, new Vector3(-13.6f, 0, -4.0f), 90f);
            Model("SM_Table", props, new Vector3(-10.4f, 0, -8.4f), 0f);
            BoxMinMax("PatientFile", props, new Vector3(-10.65f, 0.765f, -8.6f), new Vector3(-10.15f, 0.79f, -8.2f), M["M_Paper"]);
            Inspect(f, "PatientFile_Interact", new Vector3(-10.4f, 0.85f, -8.4f), new Vector3(1.0f, 0.4f, 0.8f), "Dosyayı oku",
                "HASTA DOSYASI — DENEK 41", content.patientFile.description, content.patientFile, "F5_READ_FILE");
            SpotLight("Exam1_Lamp", lights, new Vector3(-11.6f, RoomH - 0.3f, -6.4f), new Vector3(90, 0, 0), clinicWhite, 42f, 8f, 110f, false)
                .gameObject.AddComponent<FlickeringLight>().Configure(0.12f, 4f, 0.08f);
            Model("SM_Bed", props, new Vector3(-12.4f, 0, 0.6f), 90f);
            Model("SM_Chair", props, new Vector3(-10.4f, 0, -1.8f), 200f);
            Model("SM_Cabinet", props, new Vector3(-13.6f, 0, 2.4f), 90f);
            SpotLight("Exam2_Lamp", lights, new Vector3(-11.6f, RoomH - 0.3f, 0f), new Vector3(90, 0, 0), clinicWhite * 0.8f, 30f, 8f, 110f, false);
            SpotLight("ExamCorr_Lamp", lights, new Vector3(-7.1f, RoomH - 0.3f, -2.5f), new Vector3(90, 0, 0), clinicWhite, 40f, 9f, 120f, false);

            // ---------------- record room ----------------
            for (int i = 0; i < 6; i++) Model("SM_Cabinet", props, new Vector3(-13.4f + i * 0.65f, 0, 6.9f), 180f);
            Model("SM_Table", props, new Vector3(-10.2f, 0, 4.8f), 0f);
            BoxMinMax("ProtocolFolder", props, new Vector3(-10.5f, 0.765f, 4.6f), new Vector3(-9.9f, 0.8f, 5.0f), M["M_LampRed"]);
            Inspect(f, "Protocol_Interact", new Vector3(-10.2f, 0.85f, 4.8f), new Vector3(1.0f, 0.4f, 0.8f), "Belgeyi oku",
                "BUDAMA PROTOKOLÜ", content.protocol.description, content.protocol, ContentFactory.F5ReadProtocol);
            Model("SM_Table", props, new Vector3(-6.4f, 0, 6.2f), 90f);
            BoxMinMax("Letter", props, new Vector3(-6.6f, 0.765f, 6.0f), new Vector3(-6.2f, 0.775f, 6.4f), M["M_Paper"]);
            Inspect(f, "Letter_Interact", new Vector3(-6.4f, 0.85f, 6.2f), new Vector3(0.8f, 0.4f, 0.8f), "Mektubu oku",
                "GÖNDERİLMEMİŞ MEKTUP", content.selinLetter.description, content.selinLetter, "F5_READ_LETTER");
            SpotLight("Records_Lamp", lights, new Vector3(-9.5f, RoomH - 0.3f, 5.4f), new Vector3(90, 0, 0), new Color(1f, 0.85f, 0.7f), 45f, 8f, 120f, false);

            // Hydraulic door: slides up into the ceiling when the irrigation pressure is right.
            GameObject doorRoot = Group("HydraulicDoor", f, new Vector3(-7.1f, 0, 3.3f));
            GameObject panel = Box("Panel", doorRoot.transform, new Vector3(0, 1.4f, 0), new Vector3(1.75f, 2.8f, 0.14f), M["M_Steel"], false);
            GameObject lamp = Box("Lamp", doorRoot.transform, new Vector3(0, 3.05f, -0.12f), new Vector3(0.3f, 0.14f, 0.06f), M["M_LampRed"], false);
            BoxMinMax("DoorPipe", props, new Vector3(-7.9f, 2.9f, 2.95f), new Vector3(-5.4f, 3.05f, 3.1f), M["M_Brass"]);
            AudioSource doorAudio = doorRoot.AddComponent<AudioSource>();
            doorAudio.spatialBlend = 1f; doorAudio.playOnAwake = false; doorAudio.minDistance = 2f; doorAudio.maxDistance = 20f;
            var door = doorRoot.AddComponent<SlidingDoor>();
            door.Configure(panel.transform, new Vector3(0, 2.75f, 0), doorAudio, A["SFX_HydraulicRelease"], lamp.GetComponent<Renderer>(), M["M_LampGreen"]);
            var onPressure = Group("OnPressureOk", f).AddComponent<FlagReaction>();
            onPressure.Configure(ContentFactory.F5PressureOk);
            UnityEventTools.AddVoidPersistentListener(onPressure.OnSet, door.Open);
        }

        /// <summary>A small procedural plant (no colliders). Style differs per bed: fern, ivy, moss, linden.</summary>
        private static void PlantShape(Transform parent, Vector3 pos, int style, System.Random rnd)
        {
            Transform plant = Group("Plant", parent, pos).transform;
            plant.localRotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
            Material leaf = style == 2 ? M["M_LeafDark"] : M["M_Leaf"];
            switch (style)
            {
                case 0:
                    for (int i = 0; i < 5; i++)
                    {
                        Transform fr = Group("Frond", plant).transform;
                        fr.localRotation = Quaternion.Euler(-35f, i * 72f, 0);
                        Box("Leaf", fr, new Vector3(0, 0.25f, 0.18f), new Vector3(0.14f, 0.02f, 0.55f), leaf, false);
                    }
                    break;
                case 1:
                    Box("Stake", plant, new Vector3(0, 0.6f, 0), new Vector3(0.03f, 1.2f, 0.03f), M["M_Wood"], false);
                    for (int i = 0; i < 6; i++)
                        Box("Leaf", plant, new Vector3(Mathf.Sin(i * 2.1f) * 0.09f, 0.2f + i * 0.17f, Mathf.Cos(i * 2.1f) * 0.09f), new Vector3(0.14f, 0.1f, 0.03f), leaf, false);
                    break;
                case 2:
                    for (int i = 0; i < 3; i++)
                        Box("Mound", plant, new Vector3((i - 1) * 0.18f, 0.05f, (float)rnd.NextDouble() * 0.2f), new Vector3(0.28f, 0.1f, 0.24f), leaf, false);
                    break;
                default:
                    Box("Trunk", plant, new Vector3(0, 0.45f, 0), new Vector3(0.06f, 0.9f, 0.06f), M["M_Wood"], false);
                    Box("Crown", plant, new Vector3(0, 1.0f, 0), new Vector3(0.55f, 0.4f, 0.55f), leaf, false);
                    Box("Crown2", plant, new Vector3(0.1f, 1.25f, -0.05f), new Vector3(0.35f, 0.3f, 0.35f), leaf, false);
                    break;
            }
            foreach (Collider c in plant.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        // =====================================================================================
        //  FLOOR 4 — THE MACHINE FLOOR ("Makine Katı")
        //  Layout (local, +z = north, shaft at the origin):
        //    vestibule (spawn)   x -5..5,    z -9.4..-3.4  → east door: switch room, south opening: generator hall
        //    switch room         x 5.2..14,  z -9.4..3.4   → power panel, main breaker, Bekir; service door south into the hall
        //    generator hall      x -16..16,  z -30..-9.8   → G1, G2, crates, Kazancı's patrol (8 m high)
        //    boiler room         x -26..-16.4, z -27..-14  → powered door from the hall, steam until vented, G3 + crank, the cycle diagram
        // =====================================================================================
        private static void BuildFloor4(Transform f, ContentFactory.Content content)
        {
            float o = ShaftHalf + WallT;
            const float RoomH = 4.5f, HallH = 8f, BoilH = 5f;
            Transform geo = Group("Geometry", f).transform;
            Transform props = Group("Props", f).transform;
            Transform lights = Group("Lights", f).transform;
            Material wall = M["Concrete"], dark = M["ConcreteDark"], floorMat = M["Floor"];
            Color sodium = new Color(1f, 0.62f, 0.28f), emergency = new Color(1f, 0.18f, 0.12f);
            var switchedLights = new List<Light>();
            var fixtures = new List<Renderer>();

            // ---- slabs & ceilings ----
            BoxMinMax("Floor_Vestibule", geo, new Vector3(-5.2f, -0.4f, -9.8f), new Vector3(5.2f, 0, -o), floorMat);
            BoxMinMax("Floor_Switch", geo, new Vector3(5.2f, -0.4f, -9.8f), new Vector3(14.4f, 0, 3.8f), floorMat);
            BoxMinMax("Floor_Hall", geo, new Vector3(-16.4f, -0.4f, -30.4f), new Vector3(16.4f, 0, -9.8f), M["M_Grate"]);
            BoxMinMax("Floor_Boiler", geo, new Vector3(-26.4f, -0.4f, -27.4f), new Vector3(-16.4f, 0, -13.6f), floorMat);
            BoxMinMax("Ceiling_Vestibule", geo, new Vector3(-5.2f, RoomH, -9.8f), new Vector3(5.2f, RoomH + 0.4f, -o), dark);
            BoxMinMax("Ceiling_Switch", geo, new Vector3(5.2f, RoomH, -9.8f), new Vector3(14.4f, RoomH + 0.4f, 3.8f), dark);
            BoxMinMax("Ceiling_Hall", geo, new Vector3(-16.4f, HallH, -30.4f), new Vector3(16.4f, HallH + 0.4f, -9.4f), dark);
            BoxMinMax("Ceiling_Boiler", geo, new Vector3(-26.4f, BoilH, -27.4f), new Vector3(-16.4f, BoilH + 0.4f, -13.6f), dark);

            // ---- vestibule walls (west solid, east door to the switch room, south opening to the hall) ----
            BoxMinMax("Ves_W", geo, new Vector3(-5.4f, 0, -9.8f), new Vector3(-5.2f, RoomH, -o), wall);
            BoxMinMax("Ves_N_W", geo, new Vector3(-5.2f, 0, -3.6f), new Vector3(-o, RoomH, -3.4f), wall);
            BoxMinMax("Ves_N_E", geo, new Vector3(o, 0, -3.6f), new Vector3(5.2f, RoomH, -3.4f), wall);
            BoxMinMax("Ves_E_S", geo, new Vector3(5f, 0, -9.8f), new Vector3(5.2f, RoomH, -7.2f), wall);
            BoxMinMax("Ves_E_N", geo, new Vector3(5f, 0, -5.4f), new Vector3(5.2f, RoomH, -3.4f), wall);
            BoxMinMax("Ves_E_L", geo, new Vector3(5f, 2.8f, -7.2f), new Vector3(5.2f, RoomH, -5.4f), wall);
            BoxMinMax("SafetyLine", geo, new Vector3(-3.2f, 0, -5.4f), new Vector3(3.2f, 0.01f, -5.2f), M["M_Amber"]);

            // ---- switch room shell ----
            BoxMinMax("Sw_N", geo, new Vector3(5f, 0, 3.4f), new Vector3(14.4f, RoomH, 3.8f), wall);
            BoxMinMax("Sw_E", geo, new Vector3(14f, 0, -9.8f), new Vector3(14.4f, RoomH, 3.4f), wall);
            BoxMinMax("Sw_W", geo, new Vector3(5f, 0, -3.4f), new Vector3(5.2f, RoomH, 3.4f), wall);

            // ---- hall walls: north wall has the vestibule opening (x -2..2) and the service door (x 11..13) ----
            BoxMinMax("Hall_N_W", geo, new Vector3(-16.4f, 0, -9.8f), new Vector3(-2f, HallH, -9.4f), wall);
            BoxMinMax("Hall_N_M", geo, new Vector3(2f, 0, -9.8f), new Vector3(11f, HallH, -9.4f), wall);
            BoxMinMax("Hall_N_E", geo, new Vector3(13f, 0, -9.8f), new Vector3(16.4f, HallH, -9.4f), wall);
            BoxMinMax("Hall_N_L1", geo, new Vector3(-2f, 3.2f, -9.8f), new Vector3(2f, HallH, -9.4f), wall);
            BoxMinMax("Hall_N_L2", geo, new Vector3(11f, 2.8f, -9.8f), new Vector3(13f, HallH, -9.4f), wall);
            BoxMinMax("Hall_S", geo, new Vector3(-16.4f, 0, -30.4f), new Vector3(16.4f, HallH, -30f), wall);
            BoxMinMax("Hall_E", geo, new Vector3(16f, 0, -30f), new Vector3(16.4f, HallH, -9.8f), wall);
            // West wall with the boiler-room doorway (z -21.4..-19.6).
            BoxMinMax("Hall_W_S", geo, new Vector3(-16.4f, 0, -30f), new Vector3(-16f, HallH, -21.4f), wall);
            BoxMinMax("Hall_W_N", geo, new Vector3(-16.4f, 0, -19.6f), new Vector3(-16f, HallH, -9.8f), wall);
            BoxMinMax("Hall_W_L", geo, new Vector3(-16.4f, 2.8f, -21.4f), new Vector3(-16f, HallH, -19.6f), wall);

            // ---- boiler room shell ----
            BoxMinMax("Boil_N", geo, new Vector3(-26.4f, 0, -14f), new Vector3(-16.4f, BoilH, -13.6f), wall);
            BoxMinMax("Boil_S", geo, new Vector3(-26.4f, 0, -27.4f), new Vector3(-16.4f, BoilH, -27f), wall);
            BoxMinMax("Boil_W", geo, new Vector3(-26.4f, 0, -27f), new Vector3(-26f, BoilH, -14f), wall);

            // ---- signs ----
            WorldText(f, "Sign_Floor", "KAT 4 — MAKİNE", new Vector3(0, 3.6f, -9.35f), 180f, 5f, sodium * 1.2f);
            WorldText(f, "Sign_Switch", "ŞALTER ODASI", new Vector3(4.95f, 3.2f, -6.3f), 90f, 2.4f, Palette.Canvas * 0.8f);
            WorldText(f, "Sign_Boiler", "KAZAN DAİRESİ", new Vector3(-15.95f, 3.4f, -20.5f), -90f, 2.6f, sodium);
            WorldText(f, "Sign_Service", "SERVİS", new Vector3(12f, 3.2f, -9.85f), 0f, 2f, Palette.Canvas * 0.7f);

            // ---------------- generator hall ----------------
            AudioSource Hum(Transform parent)
            {
                var src = parent.gameObject.AddComponent<AudioSource>();
                src.clip = A["SFX_GeneratorHum"]; src.loop = true; src.playOnAwake = false; src.spatialBlend = 1f;
                src.minDistance = 4f; src.maxDistance = 45f; src.volume = 0f;
                return src;
            }
            PowerGrid.Generator MakeGenerator(string label, Transform parent, Vector3 pos, float yaw, float scale)
            {
                Transform g = Group("Generator_" + label, parent, pos).transform;
                g.localRotation = Quaternion.Euler(0, yaw, 0);
                Box("Plinth", g, new Vector3(0, 0.2f, 0), new Vector3(5.6f * scale, 0.4f, 3.8f * scale), M["M_Dark"]);
                Box("Body", g, new Vector3(-0.6f * scale, 1.9f * scale, 0), new Vector3(3.6f * scale, 3.0f * scale, 3.2f * scale), M["M_GenPaint"]);
                Box("Cap", g, new Vector3(-0.6f * scale, 3.5f * scale, 0), new Vector3(3.0f * scale, 0.3f * scale, 2.6f * scale), M["M_Steel"]);
                Box("Exhaust", g, new Vector3(-1.6f * scale, 4.6f * scale, 0.8f * scale), new Vector3(0.5f, 2.2f * scale, 0.5f), M["M_Rust"]);
                // Flywheel on the +x end, its axle along x.
                Transform axle = Group("Axle", g, new Vector3(1.6f * scale, 1.8f * scale, 0)).transform;
                axle.localRotation = Quaternion.Euler(0, 90f, 0);
                Transform rotor = Group("Rotor", axle).transform;
                rotor.gameObject.AddComponent<KeepDynamic>();
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Flywheel"; wheel.transform.SetParent(rotor, false);
                wheel.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                wheel.transform.localScale = new Vector3(2.6f * scale, 0.18f, 2.6f * scale);
                wheel.GetComponent<Renderer>().sharedMaterial = M["M_Steel"];
                Object.DestroyImmediate(wheel.GetComponent<Collider>());
                Box("Spoke1", rotor, new Vector3(0, 0, -0.2f), new Vector3(2.4f * scale, 0.22f, 0.08f), M["M_Amber"], false).GetComponent<Collider>().enabled = false;
                Box("Spoke2", rotor, new Vector3(0, 0, -0.2f), new Vector3(0.22f, 2.4f * scale, 0.08f), M["M_Dark"], false).GetComponent<Collider>().enabled = false;
                Box("Guard", g, new Vector3(1.6f * scale, 1.8f * scale, 0), new Vector3(0.6f, 2.9f * scale, 2.9f * scale), M["M_Dark"]).GetComponent<Renderer>().enabled = false; // invisible collider around the wheel
                GameObject lamp = Box("StatusLamp", g, new Vector3(-0.6f * scale, 2.6f * scale, 1.62f * scale), new Vector3(0.3f, 0.3f, 0.06f), M["M_Amber"], false);
                WorldText(g, "Label", label, new Vector3(-0.6f * scale, 1.6f * scale, 1.62f * scale), 180f, 4f * scale, Palette.Paper);
                return new PowerGrid.Generator { label = label, capacity = 2, online = true, rotor = rotor, hum = Hum(g), lamp = lamp.GetComponent<Renderer>() };
            }
            PowerGrid.Generator g1 = MakeGenerator("G1", f, new Vector3(-7f, 0, -17f), 0f, 1f);
            PowerGrid.Generator g2 = MakeGenerator("G2", f, new Vector3(7f, 0, -17f), 0f, 1f);

            // Cover: crates and pipe runs. Kazancı's lamp is easy to read; the crates break its line of sight.
            foreach (var (pos, yaw) in new[] { (new Vector3(-13.6f, 0, -14.6f), 10f), (new Vector3(-3.2f, 0, -24.4f), 80f), (new Vector3(2.8f, 0, -24.8f), 0f),
                                               (new Vector3(12.8f, 0, -22f), 30f), (new Vector3(-12.8f, 0, -26.2f), 0f), (new Vector3(4.2f, 0, -12.4f), 60f),
                                               (new Vector3(-13.4f, 0, -18.4f), 0f), (new Vector3(14.6f, 0, -28.6f), 45f) })
                Model("SM_Crate", props, pos, yaw);
            BoxMinMax("CrateStack1", props, new Vector3(-4.6f, 0, -25.4f), new Vector3(-2.2f, 1.6f, -23.4f), M["M_Wood"]);
            BoxMinMax("CrateStack2", props, new Vector3(11.6f, 0, -13.2f), new Vector3(14.2f, 1.8f, -11.2f), M["M_Wood"]);
            for (int i = 0; i < 4; i++)
            {
                float x = -12f + i * 8f;
                BoxMinMax("Pipe_Vert_" + i, props, new Vector3(x - 0.25f, 0, -29.9f), new Vector3(x + 0.25f, HallH, -29.4f), M["M_Rust"]);
            }
            BoxMinMax("Pipe_Run_S", props, new Vector3(-16f, 5.6f, -29.9f), new Vector3(16f, 6.1f, -29.4f), M["M_Rust"]);
            BoxMinMax("Pipe_Run_W", props, new Vector3(-15.9f, 6.2f, -30f), new Vector3(-15.4f, 6.7f, -9.8f), M["M_Steel"]);
            BoxMinMax("Catwalk_E", props, new Vector3(14.2f, 4.2f, -29f), new Vector3(15.9f, 4.4f, -11f), M["M_Grate"]);
            BoxMinMax("Hazard_G1", geo, new Vector3(-10.2f, 0, -19.4f), new Vector3(-3.8f, 0.01f, -19.2f), M["M_Amber"]);
            BoxMinMax("Hazard_G2", geo, new Vector3(3.8f, 0, -19.4f), new Vector3(10.2f, 0.01f, -19.2f), M["M_Amber"]);

            // Sodium lights (the "Işıklar" consumer) and the emergency reds that never go out.
            Vector3[] sodiumPos = { new Vector3(-9f, HallH - 0.5f, -13f), new Vector3(9f, HallH - 0.5f, -13f), new Vector3(0f, HallH - 0.5f, -19f),
                                    new Vector3(-9f, HallH - 0.5f, -25.5f), new Vector3(9f, HallH - 0.5f, -25.5f) };
            for (int i = 0; i < sodiumPos.Length; i++)
            {
                switchedLights.Add(SpotLight("Sodium_" + i, lights, sodiumPos[i], new Vector3(90, 0, 0), sodium, 170f, 14f, 125f, i < 2));
                fixtures.Add(BoxMinMax("SodiumFixture_" + i, props, sodiumPos[i] + new Vector3(-0.6f, 0.15f, -0.3f), sodiumPos[i] + new Vector3(0.6f, 0.35f, 0.3f), M["M_Sodium"], false).GetComponent<Renderer>());
            }
            switchedLights.Add(SpotLight("Ves_Lamp", lights, new Vector3(0, RoomH - 0.3f, -6.5f), new Vector3(90, 0, 0), sodium, 40f, 9f, 120f, false));
            fixtures.Add(BoxMinMax("Ves_Fixture", props, new Vector3(-1f, RoomH - 0.05f, -7f), new Vector3(1f, RoomH, -6f), M["M_Sodium"], false).GetComponent<Renderer>());
            foreach (Vector3 p in new[] { new Vector3(-15.6f, 3.2f, -12f), new Vector3(15.6f, 3.2f, -16f), new Vector3(-15.6f, 3.2f, -27f), new Vector3(15.6f, 3.2f, -27.5f), new Vector3(0f, 3.0f, -29.6f) })
            {
                PointLight("Emergency", lights, p, emergency, 2.2f, 7f);
                Box("EmergencyLamp", props, p, new Vector3(0.25f, 0.18f, 0.25f), M["M_LampRed"], false).GetComponent<Collider>().enabled = false;
            }

            // ---------------- switch room ----------------
            SpotLight("Sw_Lamp", lights, new Vector3(9.6f, RoomH - 0.3f, -3f), new Vector3(90, 0, 0), new Color(1f, 0.85f, 0.65f), 38f, 9f, 125f, true);
            BoxMinMax("Sw_Fixture", props, new Vector3(8.8f, RoomH - 0.05f, -3.5f), new Vector3(10.4f, RoomH, -2.5f), M["M_LightPanel"], false);
            Model("SM_Table", props, new Vector3(9.4f, 0, -6.6f), 0f);
            Model("SM_Chair", props, new Vector3(8.4f, 0, -6.2f), 100f);
            Model("SM_Cabinet", props, new Vector3(5.8f, 0, 2.8f), 180f);
            Model("SM_Cabinet", props, new Vector3(6.5f, 0, 2.8f), 180f);
            BoxMinMax("BekirLog", props, new Vector3(9.15f, 0.765f, -6.8f), new Vector3(9.65f, 0.79f, -6.4f), M["M_Paper"]);
            Inspect(f, "BekirLog_Interact", new Vector3(9.4f, 0.85f, -6.6f), new Vector3(1.0f, 0.4f, 0.8f), "Defteri oku",
                "VARDİYA DEFTERİ", content.bekirLog.description, content.bekirLog, "F4_READ_LOG");
            // Service door gap south (x 11..13) already cut in the hall's north wall; the switch room's south wall is that wall.

            // Panel on the east wall, facing west.
            Transform panel = Group("PowerPanel", f, new Vector3(13.7f, 0, -2f)).transform;
            Box("Cabinet", panel, new Vector3(0.1f, 1.9f, 0), new Vector3(0.4f, 2.6f, 3.6f), M["M_GenPaint"]);
            Box("Face", panel, new Vector3(-0.11f, 1.9f, 0), new Vector3(0.02f, 2.4f, 3.4f), M["M_Dark"], false);
            var readoutGo = new GameObject("Readout");
            readoutGo.transform.SetParent(panel, false);
            readoutGo.transform.localPosition = new Vector3(-0.13f, 2.75f, 0);
            readoutGo.transform.localRotation = Quaternion.Euler(0, 90f, 0);
            var readout = readoutGo.AddComponent<TextMeshPro>();
            readout.font = UIFont; readout.fontSize = 3.2f; readout.alignment = TextAlignmentOptions.Center; readout.color = sodium * 1.3f;
            readout.rectTransform.sizeDelta = new Vector2(3f, 0.7f); readout.text = "YÜK";
            SpotLight("Panel_Lamp", lights, new Vector3(12.2f, 3.9f, -2f), new Vector3(55, 90, 0), new Color(1f, 0.88f, 0.7f), 30f, 6f, 105f, false);
            SpotLight("Breaker_Lamp", lights, new Vector3(9.6f, 3.9f, 1.6f), new Vector3(60, 0, 0), new Color(1f, 0.88f, 0.7f), 18f, 5f, 60f, false);
            Inspect(panel, "LoadChart_Interact", new Vector3(0f, 1.7f, 2.5f), new Vector3(0.6f, 0.8f, 0.8f), "Çizelgeyi oku",
                "YÜK ÇİZELGESİ", content.loadChart.description, content.loadChart, "F4_READ_CHART");
            // Beside the switches at eye height (above the panel it was out of reach).
            Box("ChartPlate", panel, new Vector3(0.28f, 1.7f, 2.5f), new Vector3(0.02f, 0.9f, 0.7f), M["M_Paper"], false);

            string[] consumerNames = { "Işıklar", "Kapı", "Havalandırma", "Asansör" };
            int[] loads = { 1, 1, 1, 6 };
            var consumers = new PowerGrid.Consumer[4];
            var switches = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float z = 1.2f - i * 0.8f;
                Transform sw = Group("Switch_" + i, panel, new Vector3(-0.2f, 1.6f, z)).transform;
                Box("Base", sw, Vector3.zero, new Vector3(0.12f, 0.36f, 0.24f), M["M_Steel"], false);
                Transform handle = Group("Handle", sw, new Vector3(-0.08f, 0, 0)).transform;
                Box("Arm", handle, new Vector3(-0.12f, 0, 0), new Vector3(0.26f, 0.05f, 0.05f), M["M_Steel"], false);
                Box("Knob", handle, new Vector3(-0.26f, 0, 0), new Vector3(0.07f, 0.07f, 0.07f), i == PowerGrid.Lift ? M["M_LampRed"] : M["M_Amber"], false);
                foreach (Collider c in sw.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                GameObject lamp = Box("Lamp", panel, new Vector3(-0.12f, 2.05f, z), new Vector3(0.02f, 0.12f, 0.12f), M["M_IndOff"], false);
                Object.DestroyImmediate(lamp.GetComponent<Collider>());
                WorldText(panel, "SwitchLabel_" + i, $"{consumerNames[i]}\n<size=70%>{loads[i]} birim</size>", new Vector3(-0.13f, 1.2f, z), 90f, 1.1f, Palette.Paper);
                sw.gameObject.layer = LayerInteractable;
                var col = sw.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(0.6f, 0.7f, 0.7f);
                consumers[i] = new PowerGrid.Consumer { label = consumerNames[i], load = loads[i], on = i == PowerGrid.Lights, lamp = lamp.GetComponent<Renderer>() };
                switches[i] = sw;
            }
            // Generator indicator lamps above the switches.
            var genLampsPanel = new Renderer[3];
            for (int i = 0; i < 3; i++)
            {
                float z = 0.8f - i * 0.8f;
                GameObject l = Box("GenLamp_" + i, panel, new Vector3(-0.12f, 2.35f, z), new Vector3(0.02f, 0.14f, 0.14f), M["M_IndOff"], false);
                Object.DestroyImmediate(l.GetComponent<Collider>());
                genLampsPanel[i] = l.GetComponent<Renderer>();
                WorldText(panel, "GenLabel_" + i, "G" + (i + 1), new Vector3(-0.13f, 2.35f, z - 0.28f), 90f, 1.2f, Palette.Paper);
            }

            // Main breaker on the north wall, facing south.
            Transform breaker = Group("MainBreaker", f, new Vector3(9.6f, 1.4f, 3.15f)).transform;
            breaker.localRotation = Quaternion.Euler(0, -90f, 0); // local -x faces south (into the room)
            Box("Box", breaker, new Vector3(0.05f, 0, 0), new Vector3(0.3f, 1.1f, 0.8f), M["M_GenPaint"], false);
            Box("Cap", breaker, new Vector3(-0.11f, 0.48f, 0), new Vector3(0.02f, 0.1f, 0.6f), M["M_LampRed"], false);
            Transform bHandle = Group("Handle", breaker, new Vector3(-0.15f, 0, 0)).transform;
            Box("Arm", bHandle, new Vector3(-0.2f, 0, 0), new Vector3(0.4f, 0.08f, 0.08f), M["M_Steel"], false);
            Box("Grip", bHandle, new Vector3(-0.42f, 0, 0), new Vector3(0.1f, 0.1f, 0.5f), M["M_Dark"], false);
            foreach (Collider c in breaker.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            breaker.gameObject.layer = LayerInteractable;
            var bcol = breaker.gameObject.AddComponent<BoxCollider>(); bcol.isTrigger = true; bcol.size = new Vector3(0.9f, 1.3f, 1.0f); bcol.center = new Vector3(-0.3f, 0, 0);
            WorldText(f, "Sign_Breaker", "ANA ŞALTER", new Vector3(9.6f, 2.4f, 3.15f), 0f, 1.8f, new Color(0.95f, 0.4f, 0.3f));
            Box("SeqLabel", props, new Vector3(10.6f, 1.5f, 3.18f), new Vector3(0.45f, 0.3f, 0.02f), M["M_Steel"], false);
            Inspect(f, "BreakerSeq_Interact", new Vector3(10.6f, 1.5f, 2.9f), new Vector3(0.7f, 0.6f, 0.5f), "Etiketi oku",
                "ACİL DURUM KAPATMA SIRASI", content.breakerSequence.description, content.breakerSequence, "F4_READ_SEQ");

            // ---------------- Usta Bekir ----------------
            Transform npcs = Group("NPCs", f).transform;
            GameObject bekir = Character("NPC_Bekir", npcs, new Vector3(7.4f, 0, 1.4f), 150f, M["M_Suit_Bekir"], 0.98f, 9f);
            AddNpcBody(bekir, false);
            var bekirTalk = bekir.AddComponent<NPCDialogue>();
            bekirTalk.Configure("Usta Bekir", bekir.transform.Find("TalkPoint"));
            bekirTalk.Conversations.AddRange(content.bekir);
            Model("SM_Crate", props, new Vector3(6.4f, 0, 0.4f), 20f);

            // ---------------- boiler room ----------------
            Transform boilerT = Group("Boiler", f, new Vector3(-22.5f, 0, -23.5f)).transform;
            var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drum.name = "Drum"; drum.transform.SetParent(boilerT, false);
            drum.transform.localPosition = new Vector3(0, 1.6f, 0); drum.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            drum.transform.localScale = new Vector3(3f, 2.4f, 3f);
            drum.GetComponent<Renderer>().sharedMaterial = M["M_Rust"]; drum.layer = LayerEnvironment;
            Box("Firebox", boilerT, new Vector3(0, 0.5f, 2.5f), new Vector3(1.6f, 1.0f, 0.8f), M["M_Dark"]);
            Box("FireGlow", boilerT, new Vector3(0, 0.5f, 2.91f), new Vector3(1.0f, 0.4f, 0.02f), M["M_Fire"], false).GetComponent<Collider>().enabled = false;
            PointLight("FireLight", lights, new Vector3(-22.5f, 0.8f, -20.3f), new Color(1f, 0.45f, 0.15f), 6f, 7f);
            BoxMinMax("Boiler_Flue", props, new Vector3(-22.8f, 3.2f, -23.8f), new Vector3(-22.2f, BoilH, -23.2f), M["M_Rust"]);

            PowerGrid.Generator g3 = MakeGenerator("G3", f, new Vector3(-21.6f, 0, -16.6f), 180f, 0.7f);
            g3.online = false;
            // Crank on G3's hall-facing side.
            Transform crankRoot = Group("G3_Crank", f, new Vector3(-18.6f, 1.1f, -17.4f)).transform;
            crankRoot.localRotation = Quaternion.Euler(0, 90f, 0);
            Box("Hub", crankRoot, Vector3.zero, new Vector3(0.2f, 0.2f, 0.3f), M["M_Steel"], false);
            Transform crank = Group("Crank", crankRoot, new Vector3(0, 0, 0.18f)).transform;
            Box("Arm", crank, new Vector3(0.22f, 0, 0), new Vector3(0.45f, 0.07f, 0.05f), M["M_Amber"], false);
            Box("Handle", crank, new Vector3(0.42f, 0, 0.1f), new Vector3(0.07f, 0.07f, 0.22f), M["M_Dark"], false);
            foreach (Collider c in crankRoot.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            crankRoot.gameObject.layer = LayerInteractable;
            var ccol = crankRoot.gameObject.AddComponent<BoxCollider>(); ccol.isTrigger = true; ccol.size = new Vector3(0.8f, 0.8f, 0.8f);

            // The reveal: the cycle diagram on the south wall and the energy ledger on a desk.
            Box("Diagram", props, new Vector3(-19f, 2.2f, -26.95f), new Vector3(2.2f, 1.4f, 0.04f), M["M_Paper"], false);
            Box("DiagramLine1", props, new Vector3(-19.6f, 2.2f, -26.92f), new Vector3(0.05f, 1.1f, 0.02f), M["M_Dark"], false);
            Box("DiagramLine2", props, new Vector3(-18.4f, 2.2f, -26.92f), new Vector3(0.05f, 1.1f, 0.02f), M["M_Dark"], false);
            Box("DiagramStamp", props, new Vector3(-19f, 1.65f, -26.92f), new Vector3(1.4f, 0.12f, 0.02f), M["M_LampRed"], false);
            Inspect(f, "Diagram_Interact", new Vector3(-19f, 2.0f, -26.5f), new Vector3(2.2f, 1.4f, 0.6f), "Şemayı incele",
                "DÖNGÜ ŞEMASI", content.cycleDiagram.description, content.cycleDiagram, ContentFactory.F4ReadCycle);
            Model("SM_Table", props, new Vector3(-24.8f, 0, -16.2f), 90f);
            BoxMinMax("Ledger", props, new Vector3(-25.05f, 0.765f, -16.45f), new Vector3(-24.55f, 0.8f, -15.95f), M["M_Paper"]);
            Inspect(f, "EnergyLedger_Interact", new Vector3(-24.8f, 0.85f, -16.2f), new Vector3(1.0f, 0.4f, 0.8f), "Defteri oku",
                "ENERJİ DEFTERİ", content.energyLedger.description, content.energyLedger, "F4_READ_LEDGER");
            SpotLight("Boil_Lamp", lights, new Vector3(-21f, BoilH - 0.3f, -20.5f), new Vector3(90, 0, 0), sodium, 34f, 8f, 130f, false);

            // Steam fills the boiler room while the ventilation is off.
            Transform steamRoot = Group("BoilerSteam", f, new Vector3(-21.3f, 0, -20.5f)).transform;
            var puffs = new List<Transform>();
            var sr = new System.Random(4);
            for (int p = 0; p < 18; p++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Quad);
                puff.name = "Puff";
                Object.DestroyImmediate(puff.GetComponent<Collider>());
                puff.transform.SetParent(steamRoot, false);
                puff.transform.localPosition = new Vector3((float)sr.NextDouble() * 8f - 4f, 0.6f + (float)sr.NextDouble() * 2.2f, (float)sr.NextDouble() * 11f - 5.5f);
                var pr = puff.GetComponent<Renderer>();
                pr.sharedMaterial = M["M_Steam"]; pr.shadowCastingMode = ShadowCastingMode.Off;
                puffs.Add(puff.transform);
            }
            var blocker = steamRoot.gameObject.AddComponent<BoxCollider>();
            blocker.center = new Vector3(-0.1f, 1.5f, 0); blocker.size = new Vector3(9.4f, 3f, 13f);
            steamRoot.gameObject.layer = LayerEnvironment;
            Light steamGlow = PointLight("SteamGlow", steamRoot, new Vector3(0, 1.8f, 0), new Color(1f, 0.85f, 0.7f), 2.5f, 8f);
            AudioSource hiss = steamRoot.gameObject.AddComponent<AudioSource>();
            hiss.clip = A["SFX_SteamHiss"]; hiss.loop = true; hiss.playOnAwake = false; hiss.spatialBlend = 1f; hiss.minDistance = 2f; hiss.maxDistance = 18f;
            var steam = steamRoot.gameObject.AddComponent<SteamCloud>();
            steam.Configure(puffs.ToArray(), blocker, steamGlow, hiss, new Vector3(1f, 0f, 0f));

            // Powered door between the hall and the boiler room (slides up).
            GameObject doorRoot = Group("BoilerDoor", f, new Vector3(-16.2f, 0, -20.5f));
            GameObject doorPanel = Box("Panel", doorRoot.transform, new Vector3(0, 1.4f, 0), new Vector3(0.14f, 2.8f, 1.75f), M["M_Steel"], false);
            GameObject doorLamp = Box("Lamp", doorRoot.transform, new Vector3(0.12f, 3.05f, 0), new Vector3(0.06f, 0.14f, 0.3f), M["M_LampRed"], false);
            BoxMinMax("BoilerDoor_Frame_N", geo, new Vector3(-16.05f, 0, -19.75f), new Vector3(-15.9f, 2.9f, -19.55f), M["M_Rust"]);
            BoxMinMax("BoilerDoor_Frame_S", geo, new Vector3(-16.05f, 0, -21.45f), new Vector3(-15.9f, 2.9f, -21.25f), M["M_Rust"]);
            SpotLight("BoilerDoor_Lamp", lights, new Vector3(-14.8f, 3.6f, -20.5f), new Vector3(60, -90, 0), sodium, 22f, 7f, 80f, false);
            AudioSource doorAudio = doorRoot.AddComponent<AudioSource>();
            doorAudio.spatialBlend = 1f; doorAudio.playOnAwake = false; doorAudio.minDistance = 2f; doorAudio.maxDistance = 20f;
            var door = doorRoot.AddComponent<SlidingDoor>();
            door.Configure(doorPanel.transform, new Vector3(0, 2.75f, 0), doorAudio, A["SFX_HydraulicRelease"], doorLamp.GetComponent<Renderer>(), M["M_LampGreen"]);

            // ---------------- the guardian: Kazancı (mechanical; deaf inside the hum) ----------------
            GuardConfig kazanciCfg = GuardAsset("Guard_Kazanci", c =>
            {
                c.displayName = "Kazancı";
                c.viewDistance = 12f; c.viewAngle = 70f; c.peripheralDistance = 1.6f; c.crouchVisibility = 0.6f;
                c.secondsToDetect = 1.2f; c.suspicionDecay = 0.2f; c.investigateThreshold = 0.35f;
                c.hearing = 1.4f; c.hearingThreshold = 0.1f; c.noiseSuspicion = 0.35f;
                c.patrolSpeed = 1.3f; c.investigateSpeed = 2.2f; c.chaseSpeed = 4.0f; c.waitAtPoint = 2f;
                c.loseSightTime = 3f; c.searchDuration = 10f; c.searchRadius = 6f; c.captureDistance = 1.3f;
                c.alertRadius = 0f; c.torch = true; c.torchColor = new Color(1f, 0.78f, 0.45f); c.idleSoundInterval = 2.2f;
            });
            GuardAI kazanci = Guard("Kazanci", f, new Vector3(-12f, 0, -12f), 90f, kazanciCfg,
                new[] { new Vector3(-12f, 0, -12f), new Vector3(9.5f, 0, -12f), new Vector3(11f, 0, -26.5f), new Vector3(0f, 0, -21.5f), new Vector3(-10f, 0, -27.5f) },
                M["M_Suit_Kazanci"]);
            kazanci.transform.localScale = Vector3.one * 1.12f;
            kazanci.SetIdleSound(A["SFX_KazanciServo"]);
            Box("HeadLamp", kazanci.transform, new Vector3(0f, 1.72f, 0.16f), new Vector3(0.22f, 0.12f, 0.08f), M["M_Sodium"], false).GetComponent<Collider>().enabled = false;

            // ---------------- the grid ----------------
            g1.lamp = genLampsPanel[0]; g2.lamp = genLampsPanel[1]; g3.lamp = genLampsPanel[2];
            Transform gridRoot = Group("PowerGrid", f).transform;
            AudioSource gridAudio = panel.gameObject.AddComponent<AudioSource>();
            gridAudio.spatialBlend = 1f; gridAudio.playOnAwake = false; gridAudio.minDistance = 3f; gridAudio.maxDistance = 45f;
            var grid = gridRoot.gameObject.AddComponent<PowerGrid>();
            grid.Configure(new[] { g1, g2, g3 }, consumers, switchedLights.ToArray(), fixtures.ToArray(), M["M_Sodium"], M["M_SodiumOff"],
                door, steam, readout, M["M_LampGreen"], M["M_IndOff"], M["M_LampRed"], panel, breaker, new[] { kazanci }, gridAudio,
                A["SFX_Switch"], A["SFX_Overload"], A["SFX_PowerDown"], A["SFX_PowerUp"], A["SFX_CrankSync"]);
            kazanci.gameObject.AddComponent<MechanicBehaviour>().Configure(grid, Spot("Kazanci_RepairSpot", f, new Vector3(12.5f, 0, -2f), 90f));
            for (int i = 0; i < 4; i++) switches[i].gameObject.AddComponent<PowerSwitch>().Configure(grid, i, switches[i].Find("Handle"));
            breaker.gameObject.AddComponent<MainBreaker>().Configure(grid, bHandle);
            crankRoot.gameObject.AddComponent<GeneratorCrank>().Configure(grid, crank);
        }

        // =====================================================================================
        //  FLOOR 3 — THE WARD ("Koğuş")
        //  Layout (local, +z = north, shaft at the origin):
        //    vestibule (spawn)  x -5..5,       z -9.8..-3.4  → east door: guard post, west door (locked): maintenance room
        //    guard post         x 5.2..11,     z -9.8..-3.4  → the night guard (bored until someone reports)
        //    maintenance room   x -11..-5.4,   z -9.8..-3.4  → elevator lock lever; reached only through the tunnel
        //    corridor           x -2.5..2.5,   z -24..-9.8
        //    ward (west)        x -16..-2.5,   z -24..-9.8   → bunks, lockers, Kaan
        //    dining (east)      x 2.5..16,     z -24..-9.8   → three tables, key hooks, Mara
        //    laundry (south)    x -8..8,       z -34..-24.4  → washers, dryers, Defne, tunnel grate (west wall)
        //    tunnel             1.2 m wide, 1.35 m high: laundry → west → north → east into the maintenance room
        // =====================================================================================
        private static void BuildFloor3(Transform f, ContentFactory.Content content)
        {
            float o = ShaftHalf + WallT;
            const float H = 4f, VesH = 4.5f, SmallH = 3.2f, TunH = 1.35f;
            Transform geo = Group("Geometry", f).transform;
            Transform props = Group("Props", f).transform;
            Transform lights = Group("Lights", f).transform;
            Transform npcs = Group("NPCs", f).transform;
            Material wall = M["M_WarmWall"], dark = M["ConcreteDark"], floorMat = M["Floor"], conc = M["Concrete"];
            Color warm = new Color(1f, 0.8f, 0.5f), softRed = new Color(1f, 0.35f, 0.3f);
            var blockers = (LayerMask)(1 << LayerEnvironment);

            // ---- slabs ----
            BoxMinMax("Floor", geo, new Vector3(-20.2f, -0.4f, -34.4f), new Vector3(16.4f, 0, -o), floorMat);
            BoxMinMax("Ceiling_Main", geo, new Vector3(-16.4f, H, -34.4f), new Vector3(16.4f, H + 0.4f, -9.8f), dark);
            BoxMinMax("Ceiling_Ves", geo, new Vector3(-5.2f, VesH, -9.8f), new Vector3(5.2f, VesH + 0.4f, -o), dark);
            BoxMinMax("Ceiling_Guard", geo, new Vector3(5.2f, SmallH, -9.8f), new Vector3(11.4f, SmallH + 0.4f, -3.4f), dark);
            BoxMinMax("Ceiling_Maint", geo, new Vector3(-11.4f, SmallH, -9.8f), new Vector3(-5.2f, SmallH + 0.4f, -3.4f), dark);

            // ---- vestibule ----
            BoxMinMax("Ves_N_W", geo, new Vector3(-5.2f, 0, -3.6f), new Vector3(-o, VesH, -3.4f), wall);
            BoxMinMax("Ves_N_E", geo, new Vector3(o, 0, -3.6f), new Vector3(5.2f, VesH, -3.4f), wall);
            BoxMinMax("Ves_W_S", geo, new Vector3(-5.4f, 0, -9.8f), new Vector3(-5.2f, VesH, -7.2f), wall);
            BoxMinMax("Ves_W_N", geo, new Vector3(-5.4f, 0, -5.4f), new Vector3(-5.2f, VesH, -3.4f), wall);
            BoxMinMax("Ves_W_L", geo, new Vector3(-5.4f, 2.8f, -7.2f), new Vector3(-5.2f, VesH, -5.4f), wall);
            BoxMinMax("Ves_E_S", geo, new Vector3(5f, 0, -9.8f), new Vector3(5.2f, VesH, -7.2f), wall);
            BoxMinMax("Ves_E_N", geo, new Vector3(5f, 0, -5.4f), new Vector3(5.2f, VesH, -3.4f), wall);
            BoxMinMax("Ves_E_L", geo, new Vector3(5f, 2.8f, -7.2f), new Vector3(5.2f, VesH, -5.4f), wall);
            BoxMinMax("Ves_S_W", geo, new Vector3(-5.2f, 0, -10.2f), new Vector3(-2.9f, VesH, -9.8f), wall);
            BoxMinMax("Ves_S_E", geo, new Vector3(2.9f, 0, -10.2f), new Vector3(5.2f, VesH, -9.8f), wall);
            BoxMinMax("Ves_S_L", geo, new Vector3(-2.5f, H, -10.2f), new Vector3(2.5f, VesH, -9.8f), wall);
            WorldText(f, "Sign_Floor", "KAT 3 — KOĞUŞ", new Vector3(0, 3.7f, -3.65f), 0f, 4.5f, warm * 1.1f);
            SpotLight("Ves_Lamp", lights, new Vector3(0, VesH - 0.3f, -6.5f), new Vector3(90, 0, 0), warm, 45f, 9f, 120f, false);
            BoxMinMax("Ves_Fixture", props, new Vector3(-0.8f, VesH - 0.05f, -7f), new Vector3(0.8f, VesH, -6f), M["M_LightPanel"], false);

            // ---- guard post (east) ----
            BoxMinMax("Guard_E", geo, new Vector3(11f, 0, -9.8f), new Vector3(11.4f, SmallH, -3.4f), conc);
            BoxMinMax("Guard_N", geo, new Vector3(5.2f, 0, -3.8f), new Vector3(11f, SmallH, -3.4f), conc);
            Model("SM_Table", props, new Vector3(9.4f, 0, -7.6f), 90f);
            Model("SM_Chair", props, new Vector3(8.6f, 0, -7.6f), 90f);
            Model("SM_Cabinet", props, new Vector3(10.5f, 0, -4.2f), 270f);
            PointLight("Guard_Lamp", lights, new Vector3(8.2f, SmallH - 0.4f, -6.5f), softRed, 3f, 6f);
            WorldText(f, "Sign_Guard", "NÖBET", new Vector3(4.95f, 3.1f, -6.3f), 90f, 2.2f, softRed);
            BoxMinMax("DropBox", props, new Vector3(4.75f, 1.1f, -8.6f), new Vector3(5.0f, 1.6f, -8.0f), M["M_Steel"]);
            WorldText(f, "Sign_DropBox", "İHBAR", new Vector3(4.72f, 1.8f, -8.3f), 90f, 1.2f, Palette.Paper);

            // ---- maintenance room (west) — reached only through the tunnel ----
            BoxMinMax("Maint_N", geo, new Vector3(-11.4f, 0, -3.8f), new Vector3(-5.2f, SmallH, -3.4f), conc);
            BoxMinMax("Maint_W_S", geo, new Vector3(-11.4f, 0, -9.8f), new Vector3(-11f, SmallH, -6.6f), conc);
            BoxMinMax("Maint_W_N", geo, new Vector3(-11.4f, 0, -5.4f), new Vector3(-11f, SmallH, -3.8f), conc);
            BoxMinMax("Maint_W_L", geo, new Vector3(-11.4f, TunH, -6.6f), new Vector3(-11f, SmallH, -5.4f), conc);
            Model("SM_Pipe", props, new Vector3(-8f, 2.7f, -4.1f), 90f);
            PointLight("Maint_Lamp", lights, new Vector3(-8.2f, SmallH - 0.4f, -6.5f), new Color(0.75f, 0.85f, 1f), 2.6f, 6f);
            Transform lever = Group("ElevatorLockLever", f, new Vector3(-8.2f, 1.3f, -3.9f)).transform;
            lever.localRotation = Quaternion.Euler(0, -90f, 0);   // local -x faces south, into the room
            Box("Plate", lever, new Vector3(0.05f, 0, 0), new Vector3(0.08f, 1.1f, 0.8f), M["M_Amber"], false);
            Box("PlateFace", lever, new Vector3(0.0f, 0, 0), new Vector3(0.02f, 0.95f, 0.65f), M["M_GenPaint"], false);
            SpotLight("Lever_Lamp", lights, new Vector3(-8.2f, SmallH - 0.3f, -5f), new Vector3(60, 0, 0), new Color(1f, 0.85f, 0.6f), 25f, 5f, 70f, false);
            Transform handle = Group("Handle", lever, new Vector3(-0.05f, 0.2f, 0)).transform;
            Box("Arm", handle, new Vector3(-0.2f, 0, 0), new Vector3(0.4f, 0.07f, 0.07f), M["M_Steel"], false);
            Box("Grip", handle, new Vector3(-0.4f, 0, 0), new Vector3(0.08f, 0.08f, 0.3f), M["M_LampRed"], false);
            foreach (Collider c in lever.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            lever.gameObject.layer = LayerInteractable;
            var lcol = lever.gameObject.AddComponent<BoxCollider>(); lcol.isTrigger = true; lcol.size = new Vector3(0.9f, 1.1f, 0.9f); lcol.center = new Vector3(-0.3f, 0, 0);
            lever.gameObject.AddComponent<KeepDynamic>();
            AudioSource leverAudio = lever.gameObject.AddComponent<AudioSource>();
            leverAudio.spatialBlend = 1f; leverAudio.playOnAwake = false; leverAudio.minDistance = 2f; leverAudio.maxDistance = 20f;
            lever.gameObject.AddComponent<FlagLever>().Configure(ContentFactory.F3ElevatorOpen, "Asansör kilidini aç", "Asansör kilidi açık",
                "Bir yerlerde bir kilit boşaldı. Asansör serbest.", handle, leverAudio, A["SFX_PowerUp"]);
            WorldText(f, "Sign_Lever", "ASANSÖR BAKIM KİLİDİ", new Vector3(-8.2f, 2.3f, -3.85f), 0f, 1.6f, Palette.Paper);
            // Door from the maintenance room to the vestibule: opens once the elevator is unlocked.
            GameObject maintDoor = Group("MaintDoor", f, new Vector3(-5.3f, 0, -6.3f));
            GameObject mdPanel = Box("Panel", maintDoor.transform, new Vector3(0, 1.4f, 0), new Vector3(0.12f, 2.8f, 1.75f), M["M_Steel"], false);
            AudioSource mdAudio = maintDoor.AddComponent<AudioSource>();
            mdAudio.spatialBlend = 1f; mdAudio.playOnAwake = false; mdAudio.minDistance = 2f; mdAudio.maxDistance = 15f;
            var mdDoor = maintDoor.AddComponent<SlidingDoor>();
            mdDoor.Configure(mdPanel.transform, new Vector3(0, 0, 1.8f), mdAudio, A["SFX_DoorSlide"], null, null);
            var mdReact = maintDoor.AddComponent<FlagReaction>();
            mdReact.Configure(ContentFactory.F3ElevatorOpen);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(mdReact.OnSet, mdDoor.Open);

            // ---- corridor walls (doors into ward and dining at z -14..-12) ----
            foreach (float x in new[] { -2.5f, 2.5f })
            {
                float a = x < 0 ? x - 0.4f : x, b = x < 0 ? x : x + 0.4f;
                BoxMinMax("Cor_Wall_S" + x, geo, new Vector3(a, 0, -24.4f), new Vector3(b, H, -14f), wall);
                BoxMinMax("Cor_Wall_N" + x, geo, new Vector3(a, 0, -12f), new Vector3(b, H, -9.8f), wall);
                BoxMinMax("Cor_Wall_L" + x, geo, new Vector3(a, 2.7f, -14f), new Vector3(b, H, -12f), wall);
            }
            SpotLight("Cor_Lamp_1", lights, new Vector3(0, H - 0.3f, -13f), new Vector3(90, 0, 0), warm, 30f, 7f, 110f, false);
            SpotLight("Cor_Lamp_2", lights, new Vector3(0, H - 0.3f, -20.5f), new Vector3(90, 0, 0), warm, 30f, 7f, 110f, false);
            WorldText(f, "Sign_Ward", "KOĞUŞ 3", new Vector3(-2.05f, 3.1f, -13f), -90f, 2f, warm);
            WorldText(f, "Sign_Dining", "YEMEKHANE", new Vector3(2.05f, 3.1f, -13f), 90f, 2f, warm);
            WorldText(f, "Sign_Laundry", "ÇAMAŞIRHANE", new Vector3(0f, 3.3f, -23.9f), 180f, 2f, warm);
            // Roster on the corridor's west wall, by the ward door.
            BoxMinMax("RosterBoard", props, new Vector3(-2.5f, 1.2f, -17.2f), new Vector3(-2.46f, 2.1f, -16.2f), M["M_Paper"]);
            Inspect(f, "Roster_Interact", new Vector3(-2.1f, 1.6f, -16.7f), new Vector3(0.6f, 1.0f, 1.2f), "Listeyi oku",
                "KOĞUŞ LİSTESİ", content.roster.description, content.roster, "F3_READ_ROSTER");

            // ---------------- ward (west) ----------------
            BoxMinMax("Ward_W", geo, new Vector3(-16.4f, 0, -24.4f), new Vector3(-16f, H, -9.8f), wall);
            BoxMinMax("Ward_N", geo, new Vector3(-16.4f, 0, -10.2f), new Vector3(-5.2f, H, -9.8f), wall);
            BoxMinMax("Ward_S", geo, new Vector3(-16.4f, 0, -24.4f), new Vector3(-2.9f, H, -24f), wall);
            foreach (var (pos, yaw) in new[] { (new Vector3(-14.8f, 0, -13.2f), 90f), (new Vector3(-14.8f, 0, -16.4f), 90f), (new Vector3(-14.8f, 0, -19.6f), 90f),
                                               (new Vector3(-11.8f, 0, -22.8f), 0f), (new Vector3(-8.2f, 0, -22.8f), 0f) })
            {
                Model("SM_Bed", props, pos, yaw);
                Model("SM_Bed", props, pos + Vector3.up * 1.25f, yaw);   // bunk
                BoxMinMax("BunkPost", props, pos + new Vector3(-0.08f, 0, -0.08f), pos + new Vector3(0.08f, 1.3f, 0.08f), M["M_Steel"]);
            }
            BoxMinMax("Blanket_1", props, new Vector3(-15.6f, 0.62f, -14f), new Vector3(-14.2f, 0.7f, -12.4f), M["M_Blanket"]);
            BoxMinMax("Blanket_2", props, new Vector3(-15.6f, 1.87f, -20.4f), new Vector3(-14.2f, 1.95f, -18.8f), M["M_BlanketBlue"]);
            BoxMinMax("Blanket_3", props, new Vector3(-12.6f, 0.62f, -23.6f), new Vector3(-11f, 0.7f, -22.2f), M["M_BlanketBlue"]);
            BoxMinMax("Rug", geo, new Vector3(-12f, 0, -18.5f), new Vector3(-7f, 0.01f, -15f), M["M_Blanket"]);
            Model("SM_Table", props, new Vector3(-9.5f, 0, -17f), 0f);
            Model("SM_Chair", props, new Vector3(-10.4f, 0, -17f), 90f);
            Model("SM_Chair", props, new Vector3(-8.6f, 0, -17f), 270f);
            BoxMinMax("Cards", props, new Vector3(-9.8f, 0.765f, -17.2f), new Vector3(-9.4f, 0.78f, -16.9f), M["M_Paper"]);
            SpotLight("Ward_Lamp_1", lights, new Vector3(-12f, H - 0.3f, -14f), new Vector3(90, 0, 0), warm, 45f, 8f, 120f, true);
            SpotLight("Ward_Lamp_2", lights, new Vector3(-6.5f, H - 0.3f, -14f), new Vector3(90, 0, 0), warm, 40f, 8f, 120f, false);
            SpotLight("Ward_Lamp_3", lights, new Vector3(-9.5f, H - 0.3f, -20.5f), new Vector3(90, 0, 0), warm, 40f, 8f, 120f, false);
            PointLight("Ward_Fill", lights, new Vector3(-9.5f, 2.6f, -17f), warm, 3f, 12f);
            AmbientLoop(f, "Ward_Murmur", new Vector3(-9f, 2f, -17f), A["SFX_WardMurmur"], 0.35f, 14f);

            // Lockers along the north wall: Mara, Yusuf, Defne, Ece, Kaan.
            string[] lockerNames = { "MARA", "YUSUF", "DEFNE", "ECE", "KAAN" };
            for (int i = 0; i < lockerNames.Length; i++)
            {
                float x = -14.6f + i * 1.25f;
                Transform lk = Group("Locker_" + lockerNames[i], f, new Vector3(x, 0, -10.1f)).transform;
                Box("Body", lk, new Vector3(0, 1f, -0.3f), new Vector3(1.1f, 2f, 0.6f), M["M_Locker"]);
                Transform hinge = Group("Hinge", lk, new Vector3(-0.53f, 1f, -0.62f)).transform;
                Box("Door", hinge, new Vector3(0.52f, 0, 0), new Vector3(1.04f, 1.9f, 0.04f), M["M_Locker"], false).GetComponent<Collider>().enabled = false;
                Box("Vent", hinge, new Vector3(0.52f, 0.7f, -0.025f), new Vector3(0.5f, 0.12f, 0.01f), M["M_Dark"], false).GetComponent<Collider>().enabled = false;
                WorldText(lk, "Name", lockerNames[i], new Vector3(0, 1.55f, -0.66f), 0f, 1.1f, Palette.Paper);
                string owner = lockerNames[i];
                if (owner == "YUSUF" || owner == "ECE") continue;   // padlocked: owners are in the infirmary
                lk.gameObject.layer = LayerInteractable;
                var col = lk.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0, 1f, -0.7f); col.size = new Vector3(1f, 1.6f, 0.6f);
                hinge.gameObject.AddComponent<KeepDynamic>();
                AudioSource la = lk.gameObject.AddComponent<AudioSource>();
                la.spatialBlend = 1f; la.playOnAwake = false; la.minDistance = 2f; la.maxDistance = 16f;
                var search = lk.gameObject.AddComponent<SuspiciousSearch>();
                if (owner == "KAAN")
                    search.Configure("Kaan'ın dolabını aç", "KAAN'IN DOLABI", content.kaanLetter.description, content.kaanLetter, "F3_SEARCHED_KAAN",
                        owner, "Kaan'ın dolabını karıştırırken", hinge, la, A["SFX_Locker"]);
                else if (owner == "MARA")
                    search.Configure("Mara'nın dolabını aç", "MARA'NIN DOLABI",
                        "Yukarıdan kalma bir kayıt bileziği: <b>17</b>. Altında katlanmış bir kâğıt; üstünde tek bir tarih yazılı, üzeri sertçe karalanmış.",
                        null, "F3_SEARCHED_MARA", owner, "Mara'nın dolabını karıştırırken", hinge, la, A["SFX_Locker"]);
                else
                    search.Configure("Defne'nin dolabını aç", "DEFNE'NİN DOLABI",
                        "Çamaşırhane önlüğü, bir tarak, boş bir fotoğraf çerçevesi. Çerçevenin içi boş.",
                        null, "F3_SEARCHED_DEFNE", owner, "Defne'nin dolabını karıştırırken", hinge, la, A["SFX_Locker"]);
            }
            for (int i = 1; i <= 2; i++)
            {
                float x = -14.6f + (i == 1 ? 1 : 3) * 1.25f;
                Box("Padlock", props, new Vector3(x + 0.35f, 1.05f, -10.75f), new Vector3(0.1f, 0.14f, 0.06f), M["M_Brass"], false).GetComponent<Collider>().enabled = false;
            }

            // ---------------- dining (east) ----------------
            BoxMinMax("Din_E", geo, new Vector3(16f, 0, -24.4f), new Vector3(16.4f, H, -9.8f), wall);
            BoxMinMax("Din_N", geo, new Vector3(5.2f, 0, -10.2f), new Vector3(16.4f, H, -9.8f), wall);
            BoxMinMax("Din_S", geo, new Vector3(2.9f, 0, -24.4f), new Vector3(16.4f, H, -24f), wall);
            BoxMinMax("Counter", props, new Vector3(5f, 0, -23.9f), new Vector3(14f, 1f, -22.9f), M["M_Steel"]);
            BoxMinMax("Pots", props, new Vector3(6f, 1f, -23.7f), new Vector3(7f, 1.4f, -23.1f), M["M_Rust"]);
            Vector3[] tablePos = { new Vector3(5.4f, 0, -13f), new Vector3(9.5f, 0, -17f), new Vector3(13.2f, 0, -20.8f) };
            for (int i = 0; i < 3; i++)
            {
                Model("SM_Table", props, tablePos[i], 0f);
                Model("SM_Chair", props, tablePos[i] + new Vector3(-0.9f, 0, 0), 90f);
                Model("SM_Chair", props, tablePos[i] + new Vector3(0.9f, 0, 0), 270f);
                // A folded table card: readable from both sides.
                Box("TableCard_" + (i + 1), props, tablePos[i] + new Vector3(0, 0.9f, 0), new Vector3(0.62f, 0.22f, 0.04f), M["M_Paper"], false).GetComponent<Collider>().enabled = false;
                WorldText(props, "TableNo_" + (i + 1), "MASA " + (i + 1), tablePos[i] + new Vector3(0, 0.9f, -0.03f), 0f, 1.1f, M_TextDark);
                WorldText(props, "TableNoB_" + (i + 1), "MASA " + (i + 1), tablePos[i] + new Vector3(0, 0.9f, 0.03f), 180f, 1.1f, M_TextDark);
            }
            BoxMinMax("Tray_1", props, new Vector3(9.1f, 0.765f, -17.3f), new Vector3(9.6f, 0.79f, -16.9f), M["M_Steel"]);
            // Key hooks on the east wall, right behind table 3: hook 3 is empty.
            Transform hooks = Group("KeyHooks", f, new Vector3(15.95f, 1.7f, -20.8f)).transform;
            Box("Board", hooks, Vector3.zero, new Vector3(0.05f, 0.5f, 1.4f), M["M_Wood"], false);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.5f - i * 0.33f;
                Box("Hook_" + (i + 1), hooks, new Vector3(-0.06f, 0.05f, z), new Vector3(0.08f, 0.03f, 0.03f), M["M_Brass"], false).GetComponent<Collider>().enabled = false;
                if (i != 2) Box("Key_" + (i + 1), hooks, new Vector3(-0.07f, -0.07f, z), new Vector3(0.02f, 0.14f, 0.05f), M["M_Brass"], false).GetComponent<Collider>().enabled = false;
                WorldText(hooks, "HookNo_" + (i + 1), (i + 1).ToString(), new Vector3(-0.04f, 0.18f, z), 90f, 0.9f, M_TextDark);
            }
            // Seating chart on the north wall.
            BoxMinMax("SeatingBoard", props, new Vector3(8.6f, 1.3f, -9.82f), new Vector3(10.4f, 2.3f, -9.78f), M["M_Paper"]);
            Inspect(f, "Seating_Interact", new Vector3(9.5f, 1.8f, -10.3f), new Vector3(1.8f, 1.0f, 0.6f), "Oturma düzenini oku",
                "YEMEKHANE OTURMA DÜZENİ", content.seating.description, content.seating, "F3_READ_SEATING");
            // Defne's lost photo, sticking out from under the south end of table 1 (the table is one solid collider).
            BoxMinMax("Photo", props, new Vector3(5.45f, 0.005f, -14.0f), new Vector3(5.65f, 0.012f, -13.7f), M["M_Paper"]);
            Inspect(f, "Photo_Interact", new Vector3(5.55f, 0.2f, -14.0f), new Vector3(0.8f, 0.5f, 0.8f), "Yerdeki fotoğrafı al",
                "YIPRANMIŞ FOTOĞRAF", content.defnePhoto.description, content.defnePhoto, "F3_FOUND_PHOTO");
            SpotLight("Din_Lamp_1", lights, new Vector3(6f, H - 0.3f, -13.5f), new Vector3(90, 0, 0), warm, 45f, 8f, 120f, true);
            SpotLight("Din_Lamp_2", lights, new Vector3(10f, H - 0.3f, -17.5f), new Vector3(90, 0, 0), warm, 45f, 8f, 120f, false);
            SpotLight("Din_Lamp_3", lights, new Vector3(13f, H - 0.3f, -21.5f), new Vector3(90, 0, 0), warm, 40f, 8f, 120f, false);
            PointLight("Din_Exit", lights, new Vector3(15.7f, 3.2f, -11f), softRed, 1.6f, 5f);
            Box("ExitLamp", props, new Vector3(15.9f, 3.2f, -11f), new Vector3(0.1f, 0.2f, 0.4f), M["M_LampRed"], false).GetComponent<Collider>().enabled = false;
            PointLight("Din_Fill", lights, new Vector3(9.5f, 2.6f, -17f), warm, 3f, 12f);
            AmbientLoop(f, "Din_Murmur", new Vector3(10f, 2f, -17f), A["SFX_WardMurmur"], 0.25f, 14f);

            // ---------------- laundry (south) ----------------
            BoxMinMax("Lau_E", geo, new Vector3(8f, 0, -34.4f), new Vector3(8.4f, H, -24.4f), wall);
            BoxMinMax("Lau_S", geo, new Vector3(-8.4f, 0, -34.4f), new Vector3(8.4f, H, -34f), wall);
            BoxMinMax("Lau_W_S", geo, new Vector3(-8.4f, 0, -34f), new Vector3(-8f, H, -30.6f), wall);
            BoxMinMax("Lau_W_N", geo, new Vector3(-8.4f, 0, -29.4f), new Vector3(-8f, H, -24.4f), wall);
            BoxMinMax("Lau_W_L", geo, new Vector3(-8.4f, TunH, -30.6f), new Vector3(-8f, H, -29.4f), wall);
            for (int i = 0; i < 4; i++)
            {
                float x = -6.4f + i * 1.6f;
                BoxMinMax("Washer_" + i, props, new Vector3(x - 0.7f, 0, -34f), new Vector3(x + 0.7f, 1.1f, -32.9f), M["M_Linen"]);
                var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                drum.name = "WasherDoor"; drum.transform.SetParent(props, false);
                drum.transform.localPosition = new Vector3(x, 0.6f, -32.88f); drum.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                drum.transform.localScale = new Vector3(0.7f, 0.02f, 0.7f);
                drum.GetComponent<Renderer>().sharedMaterial = M["M_GlassPanel"]; Object.DestroyImmediate(drum.GetComponent<Collider>());
            }
            AmbientLoop(f, "Washers", new Vector3(-3f, 0.8f, -33f), A["SFX_Washer"], 0.4f, 12f);
            float[] dryerZ = { -26.6f, -29.4f, -32.2f };
            for (int i = 0; i < 3; i++)
            {
                BoxMinMax("Dryer_" + (i + 1), props, new Vector3(6.8f, 0, dryerZ[i] - 1.2f), new Vector3(8f, 1.8f, dryerZ[i] + 1.2f), M["M_Linen"]);
                var dd = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                dd.name = "DryerDoor"; dd.transform.SetParent(props, false);
                dd.transform.localPosition = new Vector3(6.78f, 1.05f, dryerZ[i]); dd.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                dd.transform.localScale = new Vector3(0.9f, 0.02f, 0.9f);
                dd.GetComponent<Renderer>().sharedMaterial = M["M_Dark"]; Object.DestroyImmediate(dd.GetComponent<Collider>());
                WorldText(props, "DryerNo_" + (i + 1), "KURUTUCU " + (i + 1), new Vector3(6.77f, 1.65f, dryerZ[i]), 90f, 1.1f, M_TextDark);
            }
            // Dryer 2's lint trap hides the hook-3 key.
            Transform lint = Group("Dryer2_Lint", f, new Vector3(6.75f, 0.35f, -29.4f)).transform;
            Box("LintTrap", lint, Vector3.zero, new Vector3(0.04f, 0.12f, 0.8f), M["M_Steel"], false).GetComponent<Collider>().enabled = false;
            lint.gameObject.layer = LayerInteractable;
            var lintCol = lint.gameObject.AddComponent<BoxCollider>(); lintCol.isTrigger = true; lintCol.size = new Vector3(0.8f, 0.8f, 1.2f); lintCol.center = new Vector3(-0.3f, 0.2f, 0);
            AudioSource lintAudio = lint.gameObject.AddComponent<AudioSource>();
            lintAudio.spatialBlend = 1f; lintAudio.playOnAwake = false; lintAudio.minDistance = 2f; lintAudio.maxDistance = 14f;
            lint.gameObject.AddComponent<SuspiciousSearch>().Configure("Kurutucu 2'nin filtresini kurcala", "KURUTUCU 2 — TÜY FİLTRESİ",
                content.hookKey.description, content.hookKey, "F3_FOUND_KEY", "", "kurutucuyu kurcalarken", null, lintAudio, A["SFX_Locker"]);
            Model("SM_Table", props, new Vector3(2.8f, 0, -29.4f), 90f);
            BoxMinMax("Linen_Stack", props, new Vector3(2.4f, 0.765f, -29.9f), new Vector3(3.2f, 1.05f, -29.1f), M["M_Linen"]);
            BoxMinMax("Basket", props, new Vector3(-5f, 0, -27f), new Vector3(-4f, 0.6f, -26f), M["M_Wood"]);
            // Shift log on the corridor-side end of the laundry's north wall.
            BoxMinMax("ShiftLog", props, new Vector3(-6.4f, 1.3f, -24.42f), new Vector3(-5.6f, 2.0f, -24.38f), M["M_Paper"]);
            Inspect(f, "ShiftLog_Interact", new Vector3(-6f, 1.65f, -24.9f), new Vector3(1.0f, 0.9f, 0.6f), "Vardiya defterini oku",
                "ÇAMAŞIRHANE VARDİYA DEFTERİ", content.laundryLog.description, content.laundryLog, "F3_READ_SHIFTS");
            PointLight("Lau_Fill", lights, new Vector3(0f, 2.6f, -29f), warm, 2.6f, 11f);
            SpotLight("Lau_Lamp_1", lights, new Vector3(-3f, H - 0.3f, -29f), new Vector3(90, 0, 0), warm, 40f, 8f, 120f, false);
            SpotLight("Lau_Lamp_2", lights, new Vector3(4f, H - 0.3f, -29f), new Vector3(90, 0, 0), warm, 40f, 8f, 120f, false);

            // Tunnel grate on the laundry's west wall: lifts once Kaan is spared.
            GameObject grate = Group("TunnelGrate", f, new Vector3(-8.05f, 0, -30f));
            GameObject grPanel = Box("Panel", grate.transform, new Vector3(0.1f, 0.66f, 0), new Vector3(0.06f, 1.32f, 1.2f), M["M_Grate"], false);
            AudioSource grAudio = grate.AddComponent<AudioSource>();
            grAudio.spatialBlend = 1f; grAudio.playOnAwake = false; grAudio.minDistance = 2f; grAudio.maxDistance = 14f;
            var grDoor = grate.AddComponent<SlidingDoor>();
            grDoor.Configure(grPanel.transform, new Vector3(0, 1.3f, 0), grAudio, A["SFX_Locker"], null, null);
            var grReact = grate.AddComponent<FlagReaction>();
            grReact.Configure(ContentFactory.F3Spared);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(grReact.OnSet, grDoor.Open);

            // ---------------- tunnel ----------------
            Material tun = M["ConcreteDark"];
            // A: west from the laundry
            BoxMinMax("Tun_A_N", geo, new Vector3(-18.6f, 0, -29.4f), new Vector3(-8.4f, TunH, -29.2f), tun);
            BoxMinMax("Tun_A_S", geo, new Vector3(-19.8f, 0, -30.8f), new Vector3(-8.4f, TunH, -30.6f), tun);
            BoxMinMax("Tun_A_C", geo, new Vector3(-19.8f, TunH, -30.8f), new Vector3(-8.4f, TunH + 0.2f, -29.2f), tun);
            // B: north along the ward's west side
            BoxMinMax("Tun_B_W", geo, new Vector3(-20f, 0, -30.8f), new Vector3(-19.8f, TunH, -5.2f), tun);
            BoxMinMax("Tun_B_E", geo, new Vector3(-18.6f, 0, -29.2f), new Vector3(-18.4f, TunH, -6.6f), tun);
            BoxMinMax("Tun_B_C", geo, new Vector3(-19.8f, TunH, -29.2f), new Vector3(-18.6f, TunH + 0.2f, -5.4f), tun);
            // C: east into the maintenance room
            BoxMinMax("Tun_C_N", geo, new Vector3(-20f, 0, -5.4f), new Vector3(-11.4f, TunH, -5.2f), tun);
            BoxMinMax("Tun_C_S", geo, new Vector3(-18.4f, 0, -6.8f), new Vector3(-11.4f, TunH, -6.6f), tun);
            BoxMinMax("Tun_C_C", geo, new Vector3(-18.6f, TunH, -6.8f), new Vector3(-11.4f, TunH + 0.2f, -5.2f), tun);
            foreach (Vector3 p in new[] { new Vector3(-14f, 1.1f, -30f), new Vector3(-19.2f, 1.1f, -22f), new Vector3(-19.2f, 1.1f, -13f), new Vector3(-15f, 1.1f, -6f) })
            {
                PointLight("TunnelBulb", lights, p, new Color(1f, 0.7f, 0.4f), 0.9f, 3.5f);
                Box("Bulb", props, p + Vector3.up * 0.15f, new Vector3(0.08f, 0.08f, 0.08f), M["M_Amber"], false).GetComponent<Collider>().enabled = false;
            }
            WorldText(f, "Sign_Tunnel", "41 BURADAN GEÇTİ", new Vector3(-19.75f, 0.8f, -18f), -90f, 1.1f, new Color(0.9f, 0.85f, 0.7f));

            // ---------------- the night guard ----------------
            GuardConfig nightCfg = GuardAsset("Guard_Nobetci", c =>
            {
                c.displayName = "Nöbetçi";
                c.viewDistance = 11f; c.viewAngle = 60f; c.peripheralDistance = 1.2f; c.crouchVisibility = 0.6f;
                c.secondsToDetect = 1.0f; c.suspicionDecay = 0.25f; c.investigateThreshold = 0.35f;
                c.hearing = 0.6f; c.hearingThreshold = 0.25f; c.noiseSuspicion = 0.2f;
                c.patrolSpeed = 1.1f; c.investigateSpeed = 2.6f; c.chaseSpeed = 4.2f; c.waitAtPoint = 6f;
                c.loseSightTime = 3f; c.searchDuration = 12f; c.searchRadius = 5f; c.captureDistance = 1.3f;
                c.alertRadius = 0f; c.torch = true; c.torchColor = new Color(1f, 0.9f, 0.7f); c.idleSoundInterval = 0f;
            });
            GuardAI nightGuard = Guard("Nobetci", f, new Vector3(8.4f, 0, -6.4f), 270f, nightCfg,
                new[] { new Vector3(8.4f, 0, -6.4f), new Vector3(9.6f, 0, -4.6f) }, M["M_Suit_Guard"]);

            // ---------------- inmates ----------------
            WardWitness Inmate(string goName, string id, string display, Vector3 pos, float yaw, Material suit, float scale, float slouch,
                               List<ConditionalDialogue> talks, float viewDist, float viewAngle, float sweep, float period)
            {
                GameObject npc = Character(goName, npcs, pos, yaw, suit, scale, slouch);
                AddNpcBody(npc, false);
                var talk = npc.AddComponent<NPCDialogue>();
                talk.Configure(display, npc.transform.Find("TalkPoint"));
                talk.Conversations.AddRange(talks);
                var w = npc.AddComponent<WardWitness>();
                w.Configure(id, display, npc.transform.Find("TalkPoint"), viewDist, viewAngle, sweep, period, blockers);
                return w;
            }
            WardWitness mara = Inmate("NPC_Mara_F3", "MARA", "Mara", new Vector3(9.5f, 0, -15.7f), 180f, M["M_Suit"], 0.95f, 8f, content.mara3, 8f, 60f, 0f, 1f);
            WardWitness defne = Inmate("NPC_Defne", "DEFNE", "Defne", new Vector3(1.7f, 0, -29.4f), 90f, M["M_Suit_Defne"], 0.93f, 6f, content.defne, 9f, 50f, 80f, 12f);
            WardWitness kaan = Inmate("NPC_Kaan", "KAAN", "Kaan", new Vector3(-6.6f, 0, -16.2f), -30f, M["M_Suit_Kaan"], 1.02f, 10f, content.kaan, 10f, 55f, 65f, 10f);
            nightGuard.gameObject.AddComponent<InformedGuard>().Configure(kaan);
            // Handed over: the guard takes Kaan away.
            var gone = kaan.gameObject.AddComponent<FlagReaction>();
            gone.Configure(ContentFactory.F3HandedOver);
            UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(gone.OnSet, kaan.gameObject.SetActive, false);

            // ---------------- the watch ----------------
            Transform watchRoot = Group("WardWatch", f, new Vector3(0, 3.5f, -17f)).transform;
            AudioSource pa = watchRoot.gameObject.AddComponent<AudioSource>();
            pa.spatialBlend = 0.3f; pa.playOnAwake = false; pa.volume = 0.9f;
            watchRoot.gameObject.AddComponent<WardWatch>().Configure(new[] { mara, defne, kaan }, "KAAN", nightGuard, pa, A["SFX_PAChime"]);
        }

        private static Color M_TextDark => new Color(0.18f, 0.16f, 0.14f);

        private static void AmbientLoop(Transform parent, string name, Vector3 pos, AudioClip clip, float volume, float maxDistance)
        {
            GameObject go = Group(name, parent, pos);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip; src.loop = true; src.playOnAwake = true; src.volume = volume;
            src.spatialBlend = 1f; src.minDistance = 2.5f; src.maxDistance = maxDistance; src.rolloffMode = AudioRolloffMode.Linear;
        }

        // =====================================================================================
        //  FLOOR 2 — ARCHIVE & SECURITY ("Arşiv ve Güvenlik")
        //  vestibule + checkpoint  x -5..5,    z -12..-3.4
        //  archive hall (maze)     x -18..18,  z -38..-12   shelf rows at z -16.5, -22, -27.5, -33
        //  interrogation room      x -26..-18, z -30..-19   (door at z -25.6..-23.6)
        //  Director's office       x 18..27,   z -30..-19   (door opened by the access terminal)
        // =====================================================================================
        private static void BuildFloor2(Transform f, ContentFactory.Content content)
        {
            float o = ShaftHalf + WallT;
            const float VesH = 4.5f, H = 5f, RoomH = 3.4f;
            Transform geo = Group("Geometry", f).transform;
            Transform props = Group("Props", f).transform;
            Transform lights = Group("Lights", f).transform;
            Material wall = M["Concrete"], dark = M["ConcreteDark"], floorMat = M["Floor"];
            Color red = new Color(1f, 0.16f, 0.1f), cold = new Color(0.6f, 0.72f, 1f), paper = Palette.Paper;

            // ---- slabs ----
            BoxMinMax("Floor", geo, new Vector3(-26.4f, -0.4f, -38.4f), new Vector3(27.4f, 0, -o), floorMat);
            BoxMinMax("Ceiling_Ves", geo, new Vector3(-5.4f, VesH, -12f), new Vector3(5.4f, VesH + 0.4f, -o), dark);
            BoxMinMax("Ceiling_Hall", geo, new Vector3(-18.4f, H, -38.4f), new Vector3(18.4f, H + 0.4f, -12f), dark);
            BoxMinMax("Ceiling_Int", geo, new Vector3(-26.4f, RoomH, -30.4f), new Vector3(-18.4f, RoomH + 0.4f, -18.6f), dark);
            BoxMinMax("Ceiling_Off", geo, new Vector3(18.4f, RoomH, -30.4f), new Vector3(27.4f, RoomH + 0.4f, -18.6f), dark);

            // ---- vestibule & security checkpoint ----
            BoxMinMax("Ves_W", geo, new Vector3(-5.4f, 0, -12f), new Vector3(-5f, VesH, -o), wall);
            BoxMinMax("Ves_E", geo, new Vector3(5f, 0, -12f), new Vector3(5.4f, VesH, -o), wall);
            BoxMinMax("Ves_N_W", geo, new Vector3(-5f, 0, -3.8f), new Vector3(-o, VesH, -3.4f), wall);
            BoxMinMax("Ves_N_E", geo, new Vector3(o, 0, -3.8f), new Vector3(5f, VesH, -3.4f), wall);
            BoxMinMax("Hall_N_W", geo, new Vector3(-18.4f, 0, -12.4f), new Vector3(-1.4f, H, -12f), wall);
            BoxMinMax("Hall_N_E", geo, new Vector3(1.4f, 0, -12.4f), new Vector3(18.4f, H, -12f), wall);
            BoxMinMax("Hall_N_L", geo, new Vector3(-1.4f, 3f, -12.4f), new Vector3(1.4f, H, -12f), wall);
            WorldText(f, "Sign_Floor", "KAT 2 — ARŞİV VE GÜVENLİK", new Vector3(0, 3.8f, -3.85f), 0f, 4f, new Color(1f, 0.45f, 0.4f));
            WorldText(f, "Sign_Archive", "ARŞİV — YETKİSİZ GİRİŞ YASAK", new Vector3(0, 3.6f, -11.95f), 180f, 2.4f, new Color(1f, 0.45f, 0.4f));
            // booth: counter + glass, monitor, chair
            BoxMinMax("Booth_Counter", props, new Vector3(2.6f, 0, -9.4f), new Vector3(3.2f, 1.1f, -5.4f), M["M_Steel"]);
            BoxMinMax("Booth_Glass", props, new Vector3(2.85f, 1.1f, -9.4f), new Vector3(2.95f, 2.6f, -5.4f), M["M_GlassPanel"]);
            BoxMinMax("Booth_Desk", props, new Vector3(3.4f, 0, -8.4f), new Vector3(4.8f, 0.9f, -6f), M["M_Dark"]);
            BoxMinMax("Booth_Monitor", props, new Vector3(3.6f, 0.9f, -7.6f), new Vector3(3.7f, 1.4f, -6.9f), M["M_Monitor"]);
            Model("SM_Chair", props, new Vector3(4.2f, 0, -9f), 0f);
            // metal detector frame at the gate
            Box("Detector_L", props, new Vector3(-1.25f, 1.3f, -11.6f), new Vector3(0.2f, 2.6f, 0.4f), M["M_Steel"]);
            Box("Detector_R", props, new Vector3(1.25f, 1.3f, -11.6f), new Vector3(0.2f, 2.6f, 0.4f), M["M_Steel"]);
            Box("Detector_T", props, new Vector3(0f, 2.7f, -11.6f), new Vector3(2.7f, 0.2f, 0.4f), M["M_Steel"]);
            Object.DestroyImmediate(Box("Detector_Lamp", props, new Vector3(0f, 2.85f, -11.6f), new Vector3(0.3f, 0.1f, 0.2f), M["M_LampRed"], false).GetComponent<Collider>());
            // notice board
            BoxMinMax("NoticeBoard", props, new Vector3(-5f, 1.2f, -8.2f), new Vector3(-4.96f, 2.2f, -6.8f), M["M_Paper"]);
            Inspect(f, "Notice_Interact", new Vector3(-4.6f, 1.7f, -7.5f), new Vector3(0.7f, 1.0f, 1.4f), "Talimatı oku",
                "GÜVENLİK TALİMATI", content.f2Notice.description, content.f2Notice, "F2_READ_NOTICE");
            SpotLight("Ves_Lamp", lights, new Vector3(0, VesH - 0.3f, -6.5f), new Vector3(90, 0, 0), cold, 32f, 8f, 120f, false);
            RedBeacon(f, lights, "Ves_Beacon", new Vector3(0, VesH - 0.15f, -10f), red);

            // archive entry: progress flag + capture checkpoint
            GameObject entry = Group("ArchiveEntry", f, new Vector3(0, 1f, -13.6f));
            entry.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            var entryCol = entry.AddComponent<BoxCollider>(); entryCol.isTrigger = true; entryCol.size = new Vector3(4f, 2f, 1.6f);
            entry.AddComponent<FlagTriggerZone>().Configure(ContentFactory.F2InArchive);
            entry.AddComponent<Checkpoint>();

            // ---- archive hall walls ----
            foreach (float x in new[] { -18.2f, 18.2f })
            {
                string s = x < 0 ? "W" : "E";
                BoxMinMax($"Hall_{s}_S", geo, new Vector3(x - 0.2f, 0, -38.4f), new Vector3(x + 0.2f, H, -25.6f), wall);
                BoxMinMax($"Hall_{s}_N", geo, new Vector3(x - 0.2f, 0, -23.6f), new Vector3(x + 0.2f, H, -12f), wall);
                BoxMinMax($"Hall_{s}_L", geo, new Vector3(x - 0.2f, 2.8f, -25.6f), new Vector3(x + 0.2f, H, -23.6f), wall);
            }
            BoxMinMax("Hall_S", geo, new Vector3(-18.4f, 0, -38.4f), new Vector3(18.4f, H, -38f), wall);

            // ---- shelf maze ----
            const float ShelfH = 2.6f;
            void Shelf(float x0, float x1, float z)
            {
                BoxMinMax("Shelf", geo, new Vector3(x0, 0, z - 0.4f), new Vector3(x1, ShelfH, z + 0.4f), M["M_Dark"]);
                for (int k = 0; k < 3; k++)
                {
                    GameObject files = BoxMinMax("Files", props, new Vector3(x0 + 0.1f, 0.35f + k * 0.75f, z - 0.43f), new Vector3(x1 - 0.1f, 0.7f + k * 0.75f, z + 0.43f),
                        k == 1 ? M["M_Wood"] : M["M_Paper"]);
                    Object.DestroyImmediate(files.GetComponent<Collider>());
                }
            }
            foreach (float z in new[] { -16.5f, -27.5f }) { Shelf(-15f, -2.5f, z); Shelf(2.5f, 15f, z); }
            foreach (float z in new[] { -22f, -33f }) { Shelf(-18f, -9f, z); Shelf(-5f, 7f, z); Shelf(11f, 18f, z); }
            Model("SM_Cabinet", props, new Vector3(-17.4f, 0, -13f), 90f);
            Model("SM_Cabinet", props, new Vector3(17.4f, 0, -37.4f), 270f);
            Model("SM_Crate", props, new Vector3(-8f, 0, -37.2f), 20f);
            Model("SM_Crate", props, new Vector3(12.5f, 0, -13f), -10f);
            WorldText(f, "Sign_Row_A", "A — KABUL", new Vector3(-8f, 2.9f, -16.05f), 180f, 1.6f, paper);
            WorldText(f, "Sign_Row_D", "D — BUDAMA", new Vector3(1f, 2.9f, -32.55f), 180f, 1.6f, paper);
            foreach (float z in new[] { -19.2f, -24.7f, -30.2f, -35.5f })
                SpotLight("Hall_Lamp", lights, new Vector3(0, H - 0.3f, z), new Vector3(90, 0, 0), cold, 34f, 8f, 140f, false);
            RedBeacon(f, lights, "Hall_Beacon_W", new Vector3(-10f, H - 0.15f, -24.7f), red);
            RedBeacon(f, lights, "Hall_Beacon_E", new Vector3(10f, H - 0.15f, -30.2f), red);
            AmbientLoop(f, "Archive_Hum", new Vector3(0, 3f, -25f), A["SFX_GeneratorHum"], 0.12f, 30f);

            // ---- interrogation room (west) ----
            BoxMinMax("Int_N", geo, new Vector3(-26.4f, 0, -19f), new Vector3(-18.4f, RoomH, -18.6f), wall);
            BoxMinMax("Int_S", geo, new Vector3(-26.4f, 0, -30.4f), new Vector3(-18.4f, RoomH, -30f), wall);
            BoxMinMax("Int_W", geo, new Vector3(-26.4f, 0, -30f), new Vector3(-26f, RoomH, -19f), wall);
            Model("SM_Table", props, new Vector3(-22.4f, 0, -24.6f), 90f);
            Model("SM_Chair", props, new Vector3(-23.5f, 0, -24.6f), 90f);
            Model("SM_Chair", props, new Vector3(-21.3f, 0, -24.6f), 270f);
            Object.DestroyImmediate(Box("Transcript", props, new Vector3(-22.4f, 0.8f, -24.6f), new Vector3(0.3f, 0.02f, 0.42f), M["M_Paper"], false).GetComponent<Collider>());
            BoxMinMax("Int_Mirror", props, new Vector3(-25f, 1f, -19.05f), new Vector3(-20f, 2.5f, -18.98f), M["M_GlassPanel"]);
            Inspect(f, "Transcript_Interact", new Vector3(-22.4f, 1f, -24.6f), new Vector3(1.1f, 0.6f, 1.1f), "Tutanağı oku",
                "SORGU TUTANAĞI", content.f2Sample.description, content.f2Sample, ContentFactory.F2ReadSample);
            SpotLight("Int_Bulb", lights, new Vector3(-22.4f, RoomH - 0.2f, -24.6f), new Vector3(90, 0, 0), new Color(1f, 0.95f, 0.85f), 35f, 6f, 80f, false);
            Object.DestroyImmediate(Box("Int_BulbMesh", props, new Vector3(-22.4f, RoomH - 0.1f, -24.6f), new Vector3(0.12f, 0.12f, 0.12f), M["M_LightPanel"], false).GetComponent<Collider>());
            WorldText(f, "Sign_Int", "SORGU", new Vector3(-17.95f, 3.3f, -24.6f), -90f, 2f, paper);

            // ---- Director's office (east) ----
            BoxMinMax("Off_N", geo, new Vector3(18.4f, 0, -19f), new Vector3(27.4f, RoomH, -18.6f), wall);
            BoxMinMax("Off_S", geo, new Vector3(18.4f, 0, -30.4f), new Vector3(27.4f, RoomH, -30f), wall);
            BoxMinMax("Off_E", geo, new Vector3(27f, 0, -30f), new Vector3(27.4f, RoomH, -19f), M["M_WarmWall"]);
            BoxMinMax("Off_Rug", props, new Vector3(20.5f, 0.001f, -27f), new Vector3(25.5f, 0.02f, -22.2f), M["M_Fabric"], false);
            Model("SM_Table", props, new Vector3(23f, 0, -24.6f), 90f);
            Model("SM_Chair", props, new Vector3(24.1f, 0, -24.6f), 270f);
            Model("SM_Cabinet", props, new Vector3(26.4f, 0, -20f), 270f);
            Model("SM_Cabinet", props, new Vector3(26.4f, 0, -20.7f), 270f);
            Object.DestroyImmediate(Box("Docs", props, new Vector3(23f, 0.8f, -24.4f), new Vector3(0.35f, 0.06f, 0.5f), M["M_Paper"], false).GetComponent<Collider>());
            Inspect(f, "Docs_Interact", new Vector3(23f, 1f, -24.6f), new Vector3(1.1f, 0.6f, 1.4f), "Belgeleri oku",
                "PROGRAM BELGELERİ", content.f2Docs.description, content.f2Docs, ContentFactory.F2ReadDocs);
            Inspect(f, "Kayit42_Interact", new Vector3(25.9f, 1.2f, -20.35f), new Vector3(0.8f, 1.2f, 1.4f), "Dosyaya bak",
                "KAYIT 42", content.f2Kayit42.description, content.f2Kayit42, "F2_READ_K42");
            PointLight("Off_DeskLamp", lights, new Vector3(23f, 1.5f, -25.4f), new Color(1f, 0.8f, 0.55f), 2.5f, 5f);
            SpotLight("Off_Lamp", lights, new Vector3(22.5f, RoomH - 0.2f, -24.6f), new Vector3(90, 0, 0), cold, 22f, 6f, 130f, false);
            WorldText(f, "Sign_Office", "MÜDÜRLÜK", new Vector3(17.95f, 3.3f, -24.6f), 90f, 2f, paper);
            WallLever(f, lights, "ElevatorLockLever_F2", new Vector3(26.9f, 1.3f, -27.5f), 0f, ContentFactory.F2Unlocked,
                "Asansör kilidini aç", "Asansör kilidi açık", "Uzakta, kuyunun dibinde bir kilit boşaldı.");
            WorldText(f, "Sign_Lever", "ASANSÖR KİLİDİ", new Vector3(26.95f, 2.35f, -27.5f), 90f, 1.5f, paper);

            GameObject officeDoor = Group("OfficeDoor", f, new Vector3(18.2f, 0, -24.6f));
            GameObject odPanel = Box("Panel", officeDoor.transform, new Vector3(0, 1.4f, 0), new Vector3(0.14f, 2.8f, 2f), M["M_Steel"], false);
            AudioSource odAudio = officeDoor.AddComponent<AudioSource>();
            odAudio.spatialBlend = 1f; odAudio.playOnAwake = false; odAudio.minDistance = 2f; odAudio.maxDistance = 18f;
            var odDoor = officeDoor.AddComponent<SlidingDoor>();
            odDoor.Configure(odPanel.transform, new Vector3(0, 0, 2.05f), odAudio, A["SFX_DoorSlide"], null, null);
            var odReact = officeDoor.AddComponent<FlagReaction>();
            odReact.Configure(ContentFactory.F2OfficeOpen);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(odReact.OnSet, odDoor.Open);

            // ---- the hunters ----
            GuardConfig avci = GuardAsset("Guard_Avci", c =>
            {
                c.displayName = "Avcı";
                c.viewDistance = 12f; c.viewAngle = 70f; c.peripheralDistance = 1.6f; c.crouchVisibility = 0.55f;
                c.secondsToDetect = 0.9f; c.suspicionDecay = 0.2f; c.investigateThreshold = 0.35f;
                c.hearing = 1f; c.hearingThreshold = 0.15f; c.noiseSuspicion = 0.25f;
                c.patrolSpeed = 1.5f; c.investigateSpeed = 2.6f; c.chaseSpeed = 4.3f; c.waitAtPoint = 2f;
                c.loseSightTime = 3f; c.searchDuration = 14f; c.searchRadius = 7f; c.captureDistance = 1.3f;
                c.alertRadius = 45f; c.torch = true; c.torchColor = new Color(0.85f, 0.9f, 1f); c.idleSoundInterval = 0f;
            });
            GuardAI hunter1 = Guard("Avci_1", f, new Vector3(-15f, 0, -19.2f), 90f, avci,
                new[] { new Vector3(-15f, 0, -19.2f), new Vector3(9f, 0, -19.2f), new Vector3(9f, 0, -24.7f), new Vector3(-15f, 0, -24.7f) }, M["M_Suit_Guard"]);
            GuardAI hunter2 = Guard("Avci_2", f, new Vector3(15f, 0, -35.5f), 270f, avci,
                new[] { new Vector3(15f, 0, -35.5f), new Vector3(-15f, 0, -35.5f), new Vector3(-7f, 0, -30.2f), new Vector3(15f, 0, -30.2f), new Vector3(15.5f, 0, -24.7f) }, M["M_Suit_Guard"]);

            Transform exitBlock = Spot("Hunter_CutOff", f, new Vector3(0, 0, -13.4f), 180f);
            hunter1.gameObject.AddComponent<HunterTeam>().Configure(exitBlock);
            hunter2.gameObject.AddComponent<HunterTeam>().Configure(exitBlock);

            // ---- access terminal by the office door ----
            BoxMinMax("Access_Body", props, new Vector3(17.7f, 0.9f, -23.5f), new Vector3(18f, 1.8f, -22.8f), M["M_Dark"]);
            BoxMinMax("Access_Screen", props, new Vector3(17.66f, 1.2f, -23.4f), new Vector3(17.7f, 1.7f, -22.9f), M["M_TermScreen"]);
            GameObject term = Group("AccessCodeTerminal", f, new Vector3(17.3f, 1.3f, -23.15f));
            term.layer = LayerInteractable;
            var termCol = term.AddComponent<BoxCollider>(); termCol.isTrigger = true; termCol.size = new Vector3(0.9f, 1f, 1f);
            AudioSource termAudio = term.AddComponent<AudioSource>();
            termAudio.spatialBlend = 1f; termAudio.playOnAwake = false; termAudio.minDistance = 3f; termAudio.maxDistance = 40f;
            var stages = new List<AccessCodeTerminal.Stage>();
            foreach (var st in ContentFactory.F2Code) stages.Add(new AccessCodeTerminal.Stage { label = st.label, question = st.question, answer = st.answer });
            term.AddComponent<AccessCodeTerminal>().Configure(stages, ContentFactory.F2OfficeOpen, new[] { hunter1, hunter2 }, termAudio, A["SFX_Alarm"], A["SFX_KeypadBeep"]);
            PointLight("Access_Glow", lights, new Vector3(17.1f, 1.6f, -23.15f), new Color(0.4f, 1f, 0.6f), 0.8f, 2.2f);
        }

        /// <summary>Red rotating alarm light: a static lamp body with a spinning spot under it.</summary>
        private static void RedBeacon(Transform f, Transform lights, string name, Vector3 pos, Color red)
        {
            Object.DestroyImmediate(Box(name + "_Body", f, pos, new Vector3(0.3f, 0.2f, 0.3f), M["M_LampRed"], false).GetComponent<Collider>());
            GameObject spin = Group(name, lights, pos - Vector3.up * 0.15f);
            Light spot = SpotLight("Spot", spin.transform, Vector3.zero, new Vector3(55f, 0, 0), red, 40f, 9f, 55f, false);
            spin.AddComponent<Rotator>().Configure(new Vector3(0, 140f, 0), spot);
        }

        /// <summary>A one-way wall lever (FlagLever). The lever's local -x faces the room; yaw turns it to the wall.</summary>
        private static void WallLever(Transform f, Transform lights, string name, Vector3 pos, float yaw, string flag, string prompt, string done, string message)
        {
            Transform lever = Group(name, f, pos).transform;
            lever.localRotation = Quaternion.Euler(0, yaw, 0);
            Box("Plate", lever, new Vector3(0.05f, 0, 0), new Vector3(0.08f, 1.1f, 0.8f), M["M_Amber"], false);
            Box("PlateFace", lever, new Vector3(0.0f, 0, 0), new Vector3(0.02f, 0.95f, 0.65f), M["M_GenPaint"], false);
            Transform handle = Group("Handle", lever, new Vector3(-0.05f, 0.2f, 0)).transform;
            Box("Arm", handle, new Vector3(-0.2f, 0, 0), new Vector3(0.4f, 0.07f, 0.07f), M["M_Steel"], false);
            Box("Grip", handle, new Vector3(-0.4f, 0, 0), new Vector3(0.08f, 0.08f, 0.3f), M["M_LampRed"], false);
            foreach (Collider c in lever.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            lever.gameObject.layer = LayerInteractable;
            var col = lever.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(0.9f, 1.1f, 0.9f); col.center = new Vector3(-0.3f, 0, 0);
            lever.gameObject.AddComponent<KeepDynamic>();
            AudioSource audio = lever.gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = 1f; audio.playOnAwake = false; audio.minDistance = 2f; audio.maxDistance = 20f;
            lever.gameObject.AddComponent<FlagLever>().Configure(flag, prompt, done, message, handle, audio, A["SFX_PowerUp"]);
            // lamp 1.4 m out from the wall, 1.6 m up, tilted down at the plate
            Vector3 lampLocal = pos + Quaternion.Euler(0, yaw, 0) * new Vector3(-1.4f, 1.6f, 0);
            SpotLight(name + "_Lamp", lights, lampLocal, new Vector3(50, yaw + 90f, 0), new Color(1f, 0.85f, 0.6f), 22f, 5f, 70f, false);
        }

        // =====================================================================================
        //  FLOOR 1 — THE FOUNDATION ("Temel")
        //  vestibule            x -4..4,    z -8..-3.4
        //  the void             x -24..24,  z -50..-8, 10 m high, one white light over the shutdown station
        //  observation booth    x -24..-16, z -32..-22   (records terminal)
        //  result room          x 16..24,   z -32..-22   (the Director; opens after the shutdown)
        //  stairwell            x -2..2,    z -66..-50   (opens after the decision; rises 5 m to the surface exit)
        // =====================================================================================
        private static void BuildFloor1(Transform f, ContentFactory.Content content)
        {
            float o = ShaftHalf + WallT;
            const float VesH = 4f, VH = 10f, RoomH = 3.2f;
            Transform geo = Group("Geometry", f).transform;
            Transform props = Group("Props", f).transform;
            Transform lights = Group("Lights", f).transform;
            Material conc = M["Concrete"], dark = M["ConcreteDark"], floorMat = M["Floor"];
            Color white = new Color(0.95f, 0.97f, 1f), paper = Palette.Paper;

            // ---- slabs ----
            BoxMinMax("Floor", geo, new Vector3(-24.4f, -0.4f, -66.4f), new Vector3(24.4f, 0, -o), floorMat);
            BoxMinMax("Ceiling_Ves", geo, new Vector3(-4.4f, VesH, -8f), new Vector3(4.4f, VesH + 0.4f, -o), dark);
            BoxMinMax("Ceiling_Void", geo, new Vector3(-24.4f, VH, -50.4f), new Vector3(24.4f, VH + 0.4f, -8f), dark);

            // ---- vestibule ----
            BoxMinMax("Ves_W", geo, new Vector3(-4.4f, 0, -8f), new Vector3(-4f, VesH, -o), conc);
            BoxMinMax("Ves_E", geo, new Vector3(4f, 0, -8f), new Vector3(4.4f, VesH, -o), conc);
            BoxMinMax("Ves_N_W", geo, new Vector3(-4f, 0, -3.8f), new Vector3(-o, VesH, -3.4f), conc);
            BoxMinMax("Ves_N_E", geo, new Vector3(o, 0, -3.8f), new Vector3(4f, VesH, -3.4f), conc);
            WorldText(f, "Sign_Floor", "KAT 1 — TEMEL", new Vector3(0, 3.4f, -3.85f), 0f, 3.5f, paper);
            PointLight("Ves_Lamp", lights, new Vector3(0, VesH - 0.4f, -5.8f), white, 2.2f, 6f);

            // ---- the void ----
            BoxMinMax("Void_N_W", geo, new Vector3(-24.4f, 0, -8.4f), new Vector3(-4f, VH, -8f), conc);
            BoxMinMax("Void_N_E", geo, new Vector3(4f, 0, -8.4f), new Vector3(24.4f, VH, -8f), conc);
            BoxMinMax("Void_N_L", geo, new Vector3(-4f, VesH, -8.4f), new Vector3(4f, VH, -8f), conc);
            BoxMinMax("Void_W", geo, new Vector3(-24.4f, 0, -50.4f), new Vector3(-24f, VH, -8f), conc);
            BoxMinMax("Void_E", geo, new Vector3(24f, 0, -50.4f), new Vector3(24.4f, VH, -8f), conc);
            BoxMinMax("Void_S_W", geo, new Vector3(-24.4f, 0, -50.4f), new Vector3(-2f, VH, -50f), conc);
            BoxMinMax("Void_S_E", geo, new Vector3(2f, 0, -50.4f), new Vector3(24.4f, VH, -50f), conc);
            BoxMinMax("Void_S_L", geo, new Vector3(-2f, 3f, -50.4f), new Vector3(2f, VH, -50f), conc);
            // the one white light
            SpotLight("TheLight", lights, new Vector3(0, VH - 0.3f, -28f), new Vector3(90, 0, 0), white, 320f, 16f, 62f, true);
            BoxMinMax("TheLight_Fixture", props, new Vector3(-0.5f, VH - 0.1f, -28.5f), new Vector3(0.5f, VH, -27.5f), M["M_LightPanel"], false);
            // pillars far out in the dark
            foreach (Vector3 p in new[] { new Vector3(-12f, 0, -16f), new Vector3(12f, 0, -16f), new Vector3(-12f, 0, -42f), new Vector3(12f, 0, -42f) })
                BoxMinMax("Pillar", geo, p + new Vector3(-0.6f, 0, -0.6f), p + new Vector3(0.6f, VH, 0.6f), conc);
            // faint floor guide strips: vestibule → light, light → booths, light → stairs
            void Strip(Vector3 a, Vector3 b) => Object.DestroyImmediate(BoxMinMax("GuideStrip", props, a, b, M["M_Amber"], false).GetComponent<Collider>());
            Strip(new Vector3(-0.06f, 0.005f, -24f), new Vector3(0.06f, 0.012f, -8.5f));
            Strip(new Vector3(-0.06f, 0.005f, -49.5f), new Vector3(0.06f, 0.012f, -32f));
            Strip(new Vector3(-15.5f, 0.005f, -27.06f), new Vector3(-5f, 0.012f, -26.94f));
            Strip(new Vector3(5f, 0.005f, -27.06f), new Vector3(15.5f, 0.012f, -26.94f));

            // ---- booths: concrete sill, glass front facing the void, door gap at z -28..-26 ----
            void Booth(string tag, float xIn, float xOut)
            {
                float x0 = Mathf.Min(xIn, xOut), x1 = Mathf.Max(xIn, xOut);
                BoxMinMax(tag + "_N", geo, new Vector3(x0, 0, -22.4f), new Vector3(x1, RoomH, -22f), conc);
                BoxMinMax(tag + "_S", geo, new Vector3(x0, 0, -32f), new Vector3(x1, RoomH, -31.6f), conc);
                BoxMinMax(tag + "_C", geo, new Vector3(x0, RoomH, -32f), new Vector3(x1, RoomH + 0.3f, -22f), dark);
                float wx0 = xIn < 0 ? xIn : xIn - 0.4f, wx1 = wx0 + 0.4f;
                foreach (var (z0, z1) in new[] { (-31.6f, -28f), (-26f, -22.4f) })
                {
                    BoxMinMax(tag + "_Low", geo, new Vector3(wx0, 0, z0), new Vector3(wx1, 1f, z1), conc);
                    BoxMinMax(tag + "_Glass", geo, new Vector3(wx0 + 0.15f, 1f, z0), new Vector3(wx1 - 0.15f, RoomH - 0.3f, z1), M["M_GlassPanel"]);
                    BoxMinMax(tag + "_Top", geo, new Vector3(wx0, RoomH - 0.3f, z0), new Vector3(wx1, RoomH, z1), conc);
                }
                BoxMinMax(tag + "_Lintel", geo, new Vector3(wx0, 2.7f, -28f), new Vector3(wx1, RoomH, -26f), conc);
            }

            // ---- observation booth (west) ----
            Booth("Obs", -16f, -24f);
            Model("SM_Table", props, new Vector3(-22.4f, 0, -27f), 90f);
            Model("SM_Chair", props, new Vector3(-21.3f, 0, -27f), 270f);
            BoxMinMax("Rec_Body", props, new Vector3(-23f, 0.76f, -27.5f), new Vector3(-22.4f, 1.05f, -26.5f), M["M_Dark"]);
            BoxMinMax("Rec_Screen", props, new Vector3(-23f, 1.05f, -27.4f), new Vector3(-22.9f, 1.55f, -26.6f), M["M_TermScreen"]);
            for (int i = 0; i < 4; i++)
                BoxMinMax("Obs_Monitor", props, new Vector3(-23.98f, 1.3f + (i / 2) * 0.8f, -30.5f + (i % 2) * 5f), new Vector3(-23.94f, 1.9f + (i / 2) * 0.8f, -29.3f + (i % 2) * 5f), M["M_MonitorDim"]);
            GameObject rec = Group("RecordTerminal", f, new Vector3(-22.4f, 1.2f, -27f));
            rec.layer = LayerInteractable;
            var recCol = rec.AddComponent<BoxCollider>(); recCol.isTrigger = true; recCol.size = new Vector3(1f, 1f, 1.2f);
            AudioSource recAudio = rec.AddComponent<AudioSource>();
            recAudio.spatialBlend = 1f; recAudio.playOnAwake = false; recAudio.minDistance = 2f; recAudio.maxDistance = 15f;
            rec.AddComponent<RecordTerminal>().Configure(new List<RecordTerminal.Record>
            {
                new RecordTerminal.Record { clueId = "F7_SCRATCHES", line = "Kat 7 — Duvardaki 40 çentik" },
                new RecordTerminal.Record { clueId = "F6_TAPE_39", line = "Kat 6 — Arşiv kaydı: İniş 39" },
                new RecordTerminal.Record { clueId = "F5_PROTOCOL", line = "Kat 5 — Budama Protokolü" },
                new RecordTerminal.Record { clueId = "F4_CYCLE_DIAGRAM", line = "Kat 4 — Döngü Şeması" },
                new RecordTerminal.Record { clueId = "F3_MARA_DATE", line = "Kat 3 — Mara'nın tarihi: 14 Mart" },
                new RecordTerminal.Record { clueId = "F2_DOCS", line = "Kat 2 — Program belgeleri (el yazısı)" },
            }, ContentFactory.F1Records, recAudio, A["SFX_KeypadBeep"]);
            PointLight("Obs_Lamp", lights, new Vector3(-20f, RoomH - 0.4f, -27f), new Color(0.75f, 0.85f, 1f), 3f, 7f);
            WorldText(f, "Sign_Obs", "GÖZLEM", new Vector3(-15.55f, 2.95f, -27f), -90f, 1.8f, paper);

            // ---- result room (east) ----
            Booth("Res", 16f, 24f);
            GameObject resDoor = Group("ResultDoor", f, new Vector3(15.8f, 0, -27f));
            GameObject rdPanel = Box("Panel", resDoor.transform, new Vector3(0, 1.35f, 0), new Vector3(0.14f, 2.7f, 2f), M["M_Steel"], false);
            AudioSource rdAudio = resDoor.AddComponent<AudioSource>();
            rdAudio.spatialBlend = 1f; rdAudio.playOnAwake = false; rdAudio.minDistance = 2f; rdAudio.maxDistance = 25f;
            var rdDoor = resDoor.AddComponent<SlidingDoor>();
            rdDoor.Configure(rdPanel.transform, new Vector3(0, 0, -2.05f), rdAudio, A["SFX_DoorSlide"], null, null);
            var rdReact = resDoor.AddComponent<FlagReaction>();
            rdReact.Configure(ContentFactory.F1Shutdown);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(rdReact.OnSet, rdDoor.Open);
            Model("SM_Chair", props, new Vector3(19.5f, 0, -27f), 90f);
            BoxMinMax("Res_Console", props, new Vector3(22.6f, 0, -28.2f), new Vector3(23.4f, 1.05f, -25.8f), M["M_Dark"]);
            BoxMinMax("Res_Grille", props, new Vector3(22.55f, 0.5f, -27.5f), new Vector3(22.6f, 0.95f, -26.5f), M["M_Grate"]);
            BoxMinMax("Res_Screen", props, new Vector3(23.92f, 1.3f, -29f), new Vector3(23.98f, 2.9f, -25f), M["M_MonitorDim"]);
            WorldText(f, "Res_ScreenText", "DENEK 41\nİNİŞ 41\nSONUÇ: DÖNÜYOR", new Vector3(23.88f, 2.1f, -27f), 90f, 1.4f, new Color(0.75f, 0.85f, 1f));
            GameObject director = Group("Director", f, new Vector3(22.9f, 1.1f, -27f));
            director.layer = LayerNPC;
            var dCol = director.AddComponent<BoxCollider>(); dCol.size = new Vector3(1f, 1.4f, 2.4f);
            var dTalk = director.AddComponent<NPCDialogue>();
            dTalk.Configure("Müdür", director.transform);
            dTalk.Conversations.AddRange(content.director);
            PointLight("Res_Lamp", lights, new Vector3(20f, RoomH - 0.4f, -27f), white, 2.4f, 7f);
            WorldText(f, "Sign_Res", "SONUÇ", new Vector3(15.55f, 2.95f, -27f), 90f, 1.8f, paper);

            // ---- shutdown station (under the light) ----
            Transform sd = Group("Shutdown", f, new Vector3(0, 1f, -28f)).transform;
            AudioSource sdAudio = sd.gameObject.AddComponent<AudioSource>();
            sdAudio.spatialBlend = 0.5f; sdAudio.playOnAwake = false; sdAudio.minDistance = 4f; sdAudio.maxDistance = 40f;
            var sequence = sd.gameObject.AddComponent<ShutdownSequence>();
            BoxMinMax("Manifold", props, new Vector3(-4.6f, 0.85f, -26.25f), new Vector3(4.6f, 1.15f, -25.95f), M["M_Rust"]);
            BoxMinMax("Riser_W", props, new Vector3(-4.6f, 0, -26.25f), new Vector3(-4.3f, 1.15f, -25.95f), M["M_Rust"]);
            BoxMinMax("Riser_E", props, new Vector3(4.3f, 0, -26.25f), new Vector3(4.6f, 1.15f, -25.95f), M["M_Rust"]);
            var valves = new ShutdownValve[4];
            for (int i = 0; i < 4; i++)
            {
                var line = ContentFactory.F5Lines[i];
                float x = 3f - i * 2f;   // viewed from the north (+z): A on the left
                Box("Stem", props, new Vector3(x, 1.3f, -26.1f), new Vector3(0.08f, 0.3f, 0.08f), M["M_Steel"], false);
                GameObject vg = Group("Valve_" + line.valve, f, new Vector3(x, 1.55f, -25.85f));
                vg.layer = LayerInteractable;
                var vc = vg.AddComponent<BoxCollider>(); vc.isTrigger = true; vc.size = new Vector3(0.9f, 1.2f, 0.7f);
                vg.AddComponent<KeepDynamic>();
                Transform wheel = Group("Wheel", vg.transform).transform;
                foreach (Vector3 sz in new[] { new Vector3(0.6f, 0.05f, 0.05f), new Vector3(0.05f, 0.6f, 0.05f) })
                    Object.DestroyImmediate(Box("Spoke", wheel, Vector3.zero, sz, M["M_Rust"], false).GetComponent<Collider>());
                foreach (var (c, s) in new[] { (new Vector3(0, 0.3f, 0), new Vector3(0.62f, 0.06f, 0.06f)), (new Vector3(0, -0.3f, 0), new Vector3(0.62f, 0.06f, 0.06f)),
                                               (new Vector3(0.3f, 0, 0), new Vector3(0.06f, 0.62f, 0.06f)), (new Vector3(-0.3f, 0, 0), new Vector3(0.06f, 0.62f, 0.06f)) })
                    Object.DestroyImmediate(Box("Rim", wheel, c, s, M["M_Steel"], false).GetComponent<Collider>());
                GameObject ind = Box("Indicator", vg.transform, new Vector3(0, 0.55f, -0.1f), new Vector3(0.14f, 0.14f, 0.14f), M["M_IndGreen"], false);
                Object.DestroyImmediate(ind.GetComponent<Collider>());
                WorldText(f, "ValveLabel_" + line.valve, $"{line.valve} · {line.plant.ToUpper()}", new Vector3(x, 1.0f, -25.92f), 180f, 1.0f, paper);
                AudioSource va = vg.AddComponent<AudioSource>();
                va.spatialBlend = 1f; va.playOnAwake = false; va.minDistance = 2f; va.maxDistance = 15f;
                valves[i] = vg.AddComponent<ShutdownValve>();
                valves[i].Configure(line.valve, wheel, ind.GetComponent<Renderer>(), M["M_IndGreen"], M["M_IndRed"], sequence, va, A["SFX_ValveTurn"]);
            }
            BoxMinMax("BreakerPanel", props, new Vector3(-3.2f, 0, -31f), new Vector3(3.2f, 2.4f, -30.6f), M["M_GenPaint"]);
            WorldText(f, "Sign_Shutdown", "KAPATMA — ÖNCE BASINÇ, SONRA GÜÇ", new Vector3(0, 2.2f, -30.55f), 180f, 1.3f, paper);
            var breakers = new ShutdownBreaker[4];
            for (int i = 0; i < 4; i++)
            {
                float x = 2.1f - i * 1.4f;   // 1 on the left as seen from the north
                BoxMinMax("BreakerSocket", props, new Vector3(x - 0.2f, 1.15f, -30.62f), new Vector3(x + 0.2f, 1.65f, -30.5f), M["M_Dark"]);
                GameObject bg = Group("Breaker_" + (i + 1), f, new Vector3(x, 1.4f, -30.45f));
                bg.layer = LayerInteractable;
                var bc = bg.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(0.6f, 0.8f, 0.6f); bc.center = new Vector3(0, 0, 0.2f);
                bg.AddComponent<KeepDynamic>();
                Transform h = Group("Handle", bg.transform).transform;
                Object.DestroyImmediate(Box("Arm", h, new Vector3(0, 0.2f, 0), new Vector3(0.08f, 0.4f, 0.08f), M["M_Steel"], false).GetComponent<Collider>());
                Object.DestroyImmediate(Box("Knob", h, new Vector3(0, 0.42f, 0), new Vector3(0.14f, 0.1f, 0.14f), M["M_LampRed"], false).GetComponent<Collider>());
                WorldText(f, "BreakerNo_" + (i + 1), (i + 1).ToString(), new Vector3(x, 1.88f, -30.55f), 180f, 2f, paper);
                AudioSource ba = bg.AddComponent<AudioSource>();
                ba.spatialBlend = 1f; ba.playOnAwake = false; ba.minDistance = 2f; ba.maxDistance = 15f;
                breakers[i] = bg.AddComponent<ShutdownBreaker>();
                breakers[i].Configure(i + 1, h, sequence, ba, A["SFX_Switch"]);
            }
            sequence.Configure(valves, breakers, ContentFactory.F1Records, ContentFactory.F1Shutdown, sdAudio, A["SFX_Overload"], A["SFX_Switch"], A["SFX_PowerDown"]);

            // ---- stairwell to the surface (south) ----
            BoxMinMax("Stair_W", geo, new Vector3(-2.4f, 0, -66.4f), new Vector3(-2f, 9f, -50.4f), conc);
            BoxMinMax("Stair_E", geo, new Vector3(2f, 0, -66.4f), new Vector3(2.4f, 9f, -50.4f), conc);
            BoxMinMax("Stair_S", geo, new Vector3(-2.4f, 0, -66.4f), new Vector3(2.4f, 9f, -66f), conc);
            BoxMinMax("Stair_C", geo, new Vector3(-2.4f, 9f, -66.4f), new Vector3(2.4f, 9.4f, -50.4f), dark);
            const float rise = 5f, run = 10f;
            float slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg, len = Mathf.Sqrt(rise * rise + run * run);
            Vector3 nrm = Quaternion.Euler(slope, 0, 0) * Vector3.up;
            GameObject ramp = Box("Stair_Ramp", geo, new Vector3(0, rise * 0.5f, -51f - run * 0.5f) - nrm * 0.15f, new Vector3(4f, 0.3f, len), conc);
            ramp.transform.localRotation = Quaternion.Euler(slope, 0, 0);
            for (int k = 0; k < 20; k++)   // painted step edges
            {
                float t = (k + 0.5f) / 20f;
                GameObject edge = Box("StepEdge", props, new Vector3(0, rise * t + 0.01f, -51f - run * t), new Vector3(3.8f, 0.02f, 0.06f), M["M_Paper"], false);
                edge.transform.localRotation = Quaternion.Euler(slope, 0, 0);
                Object.DestroyImmediate(edge.GetComponent<Collider>());
            }
            BoxMinMax("Stair_Landing", geo, new Vector3(-2f, rise - 0.3f, -66f), new Vector3(2f, rise, -61f), conc);
            BoxMinMax("Surface_Hatch", props, new Vector3(-1.4f, 8.95f, -65f), new Vector3(1.4f, 9f, -62f), M["M_LightPanel"], false);
            SpotLight("Daylight", lights, new Vector3(0, 8.8f, -63.5f), new Vector3(90, 0, 0), new Color(0.85f, 0.92f, 1f), 60f, 11f, 110f, false);
            GameObject exit = Group("SurfaceExit", f, new Vector3(0, rise + 1f, -64f));
            var exitCol = exit.AddComponent<BoxCollider>(); exitCol.isTrigger = true; exitCol.size = new Vector3(4f, 2f, 3.5f);
            exit.AddComponent<FlagTriggerZone>().Configure(ContentFactory.EndingSurface, ContentFactory.F1SurfaceOpen);

            GameObject stairDoor = Group("StairDoor", f, new Vector3(0, 0, -50.2f));
            GameObject stPanel = Box("Panel", stairDoor.transform, new Vector3(0, 1.5f, 0), new Vector3(4f, 3f, 0.14f), M["M_Steel"], false);
            AudioSource stAudio = stairDoor.AddComponent<AudioSource>();
            stAudio.spatialBlend = 1f; stAudio.playOnAwake = false; stAudio.minDistance = 3f; stAudio.maxDistance = 40f;
            var stDoor = stairDoor.AddComponent<SlidingDoor>();
            stDoor.Configure(stPanel.transform, new Vector3(4.1f, 0, 0), stAudio, A["SFX_DoorSlide"], null, null);
            var stReact = stairDoor.AddComponent<FlagReaction>();
            stReact.Configure(ContentFactory.F1SurfaceOpen);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(stReact.OnSet, stDoor.Open);
            WorldText(f, "Sign_Surface", "YÜZEY", new Vector3(0, 3.6f, -49.95f), 180f, 2.2f, paper);
            PointLight("StairDoor_Lamp", lights, new Vector3(0, 3.4f, -49.3f), white, 1.6f, 4.5f);

            // ---- the enemy: Gölge (moves only while nobody looks, cannot enter the light) ----
            GuardConfig golgeCfg = GuardAsset("Guard_Golge", c =>
            {
                c.displayName = "Gölge";
                c.viewDistance = 0f; c.peripheralDistance = 0f; c.hearing = 0f;   // it feels the player; see StalkerBehaviour
                c.patrolSpeed = 2f; c.chaseSpeed = 2.7f; c.captureDistance = 1.2f;
                c.alertRadius = 0f; c.torch = false; c.idleSoundInterval = 0f;
            });
            Transform npcs = Group("NPCs", f).transform;
            GuardAI golge = Guard("Golge", npcs, new Vector3(-18f, 0, -44f), 45f, golgeCfg, new Vector3[0], M["M_Suit_Golge"]);
            ReplaceMaterial(golge.transform.Find("Model").gameObject, "M_Patch", M["M_Suit_Golge"]);
            Transform golgeHead = null;
            foreach (Transform joint in golge.GetComponentsInChildren<Transform>(true)) if (joint.name == "Head") golgeHead = joint;
            foreach (float x in new[] { -0.045f, 0.045f }) // two pale eyes: the only thing visible far out in the dark
            {
                GameObject eye = Box("Eye", golge.transform, new Vector3(x, 1.84f, 0.17f), new Vector3(0.035f, 0.02f, 0.02f), M["M_LightPanel"], false);
                eye.GetComponent<Collider>().enabled = false;
                eye.transform.SetParent(golgeHead, true);
            }
            Transform[] corners =
            {
                Spot("Dark_NW", npcs, new Vector3(-20f, 0, -13f), 135f), Spot("Dark_NE", npcs, new Vector3(20f, 0, -13f), 225f),
                Spot("Dark_SW", npcs, new Vector3(-20f, 0, -45f), 45f), Spot("Dark_SE", npcs, new Vector3(20f, 0, -45f), 315f),
            };
            StalkerBehaviour.SafeZone Lit(string zone, Vector3 centre, float radius)
            {
                Transform spot = Spot("Lit_" + zone, npcs, centre, 0f);
                spot.gameObject.layer = LayerEnvironment; // the NavMesh bake only reads this layer
                var cut = spot.gameObject.AddComponent<NavMeshModifierVolume>(); // Gölge is this floor's only agent
                cut.center = Vector3.up; cut.size = new Vector3(radius * 2f, 4f, radius * 2f); cut.area = 1; // Not Walkable
                return new StalkerBehaviour.SafeZone { centre = spot, radius = radius };
            }
            golge.gameObject.AddComponent<StalkerBehaviour>().Configure(new[]
            {
                Lit("Station", new Vector3(0, 0, -28f), 6.5f), Lit("Vestibule", new Vector3(0, 0, -5.8f), 5f),
                Lit("Observation", new Vector3(-20f, 0, -27f), 5.5f), Lit("Result", new Vector3(20f, 0, -27f), 5.5f),
            }, corners, 1 << LayerEnvironment, ContentFactory.F1Records, ContentFactory.F1SurfaceOpen);
        }

        // TextMeshPro reads correctly when its forward (+z) points AWAY from the viewer:
        // yaw 0 = read from the -z side, yaw 180 = read from the +z side.
        private static void WorldText(Transform parent, string name, string text, Vector3 localPos, float yaw, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = UIFont; tmp.text = text; tmp.fontSize = size; tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color; tmp.rectTransform.sizeDelta = new Vector2(text.Length * size * 0.12f + 1f, size * 0.25f + 0.4f);
        }

        // =====================================================================================
        //  CHARACTERS
        // =====================================================================================
        private static GameObject Character(string name, Transform parent, Vector3 pos, float yaw, Material suit, float scale, float slouch)
        {
            GameObject root = Group(name, parent, pos);
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            root.layer = LayerNPC;
            GameObject model = Model("Assets/_Project/Art/Characters/CH_Humanoid.fbx", root.transform, Vector3.zero, 0f, false, LayerNPC);
            model.name = "Model";
            model.transform.localScale = Vector3.one * scale;
            ReplaceMaterial(model, "M_Suit", suit);
            NormalizeRig(model);
            var anim = AddAnimator(model);
            anim.Slouch = slouch;
            Group("TalkPoint", root.transform, new Vector3(0, 1.5f * scale, 0));
            return root;
        }

        private static UnityEditor.Animations.AnimatorController humanoidController;

        /// <summary>The first character of a build also (re)creates the clips and the controller.</summary>
        private static CharacterAnimator AddAnimator(GameObject model)
        {
            if (humanoidController == null) humanoidController = AnimatorFactory.Build(model.transform);
            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.avatar = null;
            animator.runtimeAnimatorController = humanoidController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return model.AddComponent<CharacterAnimator>();
        }

        private static void AddNpcBody(GameObject npc, bool moves)
        {
            var capsule = npc.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0, 0.9f, 0); capsule.height = 1.8f; capsule.radius = 0.3f;
            if (moves)
            {
                var agent = npc.AddComponent<NavMeshAgent>();
                agent.radius = 0.35f; agent.height = 1.8f; agent.speed = 1.1f; agent.angularSpeed = 300f; agent.acceleration = 6f;
                agent.stoppingDistance = 0.3f;
                agent.enabled = false; // enabled in PrisonerBehaviour.Start, after the NavMesh is registered
                AudioSource steps = npc.AddComponent<AudioSource>();
                steps.spatialBlend = 1f; steps.minDistance = 1.5f; steps.maxDistance = 15f; steps.playOnAwake = false;
                npc.AddComponent<FootstepAudio>().Configure(Steps(), 0.35f);
            }
        }

        private static AudioClip[] Steps() => new[] { A["SFX_Footstep_1"], A["SFX_Footstep_2"], A["SFX_Footstep_3"], A["SFX_Footstep_4"] };

        private static void ReplaceMaterial(GameObject model, string slotName, Material replacement)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name == slotName) mats[i] = replacement;
                r.sharedMaterials = mats;
            }
        }

        private static (GameObject, PlayerInputReader, PlayerInteractor, Transform) BuildPlayer(InputActionAsset actions, Vector3 pos, float yaw)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.layer = LayerPlayer;
            player.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.center = new Vector3(0, 0.92f, 0); cc.radius = 0.3f; cc.slopeLimit = 45f; cc.stepOffset = 0.35f; cc.skinWidth = 0.04f;

            var input = player.AddComponent<PlayerInputReader>();
            input.Actions = actions;
            var controller = player.AddComponent<PlayerController>();
            controller.Input = input;
            var interactor = player.AddComponent<PlayerInteractor>();

            GameObject model = Model("Assets/_Project/Art/Characters/CH_Humanoid.fbx", player.transform, Vector3.zero, 0f, false, LayerPlayer);
            model.name = "Model";
            ReplaceMaterial(model, "M_Suit", M["M_Suit_Player"]);
            NormalizeRig(model);
            AddAnimator(model);

            Transform target = Group("CameraTarget", player.transform, new Vector3(0, 1.55f, 0)).transform;
            Group("Eye", player.transform, new Vector3(0, 1.6f, 0));
            var rig = player.AddComponent<PlayerCameraRig>();
            rig.Configure(input, target);

            AudioSource steps = player.AddComponent<AudioSource>();
            steps.spatialBlend = 0.5f; steps.playOnAwake = false;
            var footsteps = player.AddComponent<FootstepAudio>();
            footsteps.Configure(Steps(), 0.45f);
            player.AddComponent<PlayerNoise>().Configure(controller, footsteps);
            player.AddComponent<PlayerPresentation>().Configure(controller, interactor, model.GetComponent<CharacterAnimator>());
            return (player, input, interactor, target);
        }

        private static (Camera, CinemachineImpulseSource) BuildCamera(Transform followTarget, PlayerCameraRig rig)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 120f;
            cam.useOcclusionCulling = false; // see SceneOptimizer: baked data hid visible walls on floor 7
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Abyss;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            var urp = cam.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            GameObject vcamGo = new GameObject("CM_PlayerCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Follow = followTarget;
            vcam.Lens.FieldOfView = 58f;
            vcam.Lens.NearClipPlane = 0.08f;
            vcam.Lens.FarClipPlane = 120f; // fog hides everything beyond ~60 m anyway
            var follow = vcamGo.AddComponent<CinemachineThirdPersonFollow>();
            follow.ShoulderOffset = new Vector3(0.45f, 0.15f, 0f);
            follow.VerticalArmLength = 0.1f;
            follow.CameraSide = 0.75f;
            follow.CameraDistance = 3.2f;
            follow.Damping = new Vector3(0.1f, 0.25f, 0.3f);
            // Obstacle avoidance: the camera is pushed in front of walls instead of clipping through them.
            follow.AvoidObstacles.Enabled = true;
            follow.AvoidObstacles.CollisionFilter = 1 << LayerEnvironment;
            follow.AvoidObstacles.IgnoreTag = "Player";
            follow.AvoidObstacles.CameraRadius = 0.25f;
            follow.AvoidObstacles.DampingIntoCollision = 0.05f;
            follow.AvoidObstacles.DampingFromCollision = 0.6f;
            vcamGo.AddComponent<CinemachineImpulseListener>();

            var impulse = followTarget.gameObject.AddComponent<CinemachineImpulseSource>();
            camGo.transform.position = followTarget.position - followTarget.forward * 3f;
            return (cam, impulse);
        }

        // =====================================================================================
        //  POST-PROCESSING
        // =====================================================================================
        private static void BuildVolume()
        {
            const string path = "Assets/_Project/Settings/PP_Descent.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            for (int i = profile.components.Count - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(profile.components[i], true);
            }
            profile.components.Clear();

            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.9f); bloom.threshold.Override(0.95f); bloom.scatter.Override(0.65f);
            var vignette = profile.Add<Vignette>(true); vignette.intensity.Override(0.38f); vignette.smoothness.Override(0.45f);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.95f); color.contrast.Override(18f); color.saturation.Override(-28f);
            color.colorFilter.Override(new Color(0.93f, 0.97f, 1.0f));
            var grain = profile.Add<FilmGrain>(true); grain.intensity.Override(0.28f); grain.response.Override(0.8f);
            var lift = profile.Add<LiftGammaGain>(true); lift.lift.Override(new Vector4(0.96f, 0.98f, 1.04f, -0.02f));
            var ca = profile.Add<ChromaticAberration>(true); ca.intensity.Override(0.08f);
            foreach (VolumeComponent c in profile.components)
            {
                c.name = c.GetType().Name;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // =====================================================================================
        //  UI
        // =====================================================================================
        private static void BuildSettings(Transform ui, Color text, Color muted)
        {
            Image bg = Panel("Settings", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.04f, 0.92f));
            Image card = Panel("Card", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-640, -515), new Vector2(640, 515), new Color(0.07f, 0.08f, 0.1f, 0.98f));
            Panel("Accent", card.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero, Palette.Amber);
            Text("Title", card.transform, "AYARLAR  <size=55%><color=#8A9099>grafik · ses</color></size>", 44, TextAlignmentOptions.TopLeft,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -110), new Vector2(-60, -40), Palette.Amber).characterSpacing = 6;

            var views = new List<SettingsMenu.RowView>();
            for (int i = 0; i < 12; i++)
            {
                float top = -130 - i * 64 - (i >= 8 ? 24 : 0); // small gap before the audio rows
                RectTransform row = Rect($"Row{i}", card.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, top - 54), new Vector2(-60, top));
                if (i % 2 == 0) Panel("Stripe", row, Vector2.zero, Vector2.one, new Vector2(-16, 0), new Vector2(16, 0), new Color(1, 1, 1, 0.025f));
                TMP_Text label = Text("Label", row, "", 28, TextAlignmentOptions.MidlineLeft, Vector2.zero, new Vector2(0.5f, 1), Vector2.zero, Vector2.zero, text);
                Button prev = Button("Prev", row, "<", new Vector2(0.52f, 0.5f), new Vector2(0.52f, 0.5f), new Vector2(0, -26), new Vector2(56, 26), 28);
                TMP_Text value = Text("Value", row, "", 28, TextAlignmentOptions.Center, new Vector2(0.52f, 0), new Vector2(1, 1), new Vector2(64, 0), new Vector2(-64, 0), Palette.Amber);
                Button next = Button("Next", row, ">", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-56, -26), new Vector2(0, 26), 28);
                views.Add(new SettingsMenu.RowView { label = label, value = value, previous = prev, next = next });
            }
            Button apply = Button("Apply", card.transform, "Uygula", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-560, 40), new Vector2(-320, 104));
            Button back = Button("Back", card.transform, "Geri", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-300, 40), new Vector2(-60, 104));
            Text("AudioNote", card.transform, "Ses ayarları hemen uygulanır.", 20, TextAlignmentOptions.TopRight, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -660), new Vector2(-60, -636), muted);
            Text("Hint", card.transform, "<color=#E0A33A>Esc</color> geri", 22, TextAlignmentOptions.BottomLeft, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(60, 50), new Vector2(0, 90), muted);
            bg.gameObject.AddComponent<SettingsMenu>().Configure(Group(bg.gameObject), views, apply, back);
        }

        private static void BuildTutorial(Transform ui, PlayerInputReader input, Transform player, Color text, Color muted)
        {
            // Step tips: bottom-left card with an amber edge.
            Image tip = Panel("TutorialTip", ui, new Vector2(0, 0), new Vector2(0, 0), new Vector2(48, 90), new Vector2(520, 230), new Color(0.04f, 0.05f, 0.07f, 0.82f));
            Panel("Edge", tip.transform, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(4, 0), Palette.Amber);
            TMP_Text tipText = Text("Text", tip.transform, "", 26, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one, new Vector2(26, 10), new Vector2(-20, -10), text);

            // Hint box (H): under the objective, top-left.
            Image hint = Panel("HintBox", ui, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -420), new Vector2(820, -250), new Color(0.04f, 0.05f, 0.07f, 0.88f));
            Panel("Edge", hint.transform, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(4, 0), Palette.Amber);
            TMP_Text hintText = Text("Text", hint.transform, "", 25, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(26, 16), new Vector2(-20, -16), text);

            // Intro card: full-screen, shown once at the start.
            Image introBg = Panel("Intro", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.015f, 0.02f, 0.9f));
            Image card = Panel("Card", introBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-760, -430), new Vector2(760, 430), new Color(0.07f, 0.08f, 0.1f, 0.98f));
            Panel("Accent", card.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero, Palette.Amber);
            Text("Title", card.transform, "NASIL OYNANIR", 46, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -120), new Vector2(-60, -44), Palette.Amber).characterSpacing = 8;
            Text("Story", card.transform,
                "Soğuk bir hücrede uyanıyorsun. Kim olduğunu hatırlamıyorsun.\n" +
                "<color=#8A9099>Bu binada yedi kat var ve tek çıkış yolu aşağıya inen asansör.</color>\n\n" +
                "<color=#E0A33A>AMAÇ</color>\n" +
                "Her katta ipucu topla, insanlarla konuş ve katın bekçisini geç. Bekçi seni onaylayınca asansör açılır ve bir alt kata inersin.\n" +
                "<color=#8A9099>Sol üstteki <color=#E0A33A>HEDEF</color> yazısı sana sıradaki işi söyler. Takılırsan <color=#E0A33A>H</color> tuşuna bas.</color>",
                27, TextAlignmentOptions.TopLeft, new Vector2(0, 0), new Vector2(0.55f, 1), new Vector2(60, 110), new Vector2(-20, -140), text);
            Text("Controls", card.transform,
                "<color=#E0A33A>KONTROLLER</color>\n" +
                "<color=#E0A33A>W A S D</color><pos=32%>yürü\n" +
                "<color=#E0A33A>Fare</color><pos=32%>etrafına bak\n" +
                "<color=#E0A33A>Shift</color><pos=32%>koş (basılı tut)\n" +
                "<color=#E0A33A>Space</color><pos=32%>zıpla\n" +
                "<color=#E0A33A>C</color><pos=32%>eğil (sessiz yürü)\n" +
                "<color=#E0A33A>E</color><pos=32%>incele / konuş / kullan\n" +
                "<color=#E0A33A>1 2 3 4</color><pos=32%>konuşmada cevap seç\n" +
                "<color=#E0A33A>Tab</color><pos=32%>defter (ipuçların)\n" +
                "<color=#E0A33A>H</color><pos=32%>ipucu\n" +
                "<color=#E0A33A>Esc</color><pos=32%>duraklat\n\n" +
                "<size=85%><color=#8A9099>Üstteki pusula: <color=#E0A33A>K</color> kuzey, <color=#E0A33A>D</color> doğu, <color=#E0A33A>G</color> güney, <color=#E0A33A>B</color> batı</color></size>",
                27, TextAlignmentOptions.TopLeft, new Vector2(0.58f, 0), new Vector2(1, 1), new Vector2(0, 110), new Vector2(-60, -140), text);
            Text("Continue", card.transform, "Başlamak için  <color=#E0A33A>[E]</color>  veya  <color=#E0A33A>[Space]</color>", 28, TextAlignmentOptions.Bottom,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(60, 36), new Vector2(-60, 90), muted);

            ui.gameObject.AddComponent<TutorialGuide>().Configure(input, player, Group(introBg.gameObject),
                Group(tip.gameObject), tipText, Group(hint.gameObject), hintText);
        }

        private static void BuildUI(PlayerInputReader input, PlayerInteractor interactor)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));
            // A click on empty space must not leave the keyboard without a selected button.
            es.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;

            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            Transform ui = canvasGo.transform;
            Color text = new Color(0.88f, 0.87f, 0.84f);
            Color muted = new Color(0.54f, 0.56f, 0.6f);

            // ---- HUD ----
            RectTransform hud = Rect("HUD", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TMP_Text floorLabel = Text("Floor", hud, "KAT 7", 24, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -90), new Vector2(900, -40), muted);
            floorLabel.characterSpacing = 6;
            Panel("ObjectiveBar", hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -100), new Vector2(52, -190), Palette.Amber);
            TMP_Text objective = Text("Objective", hud, "", 28, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(66, -230), new Vector2(760, -96), text);
            Image promptBg = Panel("Prompt", hud, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-420, 150), new Vector2(420, 210), new Color(0.05f, 0.06f, 0.08f, 0.75f));
            TMP_Text prompt = Text("PromptText", promptBg.transform, "", 28, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, text);
            TMP_Text note = Text("Notification", hud, "", 28, TextAlignmentOptions.Top, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-520, -330), new Vector2(520, -230), text);
            TMP_Text title = Text("FloorTitle", hud, "", 76, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-900, -60), new Vector2(900, 340), text);
            title.characterSpacing = 8;
            Panel("Crosshair", hud, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-3, -3), new Vector2(3, 3), new Color(1, 1, 1, 0.35f));
            var hudCtl = hud.gameObject.AddComponent<HUDController>();
            hudCtl.Configure(Group(hud.gameObject), floorLabel, objective, prompt, Group(promptBg.gameObject), note,
                Group(note.gameObject), title, Group(title.gameObject), interactor);
            Text("Controls", hud, "<color=#E0A33A>WASD</color> yürü   <color=#E0A33A>Shift</color> koş   <color=#E0A33A>C</color> eğil   <color=#E0A33A>E</color> etkileşim   <color=#E0A33A>Tab</color> defter   <color=#E0A33A>H</color> ipucu   <color=#E0A33A>Esc</color> duraklat",
                18, TextAlignmentOptions.BottomRight, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-1100, 24), new Vector2(-40, 60), muted);

            // Compass strip, top centre above the detection bar.
            RectTransform compass = Rect("Compass", hud, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-200, -40), new Vector2(200, -10));
            string[] names = { "K", "KD", "D", "GD", "G", "GB", "B", "KB" };
            var marks = new TMP_Text[8];
            var bearings = new float[8];
            for (int i = 0; i < 8; i++)
            {
                bool main = i % 2 == 0;
                marks[i] = Text("Mark_" + names[i], compass, names[i], main ? 24 : 16, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-30, -15), new Vector2(30, 15), main ? text : muted);
                bearings[i] = i * 45f;
            }
            Panel("Needle", compass, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-9, -3), new Vector2(9, -1), Palette.Amber);
            compass.gameObject.AddComponent<CompassUI>().Configure(marks, bearings);

            // ---- Dialogue ----
            RectTransform dlg = Rect("Dialogue", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image box = Panel("Box", dlg, new Vector2(0.12f, 0), new Vector2(0.88f, 0), new Vector2(0, 40), new Vector2(0, 300), new Color(0.04f, 0.05f, 0.06f, 0.9f));
            Panel("Accent", box.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -3), Vector2.zero, Palette.Amber);
            TMP_Text speaker = Text("Speaker", box.transform, "", 26, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -60), new Vector2(-40, -18), Palette.Amber);
            speaker.characterSpacing = 5;
            TMP_Text body = Text("Body", box.transform, "", 32, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(40, 40), new Vector2(-40, -70), text);
            TMP_Text hint = Text("Hint", box.transform, "", 22, TextAlignmentOptions.BottomRight, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-300, 14), new Vector2(-30, 44), muted);
            var buttons = new List<Button>();
            for (int i = 0; i < 4; i++)
            {
                float y = 320 + (3 - i) * 72;
                buttons.Add(Button($"Choice{i + 1}", dlg, "", new Vector2(0.12f, 0), new Vector2(0.88f, 0), new Vector2(0, y), new Vector2(0, y + 62), 28, hoverSelects: false));
            }
            dlg.gameObject.AddComponent<DialogueUI>().Configure(Group(dlg.gameObject), speaker, body, hint, buttons, input);

            // ---- Inspect (document) ----
            Image inspectBg = Panel("Inspect", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.82f));
            Image paper = Panel("Paper", inspectBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-520, -380), new Vector2(520, 380), Palette.Paper);
            TMP_Text inspectTitle = Text("Title", paper.transform, "", 40, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -120), new Vector2(-60, -50), Palette.Ink);
            TMP_Text inspectBody = Text("Body", paper.transform, "", 30, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(60, 80), new Vector2(-60, -140), Palette.Ink);
            Text("Hint", paper.transform, "[E] kapat", 22, TextAlignmentOptions.BottomRight, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-300, 24), new Vector2(-40, 60), Palette.Ink * 0.7f);
            inspectBg.gameObject.AddComponent<InspectPanel>().Configure(Group(inspectBg.gameObject), inspectTitle, inspectBody, input);

            // ---- Journal ----
            Image journalBg = Panel("Journal", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.85f));
            Image journal = Panel("Book", journalBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-720, -440), new Vector2(720, 440), new Color(0.08f, 0.09f, 0.1f, 0.98f));
            Text("Title", journal.transform, "DEFTER  <size=60%><color=#8A9099>topladığın ipuçları</color></size>", 40, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -110), new Vector2(-60, -40), Palette.Amber);
            TMP_Text journalList = Text("List", journal.transform, "", 26, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(60, 70), new Vector2(-60, -130), text);
            Text("Hint", journal.transform, "[Tab] kapat", 22, TextAlignmentOptions.BottomRight, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-300, 20), new Vector2(-40, 56), muted);
            journalBg.gameObject.AddComponent<JournalUI>().Configure(Group(journalBg.gameObject), journalList, input);

            // ---- Tutorial: intro card, step tips, hint box ----
            BuildTutorial(ui, input, interactor.transform, text, muted);

            // ---- Pause ----
            Image pauseBg = Panel("Pause", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.04f, 0.85f));
            Text("Title", pauseBg.transform, "DURAKLATILDI", 64, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-600, 160), new Vector2(600, 280), text).characterSpacing = 10;
            Button resume = Button("Resume", pauseBg.transform, "Devam et", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, 60), new Vector2(220, 125));
            Button settings = Button("Settings", pauseBg.transform, "Ayarlar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -20), new Vector2(220, 45));
            Button restart = Button("Restart", pauseBg.transform, "Son kayda dön", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -100), new Vector2(220, -35));
            Button toMenu = Button("MainMenu", pauseBg.transform, "Kaydet ve ana menü", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -180), new Vector2(220, -115));
            Button quit = Button("Quit", pauseBg.transform, "Oyundan çık", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -260), new Vector2(220, -195));
            var pause = pauseBg.gameObject.AddComponent<PauseMenu>();
            pause.Configure(Group(pauseBg.gameObject), resume, restart, quit, settings, input);
            pause.SetMainMenuButton(toMenu);

            // ---- Settings ----
            BuildSettings(ui, text, muted);

            // ---- Performance overlay (F3) ----
            TMP_Text perf = Text("PerfOverlay", ui, "", 20, TextAlignmentOptions.TopRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-900, -110), new Vector2(-30, -20), new Color(0.6f, 0.95f, 0.6f));
            ui.gameObject.AddComponent<PerformanceMonitor>().Configure(perf);

            // ---- Overlay (game over / ending) ----
            Image overlay = Panel("Overlay", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.01f, 0.015f, 0.97f));
            TMP_Text oTitle = Text("Title", overlay.transform, "", 70, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-900, 180), new Vector2(900, 320), text);
            oTitle.characterSpacing = 10;
            TMP_Text oBody = Text("Body", overlay.transform, "", 30, TextAlignmentOptions.Top, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-700, -160), new Vector2(700, 160), text);
            Button oRestart = Button("Restart", overlay.transform, "Yeniden başla", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460, -300), new Vector2(-20, -230));
            Button oQuit = Button("Quit", overlay.transform, "Oyundan çık", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20, -300), new Vector2(460, -230));
            overlay.gameObject.AddComponent<ScreenOverlayUI>().Configure(Group(overlay.gameObject), oTitle, oBody, oRestart, oQuit);
        }

        /// <summary>Detection meter (top centre) and the capture fade. Drawn above the HUD, below menus.</summary>
        private static void BuildStealthUI(GameObject systems, GameObject player)
        {
            Transform ui = Object.FindFirstObjectByType<Canvas>().transform;
            Transform hud = ui.Find("HUD");
            Color text = new Color(0.88f, 0.87f, 0.84f);

            RectTransform threat = Rect("Threat", hud, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-180, -120), new Vector2(180, -40));
            TMP_Text state = Text("State", threat, "", 22, TextAlignmentOptions.Bottom, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -34), Vector2.zero, text);
            state.characterSpacing = 6;
            Panel("Track", threat, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -8), new Vector2(0, -2), new Color(0, 0, 0, 0.55f));
            Image fill = Panel("Fill", threat, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -8), new Vector2(0, -2), Palette.Amber);
            fill.sprite = WhiteSprite();
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0f;
            TMP_Text posture = Text("Posture", threat, "", 18, TextAlignmentOptions.Top, new Vector2(0, 0), new Vector2(1, 0), new Vector2(-100, -20), new Vector2(100, 14), new Color(0.6f, 0.62f, 0.66f));
            var threatGroup = Group(threat.gameObject);
            threatGroup.alpha = 0f;
            threat.gameObject.AddComponent<ThreatHUD>().Configure(threatGroup, fill, state, posture);

            // Capture fade sits just above the HUD (sibling right after it), under dialogue and menus.
            Image fadeImg = Panel("CaptureFade", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 1));
            fadeImg.transform.SetSiblingIndex(hud.GetSiblingIndex() + 1);
            TMP_Text fadeLabel = Text("Line", fadeImg.transform, "", 34, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-800, -80), new Vector2(800, 80), text);
            fadeLabel.fontStyle = FontStyles.Italic;
            systems.AddComponent<CaptureManager>().Configure(Group(fadeImg.gameObject), fadeLabel,
                player.GetComponentInChildren<CharacterAnimator>());
        }

        /// <summary>Terminal code entry: status column on the left, keypad on the right.</summary>
        private static void BuildKeypadUI()
        {
            Transform ui = Object.FindFirstObjectByType<Canvas>().transform;
            Color text = new Color(0.88f, 0.87f, 0.84f);
            Color green = new Color(0.45f, 1f, 0.6f);
            Image bg = Panel("Keypad", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.8f));
            // Keep it under the pause menu: place right after the inspect panel.
            Transform inspect = ui.Find("Inspect");
            if (inspect != null) bg.transform.SetSiblingIndex(inspect.GetSiblingIndex() + 1);
            Image screen = Panel("Screen", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-760, -380), new Vector2(760, 380), new Color(0.02f, 0.05f, 0.03f, 0.97f));
            Panel("Accent", screen.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -3), Vector2.zero, green * 0.8f);
            Text("Title", screen.transform, "KAMERA DÖNGÜ TERMİNALİ", 34, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(50, -90), new Vector2(-50, -30), green).characterSpacing = 6;
            TMP_Text status = Text("Status", screen.transform, "", 30, TextAlignmentOptions.TopLeft, new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(50, 160), new Vector2(-20, -120), green);
            TMP_Text feedback = Text("Feedback", screen.transform, "", 26, TextAlignmentOptions.BottomLeft, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(50, 40), new Vector2(-20, 170), text);
            TMP_Text entry = Text("Entry", screen.transform, "", 54, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(40, -210), new Vector2(-50, -120), green);
            entry.characterSpacing = 10;

            var digits = new Button[10];
            // 3×3 grid of 1-9, then 0 under the middle column.
            for (int d = 1; d <= 9; d++)
            {
                int r = (d - 1) / 3, col = (d - 1) % 3;
                float x = 120 + col * 150, y = -260 - r * 110;
                digits[d] = Button("Key" + d, screen.transform, d.ToString(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, y - 95), new Vector2(x + 135, y), 40);
            }
            digits[0] = Button("Key0", screen.transform, "0", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(270, -685), new Vector2(405, -590), 40);
            Button clear = Button("Clear", screen.transform, "Sil", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(120, -685), new Vector2(255, -590), 30);
            Button enter = Button("Enter", screen.transform, "Gir", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(420, -685), new Vector2(555, -590), 30);
            Button close = Button("Close", screen.transform, "Kapat [Esc]", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-290, -95), new Vector2(-40, -35), 24);
            Text("Help", screen.transform, "klavye: rakamlar · Enter · Backspace", 20, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(40, -250), new Vector2(-50, -215), new Color(0.54f, 0.56f, 0.6f));

            AudioSource beep = bg.gameObject.AddComponent<AudioSource>();
            beep.clip = A["SFX_KeypadBeep"]; beep.playOnAwake = false; beep.spatialBlend = 0f; beep.volume = 0.5f;
            bg.gameObject.AddComponent<KeypadUI>().Configure(Group(bg.gameObject), status, entry, feedback, digits, clear, enter, close, beep);
        }

        private static void FillClueDatabase(InventoryManager inventory)
        {
            var so = new SerializedObject(inventory);
            SerializedProperty list = so.FindProperty("clueDatabase");
            list.ClearArray();
            foreach (string guid in AssetDatabase.FindAssets("t:ClueData"))
            {
                var clue = AssetDatabase.LoadAssetAtPath<ClueData>(AssetDatabase.GUIDToAssetPath(guid));
                if (clue == null) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = clue;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[Builder] clue database: {list.arraySize} clues");
        }

        /// <summary>Title screen, new-game confirmation, credits and the loading card.</summary>
        private static void BuildMainMenu()
        {
            Transform ui = Object.FindFirstObjectByType<Canvas>().transform;
            Color text = new Color(0.88f, 0.87f, 0.84f);
            Color muted = new Color(0.54f, 0.56f, 0.6f);

            // Save indicator (HUD, bottom left)
            TMP_Text saved = Text("SaveIndicator", ui.Find("HUD"), "● Kaydedildi", 20, TextAlignmentOptions.BottomLeft, new Vector2(0, 0), new Vector2(0, 0), new Vector2(48, 24), new Vector2(400, 56), muted);
            saved.gameObject.AddComponent<SaveIndicator>().Configure(saved);

            // ---- title screen: dark gradient on the left, the live scene breathing behind it ----
            Image menuBg = Panel("MainMenu", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.012f, 0.016f, 0.55f));
            Panel("LeftShade", menuBg.transform, Vector2.zero, new Vector2(0.48f, 1), Vector2.zero, Vector2.zero, new Color(0.01f, 0.012f, 0.016f, 0.85f));
            Text("Title", menuBg.transform, "THE DESCENT", 104, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(0.6f, 1), new Vector2(120, -330), new Vector2(0, -170), text).characterSpacing = 14;
            Text("Subtitle", menuBg.transform, "Yedi kat. Tek bir asansör. Ve kim olduğunu hatırlamayan biri.", 28, TextAlignmentOptions.TopLeft,
                new Vector2(0, 1), new Vector2(0.6f, 1), new Vector2(124, -390), new Vector2(0, -335), muted);
            Panel("Rule", menuBg.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(124, -410), new Vector2(300, -406), Palette.Amber);

            Vector2 a = new Vector2(0, 0.5f);
            Button cont = Button("Continue", menuBg.transform, "Devam et", a, a, new Vector2(120, 40), new Vector2(560, 110), 32);
            TMP_Text contInfo = Text("ContinueInfo", menuBg.transform, "", 22, TextAlignmentOptions.MidlineLeft, a, a, new Vector2(590, 30), new Vector2(1100, 120), text);
            Button newGame = Button("NewGame", menuBg.transform, "Yeni oyun", a, a, new Vector2(120, -50), new Vector2(560, 20), 32);
            Button settings = Button("Settings", menuBg.transform, "Ayarlar", a, a, new Vector2(120, -140), new Vector2(560, -70), 32);
            Button creditsBtn = Button("Credits", menuBg.transform, "Emeği geçenler", a, a, new Vector2(120, -230), new Vector2(560, -160), 32);
            Button quit = Button("Quit", menuBg.transform, "Çıkış", a, a, new Vector2(120, -320), new Vector2(560, -250), 32);
            TMP_Text error = Text("Error", menuBg.transform, "", 22, TextAlignmentOptions.TopLeft, a, a, new Vector2(124, -400), new Vector2(1100, -340), new Color(0.9f, 0.45f, 0.35f));
            Text("Version", menuBg.transform, "sürüm 1.0 · Kat 7–1 · iki son", 18, TextAlignmentOptions.BottomLeft, Vector2.zero, Vector2.zero, new Vector2(124, 30), new Vector2(1000, 60), muted);

            // ---- confirm: new game over an existing save ----
            Image confirmBg = Panel("ConfirmNewGame", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.85f));
            Image confirmCard = Panel("Card", confirmBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-560, -200), new Vector2(560, 200), new Color(0.07f, 0.08f, 0.1f, 0.98f));
            Panel("Accent", confirmCard.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero, Palette.Amber);
            Text("Text", confirmCard.transform, "Yeni oyun başlatılsın mı?\n<size=75%><color=#8A9099>Mevcut kayıt silinecek. Bu geri alınamaz.</color></size>", 36, TextAlignmentOptions.Center,
                new Vector2(0, 0.4f), new Vector2(1, 1), new Vector2(40, 0), new Vector2(-40, -30), text);
            Button yes = Button("Yes", confirmCard.transform, "Evet, yeni oyun", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-470, 40), new Vector2(-20, 110), 28);
            Button no = Button("No", confirmCard.transform, "Vazgeç", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(20, 40), new Vector2(470, 110), 28);

            // ---- credits ----
            Image creditsBg = Panel("Credits", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.012f, 0.016f, 0.96f));
            Text("Title", creditsBg.transform, "EMEĞİ GEÇENLER", 52, TextAlignmentOptions.Top, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-700, -200), new Vector2(700, -110), Palette.Amber).characterSpacing = 10;
            Text("Body", creditsBg.transform,
                "<color=#8A9099>Oyun tasarımı ve yapım</color>\nNaciye Nur Akkuş\n\n" +
                "<color=#8A9099>Kod, hikâye metinleri, 3B modeller ve ses efektlerinde yardımcı</color>\nClaude (Anthropic)\n\n" +
                "<color=#8A9099>Araçlar</color>\nUnity 6 · Universal Render Pipeline · Cinemachine · AI Navigation\nBlender\n\n" +
                "<color=#8A9099>Yazı tipi</color>\nLiberation Sans (SIL Open Font License 1.1)\n\n" +
                "<color=#8A9099>Sesler</color>\nBu proje için prosedürel olarak üretildi.\n\n" +
                "<size=80%><color=#8A9099>Bütün karakterler, mekânlar ve olaylar kurgudur.</color></size>",
                28, TextAlignmentOptions.Top, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-700, -900), new Vector2(700, -230), text);
            Button creditsBack = Button("Back", creditsBg.transform, "Geri", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-160, 60), new Vector2(160, 125), 28);

            // ---- loading card ----
            Image loadingBg = Panel("Loading", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.008f, 0.01f, 0.012f, 1f));
            TMP_Text loadingText = Text("Floor", loadingBg.transform, "", 72, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-900, -120), new Vector2(900, 160), text);
            loadingText.characterSpacing = 10;
            Text("Label", loadingBg.transform, "YÜKLENİYOR", 22, TextAlignmentOptions.Bottom, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-400, 80), new Vector2(400, 120), muted).characterSpacing = 12;

            var mm = menuBg.gameObject.AddComponent<MainMenu>();
            mm.Configure(Group(menuBg.gameObject), cont, newGame, settings, creditsBtn, quit, contInfo,
                Group(confirmBg.gameObject), yes, no, Group(creditsBg.gameObject), creditsBack, Group(loadingBg.gameObject), loadingText, error);

            // Menus must draw above everything, but the settings screen must draw above the menu.
            Transform settingsPanel = ui.Find("Settings");
            if (settingsPanel != null) settingsPanel.SetAsLastSibling();
            loadingBg.transform.SetAsLastSibling();
        }

        private static Sprite whiteSprite;
        /// <summary>Filled images need a sprite; Unity's built-in UI sprite is enough.</summary>
        private static Sprite WhiteSprite()
        {
            if (whiteSprite == null) whiteSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            return whiteSprite;
        }

        // =====================================================================================
        //  GUARDS
        // =====================================================================================
        private const string GuardFolder = "Assets/_Project/Data/Guards";

        /// <summary>Create or update a guard tuning asset (kept on disk so designers can tweak it).</summary>
        public static GuardConfig GuardAsset(string file, System.Action<GuardConfig> setup)
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data")) AssetDatabase.CreateFolder("Assets/_Project", "Data");
            if (!AssetDatabase.IsValidFolder(GuardFolder)) AssetDatabase.CreateFolder("Assets/_Project/Data", "Guards");
            string path = $"{GuardFolder}/{file}.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<GuardConfig>(path);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GuardConfig>();
                setup(cfg);
                AssetDatabase.CreateAsset(cfg, path);
            }
            else
            {
                setup(cfg);
                EditorUtility.SetDirty(cfg);
            }
            return cfg;
        }

        /// <summary>A guard: humanoid body in a dark uniform, NavMeshAgent, torch, voice, patrol route.</summary>
        private static GuardAI Guard(string name, Transform parent, Vector3 pos, float yaw, GuardConfig cfg, Vector3[] route, Material uniform)
        {
            GameObject g = Character(name, parent, pos, yaw, uniform, 1.06f, -2f);
            var capsule = g.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0, 0.95f, 0); capsule.height = 1.9f; capsule.radius = 0.3f;
            return AddGuardBrain(g, parent, cfg, route);
        }

        /// <summary>Turns a character into a guard: agent, footsteps, torch, route and the shared AI.</summary>
        private static GuardAI AddGuardBrain(GameObject g, Transform parent, GuardConfig cfg, Vector3[] route)
        {
            var agent = g.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f; agent.height = 1.9f; agent.speed = cfg.patrolSpeed; agent.angularSpeed = 360f; agent.acceleration = 10f;
            agent.stoppingDistance = 0.4f; agent.autoBraking = true;
            agent.enabled = false; // enabled in GuardAI.Start, after the NavMesh is registered

            AudioSource steps = g.AddComponent<AudioSource>();
            steps.spatialBlend = 1f; steps.minDistance = 2f; steps.maxDistance = 20f; steps.playOnAwake = false;
            g.AddComponent<FootstepAudio>().Configure(Steps(), 0.55f);

            Light torch = null;
            if (cfg.torch)
            {
                torch = SpotLight("Torch", g.transform, new Vector3(0.15f, 1.45f, 0.25f), new Vector3(12f, 0, 0), cfg.torchColor, 18f, cfg.viewDistance, cfg.viewAngle, false);
                torch.shadows = LightShadows.None;
            }

            var routeRoot = Group(g.name + "_Route", parent).transform;
            var points = new Transform[route.Length];
            for (int i = 0; i < route.Length; i++) points[i] = Group("P" + i, routeRoot, route[i]).transform;

            var ai = g.AddComponent<GuardAI>();
            ai.Configure(cfg, points, 1 << LayerEnvironment, torch, steps, A["SFX_Voice_2"], A["SFX_Voice_3"]);
            return ai;
        }

        /// <summary>A named spot with a facing direction (hiding place, post, corner).</summary>
        private static Transform Spot(string name, Transform parent, Vector3 pos, float yaw)
        {
            Transform t = Group(name, parent, pos).transform;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        // =====================================================================================
        //  NAVIGATION & BUILD SETTINGS
        // =====================================================================================
        private static void BakeNavMesh(GameObject floorRoot)
        {
            var surface = floorRoot.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << LayerEnvironment;
            surface.BuildNavMesh();
            string path = $"Assets/_Project/Scenes/Game/NavMesh_{floorRoot.name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
        }

        private static void AddSceneToBuild(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path || s.path == "Assets/Scenes/SampleScene.unity");
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
