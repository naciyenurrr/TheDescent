using System.Collections.Generic;
using System.Linq;
using TheDescent.Audio;
using TheDescent.Core;
using TheDescent.Player;
using TheDescent.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static TheDescent.EditorTools.SceneKit;

namespace TheDescent.EditorTools
{
    /// <summary>Journal with evidence linking, and the sound of each floor.</summary>
    public static partial class GameSceneBuilder
    {
        private static Sprite UiSprite(string file)
        {
            string path = ScreenRoot + file + ".png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Left: found clues, eight per page. Right: the chosen clue. Below: two evidence slots that can be linked.</summary>
        private static void BuildJournal(Transform ui, PlayerInputReader input, Color text, Color muted)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            Image bg = Panel("Journal", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.86f));
            Image book = Panel("Book", bg.transform, mid, mid, new Vector2(-860, -480), new Vector2(860, 480), new Color(0.07f, 0.075f, 0.085f, 0.98f));
            Transform b = book.transform;
            Panel("Accent", b, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -3), Vector2.zero, Palette.Amber);
            Text("Title", b, "DEFTER", 40, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -90), new Vector2(500, -30), Palette.Amber).characterSpacing = 8;
            TMP_Text progress = Text("Progress", b, "", 22, TextAlignmentOptions.TopRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-900, -80), new Vector2(-50, -40), muted);

            var rows = new List<Button>();
            for (int i = 0; i < 8; i++)
            {
                float y = -170 - i * 68;
                rows.Add(Button("Clue_" + i, b, "", new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, y - 60), new Vector2(660, y), 23, hoverSelects: false));
            }
            Button prev = Button("Prev", b, "< Önceki", new Vector2(0, 0), new Vector2(0, 0), new Vector2(50, 170), new Vector2(230, 222), 22, hoverSelects: false);
            Button next = Button("Next", b, "Sonraki >", new Vector2(0, 0), new Vector2(0, 0), new Vector2(480, 170), new Vector2(660, 222), 22, hoverSelects: false);
            TMP_Text page = Text("Page", b, "", 22, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(240, 172), new Vector2(470, 220), muted);

            Image sheet = Panel("Sheet", b, new Vector2(0, 0), new Vector2(1, 1), new Vector2(700, 236), new Vector2(-50, -110), Color.white);
            sheet.sprite = UiSprite("T_PaperSheet");
            TMP_Text title = Text("ClueTitle", sheet.transform, "", 34, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(50, -110), new Vector2(-50, -40), Palette.Ink);
            TMP_Text body = Text("ClueText", sheet.transform, "", 26, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(50, 40), new Vector2(-50, -120), Palette.Ink);
            body.enableAutoSizing = true; body.fontSizeMax = 26; body.fontSizeMin = 18;
            Button pick = Button("Pick", b, "Kanıt olarak seç", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-350, 170), new Vector2(-50, 222), 22, hoverSelects: false);

            Image desk = Panel("Desk", b, new Vector2(0, 0), new Vector2(1, 0), new Vector2(50, 60), new Vector2(-50, 156), new Color(0.11f, 0.12f, 0.14f, 1f));
            TMP_Text slotA = Text("SlotA", desk.transform, "", 22, TextAlignmentOptions.Center, new Vector2(0, 0), new Vector2(0, 1), new Vector2(20, 6), new Vector2(480, -6), text);
            Text("Plus", desk.transform, "+", 40, TextAlignmentOptions.Center, new Vector2(0, 0), new Vector2(0, 1), new Vector2(485, 0), new Vector2(535, 0), Palette.Amber);
            TMP_Text slotB = Text("SlotB", desk.transform, "", 22, TextAlignmentOptions.Center, new Vector2(0, 0), new Vector2(0, 1), new Vector2(540, 6), new Vector2(1000, -6), text);
            Button link = Button("Link", desk.transform, "Bağla", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-590, -30), new Vector2(-420, 30), 26, hoverSelects: false);
            TMP_Text result = Text("Result", desk.transform, "", 20, TextAlignmentOptions.MidlineLeft, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-400, 4), new Vector2(-16, -4), muted);
            Text("Hint", b, "Fare ya da ok tuşları + Enter    <color=#E0A33A>[Tab]</color> kapat", 20, TextAlignmentOptions.BottomRight, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-900, 16), new Vector2(-50, 50), muted);

            AudioSource audio = bg.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 0f; audio.volume = 0.6f;
            bg.gameObject.AddComponent<JournalUI>().Configure(Group(bg.gameObject), input, rows.ToArray(), prev, next, page, progress, title, body, pick,
                slotA, slotB, link, result, audio, A["SFX_PaperPick"], A["SFX_Deduce"]);
        }

        private static AudioSource LoopSource(string name, Transform parent, AudioClip clip, SoundCategory category)
        {
            GameObject g = Group(name, parent);
            var s = g.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.playOnAwake = false; s.volume = 0f; s.spatialBlend = 0f; s.priority = 32;
            g.AddComponent<SoundTag>().category = category;
            return s;
        }

        private static ParticleSystem Particles(string name, Transform parent, Vector3 at, string material, int max, float rate, Vector2 life, Vector2 size, Vector3 box)
        {
            GameObject g = Group(name, parent, at);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 5f; main.loop = true; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y); main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); main.startSpeed = 0f;
            main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
            var emission = ps.emission; emission.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            fade.color = grad;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = M[material]; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        /// <summary>Gölge is never quite solid: dark smoke trails behind him.</summary>
        private static void Smoke(Transform body)
        {
            ParticleSystem ps = Particles("Smoke", body, new Vector3(0, 0.9f, 0), "M_Smoke", 60, 22f, new Vector2(1.4f, 2.6f), new Vector2(0.5f, 1.1f), new Vector3(0.45f, 1.6f, 0.45f));
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f); v.y = new ParticleSystem.MinMaxCurve(0.05f, 0.35f); v.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
        }

        /// <summary>A few slow specks of dust in the air of a room.</summary>
        private static void Dust(Transform f, Vector3 centre, Vector3 size, int count)
        {
            ParticleSystem ps = Particles("Dust", f, centre, "M_Dust", count, count / 9f, new Vector2(7f, 11f), new Vector2(0.012f, 0.03f), size);
            var main = ps.main; main.prewarm = true;
            var v = ps.velocityOverLifetime; v.enabled = true;
            v.x = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f); v.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.03f); v.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
        }

        private static void BuildSoundscape(GameObject systems)
        {
            AudioClip[] Four(string n) => Enumerable.Range(1, 4).Select(i => A[$"SFX_Step{n}_{i}"]).ToArray();
            systems.AddComponent<SurfaceAudio>().Configure(Four("Metal"), Four("Tile"), Four("Soil"), Four("Cloth"), 1 << LayerEnvironment);

            AudioClip[] Clips(params string[] n) => n.Select(x => A["SFX_" + x]).ToArray();
            FloorAmbience.Bed Bed(int floor, float volume, float min, float max, params string[] distant) =>
                new FloorAmbience.Bed { floor = floor, loop = A["AMB_F" + floor], volume = volume, every = new Vector2(min, max), distant = Clips(distant) };
            Transform t = systems.transform;
            AudioSource far = LoopSource("Distant", t, null, SoundCategory.Ambient);
            far.loop = false; far.volume = 1f; far.spatialBlend = 1f; far.minDistance = 5f; far.maxDistance = 40f;
            systems.AddComponent<FloorAmbience>().Configure(new[]
            {
                Bed(7, 0.38f, 16f, 36f, "DistantDoor", "PipeKnock_1", "DistantVoice", "VentGust"),
                Bed(6, 0.36f, 16f, 34f, "DistantDoor", "Creak_1", "PipeKnock_2", "VentGust"),
                Bed(5, 0.40f, 12f, 28f, "DripA", "Creak_2", "VentGust", "PipeKnock_3"),
                Bed(4, 0.42f, 9f, 22f, "PipeKnock_1", "PipeKnock_2", "PipeKnock_3", "Creak_3"),
                Bed(3, 0.36f, 14f, 32f, "DistantVoice", "Creak_1", "PipeKnock_2", "DistantDoor"),
                Bed(2, 0.40f, 18f, 40f, "Creak_2", "DistantDoor", "VentGust"),
                Bed(1, 0.46f, 16f, 34f, "Creak_3", "PipeKnock_1", "DistantVoice"),
            }, LoopSource("Bed_A", t, null, SoundCategory.Ambient), LoopSource("Bed_B", t, null, SoundCategory.Ambient), far);

            Transform ui = Object.FindFirstObjectByType<Canvas>().transform;
            Image edge = Panel("DangerEdge", ui, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.45f, 0.03f, 0.02f, 1f));
            edge.sprite = UiSprite("T_Vignette"); edge.raycastTarget = false;
            edge.transform.SetSiblingIndex(0);
            CanvasGroup g = Group(edge.gameObject); g.alpha = 0f; g.blocksRaycasts = false; g.interactable = false;
            systems.AddComponent<TensionAudio>().Configure(LoopSource("Tension", t, A["MUS_Tension"], SoundCategory.Music), LoopSource("Heartbeat", t, A["SFX_Heartbeat"], SoundCategory.Sfx), g);
        }
    }
}
