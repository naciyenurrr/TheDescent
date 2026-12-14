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

            // ---------------- world ----------------
            Transform world = new GameObject("[World]").transform;
            Transform shaft = Group("Shaft", world).transform;
            BuildShaft(shaft);

            GameObject floor7 = Group("Floor_07_Registry", world, new Vector3(0, FloorY(7), 0));
            GameObject floor6 = Group("Floor_06_Greenhouse", world, new Vector3(0, FloorY(6), 0));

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
            Transform spawn6 = Group("PlayerSpawn", floor6.transform, new Vector3(0, 0, -6)).transform;
            BuildFloor6(floor6.transform, elevator);

            floorManager.Configure(new List<FloorEntry>
            {
                new FloorEntry { data = content.floor7, root = floor7, spawnPoint = spawn7 },
                new FloorEntry { data = content.floor6, root = floor6, spawnPoint = spawn6 },
            }, 7);

            // ---------------- post-processing ----------------
            BuildVolume();

            // ---------------- performance & graphics options ----------------
            systems.AddComponent<LightBudget>().Configure(cam.transform);
            systems.AddComponent<GraphicsSettingsManager>().Configure(Object.FindFirstObjectByType<Volume>(), cam);

            // ---------------- UI ----------------
            BuildUI(input, interactor);
            BuildStealthUI(systems, player);

            var ending = systems.AddComponent<FlagEndingTrigger>();
            ending.Configure(ContentFactory.ArrivedF6, "BÖLÜM I — SON",
                "Asansör altıncı katta durdu. Kapılar açıldığında nemli toprak kokusu yüzüne çarptı.\n\n" +
                "Kayıt Memuru'nun son sözleri kulağında: \"Aşağıda seni hatırlayan biri var.\"\n\n" +
                "<size=70%><color=#8A9099>Milestone 1 burada bitiyor. Kat 6–1 geliştirme aşamasında.</color></size>");

            // ---------------- navigation ----------------
            BakeNavMesh(floor7);
            BakeNavMesh(floor6);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = content.floor7.ambientColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = content.floor7.fogColor;
            RenderSettings.fogDensity = content.floor7.fogDensity;

            // ---------------- static batching, shadow casters, occlusion ----------------
            SceneOptimizer.Optimize();

            System.IO.Directory.CreateDirectory("Assets/_Project/Scenes/Game");
            EditorSceneManager.SaveScene(scene, ScenePath);
            SceneOptimizer.BakeOcclusion();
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
            };

            // Point every FBX's Blender material slots at these URP materials.
            var remap = new Dictionary<string, Material>();
            foreach (string key in new[] { "M_Concrete", "M_Steel", "M_Rust", "M_Fabric", "M_Dark", "M_Amber", "M_LightPanel", "M_Wood", "M_Paper", "M_Suit", "M_Skin", "M_Boot", "M_Patch" })
                remap[key] = M[key];
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art" }))
                RemapModelMaterials(AssetDatabase.GUIDToAssetPath(guid), remap);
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
            foreach (int f in new[] { 7, 6 })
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
            Model("SM_RegistrarDesk", props, new Vector3(0, 0, -7.2f), 180f);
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
            Inspect(f, "SealedDoorNote", new Vector3(0, 1.6f, 9.5f), new Vector3(1.6f, 1.6f, 0.2f), "İncele",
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
                plate.transform.rotation = Quaternion.Euler(0, 90f, 0);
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
        private static void BuildFloor6(Transform f, ElevatorController elevator)
        {
            float o = ShaftHalf + WallT;
            Transform geo = Group("Geometry", f).transform;
            BoxMinMax("Floor", geo, new Vector3(-8, -0.4f, -14), new Vector3(8, 0, -o), M["Floor"]);
            BoxMinMax("Ceiling", geo, new Vector3(-8.4f, 5f, -14.4f), new Vector3(8.4f, 5.4f, -o), M["ConcreteDark"]);
            BoxMinMax("Wall_W", geo, new Vector3(-8.4f, 0, -14.4f), new Vector3(-8, 5f, -o), M["Concrete"]);
            BoxMinMax("Wall_E", geo, new Vector3(8, 0, -14.4f), new Vector3(8.4f, 5f, -o), M["Concrete"]);
            BoxMinMax("Wall_S", geo, new Vector3(-8, 0, -14.4f), new Vector3(8, 5f, -14), M["Concrete"]);
            BoxMinMax("Wall_N_L", geo, new Vector3(-8, 0, -o), new Vector3(-o, 5f, -o + 0.4f), M["Concrete"]);
            BoxMinMax("Wall_N_R", geo, new Vector3(o, 0, -o), new Vector3(8, 5f, -o + 0.4f), M["Concrete"]);
            // Planter beds: the "greenhouse" with no sun
            for (int i = 0; i < 3; i++)
            {
                float x = -5f + i * 5f;
                BoxMinMax("Planter", geo, new Vector3(x - 1.2f, 0, -12.5f), new Vector3(x + 1.2f, 0.6f, -9f), M["M_Wood"]);
                for (int k = 0; k < 6; k++)
                {
                    GameObject plant = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    plant.name = "Plant";
                    plant.transform.SetParent(geo, false);
                    plant.transform.localPosition = new Vector3(x - 0.8f + (k % 3) * 0.8f, 0.9f, -12f + (k / 3) * 2f);
                    plant.transform.localScale = new Vector3(0.35f, 0.4f + 0.1f * k % 3, 0.35f);
                    plant.GetComponent<Renderer>().sharedMaterial = M["M_Plant"];
                    Object.DestroyImmediate(plant.GetComponent<Collider>());
                }
            }
            var sign = new GameObject("Sign");
            sign.transform.SetParent(f, false);
            sign.transform.localPosition = new Vector3(0, 3.6f, -13.9f);
            var tmp = sign.AddComponent<TextMeshPro>();
            tmp.font = UIFont; tmp.text = "KAT 6 — SERA"; tmp.fontSize = 6; tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Palette.Moss * 1.6f; tmp.rectTransform.sizeDelta = new Vector2(10, 2);
            sign.transform.localRotation = Quaternion.Euler(0, 180, 0);

            Transform lights = Group("Lights", f).transform;
            for (int i = 0; i < 3; i++)
            {
                Light l = PointLight("GrowLight_" + i, lights, new Vector3(-5f + i * 5f, 4f, -10.5f), new Color(0.7f, 0.4f, 0.9f), 14f, 8f, i == 1);
                l.gameObject.AddComponent<FlickeringLight>().Configure(0.12f, 3f, 0.04f);
            }

            // Test patrol for the guard AI (Floor 6 is rebuilt per the design document in the next phase).
            GuardConfig standard = GuardAsset("Guard_Standart", c =>
            {
                c.displayName = "Gardiyan";
                c.viewDistance = 12f; c.viewAngle = 95f; c.secondsToDetect = 1.2f;
                c.hearing = 1f; c.patrolSpeed = 1.3f; c.chaseSpeed = 4.2f;
            });
            Guard("Guard_F6", f, new Vector3(-6.5f, 0, -5f), 90f, standard,
                new[] { new Vector3(-6.5f, 0, -5f), new Vector3(6.5f, 0, -5f), new Vector3(6.5f, 0, -13.2f), new Vector3(-6.5f, 0, -13.2f) },
                M["M_Suit_Guard"]);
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
            var anim = model.AddComponent<ProceduralHumanoidAnimator>();
            anim.Slouch = slouch;
            Group("TalkPoint", root.transform, new Vector3(0, 1.5f * scale, 0));
            return root;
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
            model.AddComponent<ProceduralHumanoidAnimator>();

            Transform target = Group("CameraTarget", player.transform, new Vector3(0, 1.55f, 0)).transform;
            Group("Eye", player.transform, new Vector3(0, 1.6f, 0));
            var rig = player.AddComponent<PlayerCameraRig>();
            rig.Configure(input, target);

            AudioSource steps = player.AddComponent<AudioSource>();
            steps.spatialBlend = 0.5f; steps.playOnAwake = false;
            var footsteps = player.AddComponent<FootstepAudio>();
            footsteps.Configure(Steps(), 0.45f);
            player.AddComponent<PlayerNoise>().Configure(controller, footsteps);
            player.AddComponent<PlayerPresentation>().Configure(controller, interactor, model.GetComponent<ProceduralHumanoidAnimator>());
            return (player, input, interactor, target);
        }

        private static (Camera, CinemachineImpulseSource) BuildCamera(Transform followTarget, PlayerCameraRig rig)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 120f;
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
            Image card = Panel("Card", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-640, -440), new Vector2(640, 440), new Color(0.07f, 0.08f, 0.1f, 0.98f));
            Panel("Accent", card.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero, Palette.Amber);
            Text("Title", card.transform, "AYARLAR  <size=55%><color=#8A9099>grafik</color></size>", 44, TextAlignmentOptions.TopLeft,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -110), new Vector2(-60, -40), Palette.Amber).characterSpacing = 6;

            var views = new List<SettingsMenu.RowView>();
            for (int i = 0; i < 8; i++)
            {
                float top = -140 - i * 74;
                RectTransform row = Rect($"Row{i}", card.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, top - 62), new Vector2(-60, top));
                if (i % 2 == 0) Panel("Stripe", row, Vector2.zero, Vector2.one, new Vector2(-16, 0), new Vector2(16, 0), new Color(1, 1, 1, 0.025f));
                TMP_Text label = Text("Label", row, "", 28, TextAlignmentOptions.MidlineLeft, Vector2.zero, new Vector2(0.5f, 1), Vector2.zero, Vector2.zero, text);
                Button prev = Button("Prev", row, "<", new Vector2(0.52f, 0.5f), new Vector2(0.52f, 0.5f), new Vector2(0, -26), new Vector2(56, 26), 28);
                TMP_Text value = Text("Value", row, "", 28, TextAlignmentOptions.Center, new Vector2(0.52f, 0), new Vector2(1, 1), new Vector2(64, 0), new Vector2(-64, 0), Palette.Amber);
                Button next = Button("Next", row, ">", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-56, -26), new Vector2(0, 26), 28);
                views.Add(new SettingsMenu.RowView { label = label, value = value, previous = prev, next = next });
            }
            Button apply = Button("Apply", card.transform, "Uygula", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-560, 40), new Vector2(-320, 104));
            Button back = Button("Back", card.transform, "Geri", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-300, 40), new Vector2(-60, 104));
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
                "<color=#E0A33A>E</color><pos=32%>incele / konuş / kullan\n" +
                "<color=#E0A33A>1 2 3 4</color><pos=32%>konuşmada cevap seç\n" +
                "<color=#E0A33A>Tab</color><pos=32%>defter (ipuçların)\n" +
                "<color=#E0A33A>H</color><pos=32%>ipucu\n" +
                "<color=#E0A33A>Esc</color><pos=32%>duraklat",
                27, TextAlignmentOptions.TopLeft, new Vector2(0.58f, 0), new Vector2(1, 1), new Vector2(0, 110), new Vector2(-60, -140), text);
            Text("Continue", card.transform, "Başlamak için  <color=#E0A33A>[E]</color>  veya  <color=#E0A33A>[Space]</color>", 28, TextAlignmentOptions.Bottom,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(60, 36), new Vector2(-60, 90), muted);

            ui.gameObject.AddComponent<TutorialGuide>().Configure(input, player, Group(introBg.gameObject),
                Group(tip.gameObject), tipText, Group(hint.gameObject), hintText);
        }

        private static void BuildUI(PlayerInputReader input, PlayerInteractor interactor)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));
            _ = es;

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
            TMP_Text note = Text("Notification", hud, "", 28, TextAlignmentOptions.Top, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-700, -200), new Vector2(700, -110), text);
            TMP_Text title = Text("FloorTitle", hud, "", 76, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-900, -60), new Vector2(900, 340), text);
            title.characterSpacing = 8;
            Panel("Crosshair", hud, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-3, -3), new Vector2(3, 3), new Color(1, 1, 1, 0.35f));
            var hudCtl = hud.gameObject.AddComponent<HUDController>();
            hudCtl.Configure(Group(hud.gameObject), floorLabel, objective, prompt, Group(promptBg.gameObject), note,
                Group(note.gameObject), title, Group(title.gameObject), interactor);
            Text("Controls", hud, "<color=#E0A33A>WASD</color> yürü   <color=#E0A33A>Shift</color> koş   <color=#E0A33A>C</color> eğil   <color=#E0A33A>E</color> etkileşim   <color=#E0A33A>Tab</color> defter   <color=#E0A33A>H</color> ipucu   <color=#E0A33A>Esc</color> duraklat",
                18, TextAlignmentOptions.BottomRight, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-1100, 24), new Vector2(-40, 60), muted);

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
                buttons.Add(Button($"Choice{i + 1}", dlg, "", new Vector2(0.12f, 0), new Vector2(0.88f, 0), new Vector2(0, y), new Vector2(0, y + 62), 28));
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
            Button resume = Button("Resume", pauseBg.transform, "Devam et", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, 40), new Vector2(220, 110));
            Button settings = Button("Settings", pauseBg.transform, "Ayarlar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -50), new Vector2(220, 20));
            Button restart = Button("Restart", pauseBg.transform, "Yeniden başla", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -140), new Vector2(220, -70));
            Button quit = Button("Quit", pauseBg.transform, "Oyundan çık", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -230), new Vector2(220, -160));
            pauseBg.gameObject.AddComponent<PauseMenu>().Configure(Group(pauseBg.gameObject), resume, restart, quit, settings, input);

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
                player.GetComponentInChildren<ProceduralHumanoidAnimator>());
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

            var routeRoot = Group(name + "_Route", parent).transform;
            var points = new Transform[route.Length];
            for (int i = 0; i < route.Length; i++) points[i] = Group("P" + i, routeRoot, route[i]).transform;

            var ai = g.AddComponent<GuardAI>();
            ai.Configure(cfg, points, 1 << LayerEnvironment, torch, steps, A["SFX_Voice_2"], A["SFX_Voice_3"]);
            return ai;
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
