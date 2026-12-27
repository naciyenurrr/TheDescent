using System.Collections.Generic;
using System.Linq;
using TheDescent.AI;
using TheDescent.Animation;
using TheDescent.Audio;
using TheDescent.Core;
using TheDescent.Puzzles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TheDescent.EditorTools.SceneKit;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// The enemies that are not people, one per floor: the Eye (6), the Vine (5), the Current (4), the Roll Call (3)
    /// and the Archivist (2). The Registrar (7) and the Shadow (1) are characters and stand in their floors' own methods.
    /// </summary>
    public static partial class GameSceneBuilder
    {
        private static void CreateEnemyMaterials()
        {
            M["M_EyeIris"] = Mat("M_EyeIris", Color.black, 0f, 0.8f, emission: new Color(0.8f, 0.9f, 1f) * 3.5f);
            M["M_EyeBeam"] = TransparentUnlit("M_EyeBeam", new Color(0.8f, 0.9f, 1f, 0.16f), BeamTexture());
            M["M_EyeBeam"].SetFloat("_Cull", 0f); // the player can stand inside the cone
            M["M_Root"] = Surface("M_Root", "Wood", new Color(0.36f, 0.34f, 0.22f), 1.5f);
            M["M_Petal"] = Surface("M_Petal", "Leaf", new Color(0.8f, 0.2f, 0.24f), 1f);
            M["M_FloorLamp"] = Mat("M_FloorLamp", new Color(0.05f, 0.05f, 0.06f), 0f, 0.6f, emission: Color.black);
            M["M_Arc"] = TransparentUnlit("M_Arc", new Color(2.6f, 3.8f, 6f, 1f));
        }

        /// <summary>White, solid at the lamp and gone at the far end.</summary>
        private static Texture2D BeamTexture()
        {
            const string path = "Assets/_Project/Art/Textures/T_Beam.png";
            if (!System.IO.File.Exists(path))
            {
                const int N = 128;
                var tex = new Texture2D(4, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(1f - y / (N - 1f), 1.4f)));
                tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static AudioSource LocalLoop(string name, Transform parent, Vector3 at, AudioClip clip, float near, float far, float blend = 1f)
        {
            GameObject g = Group(name, parent, at);
            AudioSource s = Speaker(g, near, far);
            s.clip = clip; s.loop = true; s.playOnAwake = true; s.volume = 0f; s.spatialBlend = blend;
            return s;
        }

        private static LineRenderer Line(string name, Transform parent, Material material, float start, float end, bool world)
        {
            var l = Group(name, parent).AddComponent<LineRenderer>();
            l.sharedMaterial = material; l.useWorldSpace = world;
            l.startWidth = start; l.endWidth = end; l.numCapVertices = 2; l.numCornerVertices = 2;
            l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false; l.enabled = false;
            return l;
        }

        // ------------------------------------------------------------------ floor 6: the Eye
        private static WatchingEye BuildEye(Transform f, float ceiling)
        {
            Transform root = Group("Eye", f, new Vector3(0, 0, -17.5f)).transform;
            root.gameObject.AddComponent<KeepDynamic>();
            // The rail: a loop under the ceiling, around the tower.
            const float RailY = 7.35f;
            Vector3[] corners = { new Vector3(-8.5f, RailY, -12.4f), new Vector3(8.5f, RailY, -12.4f), new Vector3(8.5f, RailY, -23.2f), new Vector3(-8.5f, RailY, -23.2f) };
            Transform track = Group("EyeRail", f).transform;
            var points = new Transform[corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % corners.Length], min = Vector3.Min(a, b), max = Vector3.Max(a, b);
                points[i] = Group("Rail_" + i, track, a).transform;
                Object.DestroyImmediate(BoxMinMax("Beam", track, min - new Vector3(0.05f, 0.07f, 0.05f), max + new Vector3(0.05f, 0.05f, 0.05f), M["M_Steel"]).GetComponent<Collider>());
                int hangers = Mathf.RoundToInt((max - min).magnitude / 2.8f);
                for (int k = 0; k < hangers; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, k / (float)hangers);
                    Object.DestroyImmediate(BoxMinMax("Hanger", track, new Vector3(p.x - 0.03f, RailY, p.z - 0.03f), new Vector3(p.x + 0.03f, ceiling, p.z + 0.03f), M["M_Dark"]).GetComponent<Collider>());
                }
            }

            Transform carriage = Group("Carriage", root).transform;
            carriage.position = points[0].position;
            Kit(carriage, "EyeTrolley", 0, 0, 0, 0f);
            Transform eye = Group("Eyeball", carriage, new Vector3(0, -1.12f, 0)).transform;
            eye.localRotation = Quaternion.Euler(55f, 0, 0);
            GameObject ball = Kit(eye, "EyeBall", 0, 0, 0, 0f);
            Light beam = SpotLight("EyeLight", eye, new Vector3(0, 0, 0.3f), Vector3.zero, new Color(0.8f, 0.9f, 1f), 420f, 19f, 30f, true);
            const float Length = 12f;
            Transform cone = Group("Cone", eye, new Vector3(0, 0, 0.28f)).transform;
            cone.localScale = new Vector3(Mathf.Tan(15f * Mathf.Deg2Rad) * Length, Mathf.Tan(15f * Mathf.Deg2Rad) * Length, Length);
            Renderer coneRenderer = Model("SM_EyeBeam", cone, Vector3.zero, 0f, false).GetComponentInChildren<Renderer>();
            coneRenderer.shadowCastingMode = ShadowCastingMode.Off; coneRenderer.receiveShadows = false;

            // The yard door: a steel shutter that drops when the Eye raises the alarm.
            Transform doorway = Group("YardShutter", f, new Vector3(0, 0, -9.2f)).transform;
            doorway.gameObject.AddComponent<KeepDynamic>();
            Transform shutter = Group("Panel", doorway).transform;
            Box("Leaf", shutter, new Vector3(0, 1.5f, 0), new Vector3(3.18f, 3f, 0.12f), M["M_GenPaint"]);
            for (int i = 0; i < 5; i++) Object.DestroyImmediate(Box("Rib", shutter, new Vector3(0, 0.3f + i * 0.6f, 0), new Vector3(3.18f, 0.07f, 0.18f), M["M_Dark"]).GetComponent<Collider>());
            Kit(shutter, "Hazard", 0, 1.35f, 0.08f, 0f); Kit(shutter, "Hazard", 0, 1.35f, -0.08f, 180f);

            AudioSource motor = LocalLoop("Motor", carriage, new Vector3(0, -0.4f, 0), A["SFX_EyeServo"], 3f, 26f);
            AudioSource voice = Speaker(Group("Voice", eye), 6f, 60f); voice.spatialBlend = 0.6f;
            var ai = root.gameObject.AddComponent<WatchingEye>();
            ai.Configure(carriage, eye, beam, coneRenderer, ball.GetComponentInChildren<Renderer>(), shutter, points, 1 << LayerEnvironment, ContentFactory.F6LoopSet,
                motor, voice, A["SFX_EyeLock"], A["SFX_Alarm"], A["SFX_DoorSlide"]);
            return ai;
        }

        /// <summary>The switch in the control room and the signal lamp it works, in the far corner of the yard.</summary>
        private static void BuildEyeDecoy(Transform f, WatchingEye eye)
        {
            Kit(f, "EmergencyLamp", 13.97f, 2.6f, -10.6f, 270f);
            Light lamp = PointLight("SignalLamp", f.Find("Lights"), new Vector3(13.3f, 2.6f, -10.6f), Palette.Amber, 9f, 7f);
            GameObject g = Group("SignalSwitch", f, new Vector3(11.3f, 1.15f, -0.6f));
            g.layer = LayerInteractable;
            var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = new Vector3(0.5f, 0.6f, 1.2f);
            Transform spot = Spot("SignalSpot", f, new Vector3(12.8f, 1f, -10.6f), 0f);
            g.AddComponent<EyeDecoy>().Configure(eye, lamp, spot, Speaker(g, 1.5f, 10f), A["SFX_Switch"]);
            SignText(f, "Sign_Signal", "İŞARET LAMBASI", new Vector3(12.4f, 1.12f, -0.6f), 90f, 0.7f, Palette.Amber);
        }

        // ------------------------------------------------------------------ floor 5: the Vine
        private static void BuildVine(Transform f, Transform lights, SteamCloud steam)
        {
            // It broke through the tiles at the end of the main path: the first thing seen from the entrance.
            Transform root = Group("Vine", f, new Vector3(0, 0, -24.5f)).transform;
            root.gameObject.AddComponent<KeepDynamic>();
            Kit(root, "VineHeart", 0, 0, 0, 0f);
            Transform trunk = Group("Trunk", root, new Vector3(0, 1.1f, 0)).transform;
            trunk.gameObject.layer = LayerEnvironment;
            var solid = trunk.gameObject.AddComponent<CapsuleCollider>(); solid.radius = 0.55f; solid.height = 2.4f;
            var petals = new Transform[7];
            for (int i = 0; i < petals.Length; i++)
            {
                petals[i] = Group("Petal_" + i, root, new Vector3(0, 2.08f, 0)).transform;
                petals[i].localRotation = Quaternion.Euler(0, i * 360f / petals.Length, 0) * Quaternion.Euler(8f, 0, 0);
                Kit(petals[i], "VinePetal", 0, 0, 0.05f, 0f);
            }
            Light glow = PointLight("VineGlow", lights, new Vector3(0, 2.7f, -24f), new Color(1f, 0.25f, 0.3f), 0.6f, 6f);
            var shoots = new LineRenderer[7];
            Transform creepers = Group("Shoots", root).transform;
            for (int i = 0; i < shoots.Length; i++) shoots[i] = Line("Shoot_" + i, creepers, M["M_Root"], 0.075f, 0.012f, true);
            AudioSource voice = Speaker(Group("Rustle", root), 2.5f, 18f);
            root.gameObject.AddComponent<CreepingVine>().Configure(shoots, petals, glow, steam, voice, A["SFX_VineCreep"], A["SFX_VineGrab"], A["SFX_StepSoil_2"]);
        }

        // ------------------------------------------------------------------ floor 4: the Current
        private static void BuildLiveFloor(Transform f, Transform lights, PowerGrid grid)
        {
            Transform root = Group("LiveFloor", f).transform;
            root.gameObject.AddComponent<KeepDynamic>();
            const int Strips = 8, PerStrip = 3;
            const float North = -9.8f, South = -30f, Depth = (North - South) / Strips;
            var lamps = new Renderer[Strips];
            var arcs = new LineRenderer[Strips * PerStrip];
            for (int i = 0; i < Strips; i++)
            {
                float z = North - (i + 0.5f) * Depth;
                GameObject lamp = BoxMinMax("StripLamp_" + i, root, new Vector3(-15.9f, 0.002f, z - 0.07f), new Vector3(15.9f, 0.014f, z + 0.07f), M["M_FloorLamp"]);
                Object.DestroyImmediate(lamp.GetComponent<Collider>());
                lamps[i] = lamp.GetComponent<Renderer>(); lamps[i].shadowCastingMode = ShadowCastingMode.Off;
                if (i > 0) // painted seam between two strips
                    Object.DestroyImmediate(BoxMinMax("Seam", root, new Vector3(-15.9f, 0.002f, North - i * Depth - 0.03f), new Vector3(15.9f, 0.008f, North - i * Depth + 0.03f), M["M_FloorPaint"]).GetComponent<Collider>());
                for (int k = 0; k < PerStrip; k++) arcs[i * PerStrip + k] = Line($"Arc_{i}_{k}", root, M["M_Arc"], 0.05f, 0.03f, false);
            }
            // Rubber mats: x, z, width, depth. Islands on the way from both doors to the boiler room.
            Rect[] mats =
            {
                new Rect(0f, -10.8f, 3.6f, 1.8f), new Rect(12f, -10.8f, 2.4f, 1.8f), new Rect(0f, -16f, 2.4f, 2f), new Rect(-12.4f, -13.4f, 2.4f, 2f),
                new Rect(-2f, -21.2f, 2.4f, 2f), new Rect(-9f, -21.6f, 2.4f, 2f), new Rect(-14.7f, -20.5f, 2.4f, 2.4f), new Rect(11.6f, -20.8f, 2.2f, 2.2f),
            };
            foreach (Rect m in mats)
            {
                Vector3 h = new Vector3(m.width * 0.5f, 0, m.height * 0.5f), c = new Vector3(m.x, 0, m.y);
                Object.DestroyImmediate(BoxMinMax("RubberMat", root, c - h, c + h + Vector3.up * 0.022f, M["M_Black"]).GetComponent<Collider>());
                foreach (float s in new[] { -1f, 1f })
                    Object.DestroyImmediate(BoxMinMax("MatEdge", root, c + new Vector3(-h.x, 0, s * h.z - 0.05f), c + new Vector3(h.x, 0.026f, s * h.z + 0.05f), M["M_FloorPaint"]).GetComponent<Collider>());
            }
            var flashes = new Light[3];
            for (int i = 0; i < flashes.Length; i++) flashes[i] = PointLight("ArcFlash_" + i, root, new Vector3(0, 0.7f, -17f), new Color(0.6f, 0.8f, 1f), 0.01f, 8f);
            AudioSource buzz = LocalLoop("Buzz", root, new Vector3(0, 0.3f, -20f), A["SFX_ArcLoop"], 6f, 30f, 0f);
            AudioSource hit = Speaker(Group("Strike", root), 4f, 30f); hit.spatialBlend = 0.4f;
            root.gameObject.AddComponent<LiveFloor>().Configure(grid, mats, lamps, arcs, flashes, buzz, hit, A["SFX_ArcTick"], A["SFX_Zap"]);
            SignText(f, "Sign_Current", "ZEMİN AKIM TAŞIR — SARI YANAN ŞERİDE BASMA", new Vector3(0, 3.55f, -9.35f), 180f, 1.7f, Palette.Amber);
        }

        // ------------------------------------------------------------------ floor 3: the Roll Call
        private static RollCall BuildRollCall(Transform f, Transform lights)
        {
            Vector3 bed = new Vector3(-8.2f, 0, -22.8f);
            GameObject g = Group("RollCall", f, new Vector3(0, 3.5f, -17f));
            AudioSource pa = Speaker(g, 6f, 60f); pa.spatialBlend = 0.2f; pa.volume = 0.9f;
            Transform bunk = Spot("Bunk_41", f, bed + new Vector3(0, 0, 1.5f), 180f);
            SignText(f, "Sign_Bunk41", "41", bed + new Vector3(0, 2.75f, -1.17f), 180f, 3f, Palette.Amber);
            Object.DestroyImmediate(BoxMinMax("Bunk41_Mark", f.Find("Props"), new Vector3(-9.1f, 0.002f, -21.75f), new Vector3(-7.3f, 0.012f, -21.63f), M["M_FloorPaint"]).GetComponent<Collider>());
            Light lamp = SpotLight("Bunk41_Light", lights, bed + new Vector3(0, 3.6f, 1.4f), new Vector3(90, 0, 0), Palette.Amber, 60f, 6f, 60f, false);
            var count = g.AddComponent<RollCall>();
            count.Configure(bunk, lamp, pa, A["SFX_PAChime"], A["SFX_RollTick"]);
            return count;
        }

        // ------------------------------------------------------------------ floor 2: the Archivist
        private static GuardAI BuildArchivist(Transform f, ContentFactory.Content content)
        {
            GuardConfig cfg = GuardAsset("Guard_Arsivci", c =>
            {
                c.displayName = "Arşivci";
                c.viewDistance = 0f; c.peripheralDistance = 1.6f;
                c.hearing = 1.9f; c.hearingThreshold = 0.1f; c.noiseSuspicion = 0.55f; c.suspicionDecay = 0.12f;
                c.patrolSpeed = 1.5f; c.investigateSpeed = 2.4f; c.chaseSpeed = 4.2f; c.waitAtPoint = 2f;
                c.loseSightTime = 4f; c.searchDuration = 12f; c.searchRadius = 5f; c.captureDistance = 1.4f;
                c.alertRadius = 0f; c.torch = false; c.idleSoundInterval = 1.7f;
            });
            GameObject g = Group("Arsivci", f, new Vector3(15f, 0, -35.5f));
            g.transform.localRotation = Quaternion.Euler(0, 270f, 0);
            var capsule = g.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0, 0.8f, 0); capsule.height = 1.6f; capsule.radius = 0.42f;

            Transform body = Group("Body", g.transform, new Vector3(0, 1.0f, 0)).transform;
            Kit(body, "ArchivistBody", 0, 0, 0, 0f);
            Transform horn = Group("Horn", body, new Vector3(0, 0.66f, 0.42f)).transform;
            Kit(horn, "ArchivistHorn", 0, 0, 0, 0f);
            // Six legs, listed around the body so that neighbours in the list are neighbours on the body.
            var legs = new List<CrawlerLegs.Leg>();
            foreach (var (x, z) in new[] { (-1f, 0.36f), (-1f, 0.02f), (-1f, -0.32f), (1f, -0.32f), (1f, 0.02f), (1f, 0.36f) })
            {
                Transform hip = Group("Hip", body, new Vector3(x * 0.27f, -0.1f, z)).transform;
                Transform knee = Group("Knee", body, new Vector3(x * 0.6f, 0.3f, z * 1.8f)).transform;
                Kit(hip, "ArchivistLegA", 0, 0, 0, 0f); Kit(knee, "ArchivistLegB", 0, 0, 0, 0f);
                legs.Add(new CrawlerLegs.Leg { hip = hip, knee = knee, rest = new Vector3(x * (Mathf.Abs(z) < 0.1f ? 1.05f : 0.9f), 0f, z * 2.3f) });
            }
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LayerNPC;

            GuardAI ai = AddGuardBrain(g, f, cfg, new[]
            {
                new Vector3(15f, 0, -35.5f), new Vector3(-15f, 0, -35.5f), new Vector3(-7f, 0, -30.2f), new Vector3(-15f, 0, -24.7f),
                new Vector3(-15f, 0, -19.2f), new Vector3(9f, 0, -19.2f), new Vector3(9f, 0, -24.7f), new Vector3(15f, 0, -30.2f),
            });
            Object.DestroyImmediate(g.GetComponent<FootstepAudio>()); // paper rustles, it has no soles
            ai.SetIdleSound(A["SFX_ArchivistCrawl"]);
            g.AddComponent<CrawlerLegs>().Configure(legs.ToArray(), body);
            AudioSource voice = Speaker(Group("Voice", horn), 4f, 40f);
            g.AddComponent<ArchivistBehaviour>().Configure(new[]
            {
                new ArchivistBehaviour.Paper { clue = content.f2Sample, flag = ContentFactory.F2ReadSample, shelf = "sorgu odası, masa" },
                new ArchivistBehaviour.Paper { clue = content.f2Docs, flag = ContentFactory.F2ReadDocs, shelf = "Müdürlük, çalışma masası" },
                new ArchivistBehaviour.Paper { clue = content.f2Kayit42, flag = "F2_READ_K42", shelf = "Müdürlük, dosya dolabı" },
            }, ContentFactory.F2Unlocked, horn, voice, A["SFX_ArchivistCall"]);
            PointLight("ArchivistGlow", g.transform, new Vector3(0, 1.9f, 0.3f), new Color(1f, 0.75f, 0.45f), 1.1f, 3.5f);
            return ai;
        }
    }
}
