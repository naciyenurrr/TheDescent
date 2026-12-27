using TheDescent.AI;
using TheDescent.Core;
using UnityEngine;
using static TheDescent.EditorTools.SceneKit;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// What makes each floor a place of its own: furniture, machines, pipes, paper, traces of people.
    /// Nothing here is needed to finish the game. Solid pieces stand along the walls, away from the guards' routes.
    /// </summary>
    public static partial class GameSceneBuilder
    {
        // ===================================================================================== FLOOR 7: cold registry
        private static void DressFloor7(Transform f, ContentFactory.Content content)
        {
            Dust(f, new Vector3(0, 2.2f, -8f), new Vector3(28f, 3.6f, 16f), 160);
            Transform p = Group("Dressing", f).transform, lights = f.Find("Lights");
            Color ink = M_TextDark;

            // The memory of the building: a wall of cabinets on the side the cells look at.
            for (int i = 0; i < 11; i++)
            {
                float z = -2.6f + i * 0.5f;
                if (i == 5) Drawer(f, "AdaDrawer", new Vector3(-3.8f, 0, z), 270f, content.adaFile.title, content.adaFile.description, content.adaFile, "F7_READ_ADA");
                else Kit(p, "FileCabinet", -3.8f, 0, z, 270f, true);
                if (i % 3 == 1) Kit(p, "ArchiveBox", -3.8f, 1.36f, z, 270f + i * 4f);
                if (i % 4 == 2) Kit(p, "FolderStack", -3.85f, 1.36f, z, 250f + i * 9f);
            }
            SignText(f, "Sign_Registry", "KAYITLAR  1 – 42", new Vector3(-3.53f, 2.35f, -0.1f), 90f, 2.4f, Palette.Paper);
            SpotLight("RegistryLamp", lights, new Vector3(-5.6f, 4.2f, 0f), new Vector3(50, 90, 0), Palette.ColdLight, 26f, 7f, 90f, false);

            // Registrar's desk: stamps and typing all day.
            Kit(p, "Typewriter", -0.55f, DeskTop, -7.15f, 0f); Kit(p, "Telephone", 0.45f, DeskTop, -7.1f, 0f);
            Kit(p, "FolderStack", -1.0f, DeskTop, -7.2f, 12f); Kit(p, "FolderStack", 0.1f, DeskTop, -7.3f, 80f);
            Kit(p, "Railing", -2.3f, 0, -9.2f, 90f, true); Kit(p, "Railing", 2.3f, 0, -9.2f, 90f, true);
            SignText(f, "Sign_Queue", "NUMARANIZLA BEKLEYİN", new Vector3(0, 0.8f, -7.72f), 0f, 1.1f, Palette.Paper);

            // East side of the shaft: waiting area.
            Kit(p, "Bench", 3.85f, 0, 0.4f, 90f, true); Kit(p, "NoticeBoard", 3.47f, 1.7f, 0.4f, 90f); Kit(p, "Bin", 3.8f, 0, 1.9f, 0f);
            Kit(p, "WallClock", 3.47f, 3f, -1.6f, 90f); Kit(p, "Intercom", 2.95f, 1.6f, -3.47f, 180f);

            // Common area: used, not tidy.
            Kit(p, "Tray", 10f, 0.77f, -7.15f, 95f); Kit(p, "Mug", 10.2f, 0.77f, -7.7f, 40f); Kit(p, "Tray", 9.9f, 0.77f, -7.95f, 80f);
            Kit(p, "Books", 9.8f, 0.77f, 1.5f, 20f); Kit(p, "Radio", 10.4f, 0.77f, 1.45f, 190f); Kit(p, "Mug", 9.5f, 0.77f, 1.7f, 200f);
            Kit(p, "Bench", 15.65f, 0, -12f, 270f, true); Kit(p, "Bench", 15.65f, 0, -4f, 270f, true);
            Kit(p, "NoticeBoard", 15.98f, 1.75f, -12f, 270f); Kit(p, "WallClock", 15.97f, 3f, -8f, 270f);
            Kit(p, "Shoes", 15.5f, 0, -3f, 260f); Kit(p, "Bin", 15.6f, 0, -7.2f, 0f);

            // Security corner on the south wall.
            Kit(p, "ControlConsole", 10f, 0, -17.4f, 0f, true); Model("SM_Chair", p, new Vector3(10f, 0, -16.4f), 180f);
            Kit(p, "ServerRack", 11.3f, 0, -17.6f, 0f, true); Kit(p, "ElectricPanel", 14f, 1.3f, -17.97f, 0f);
            Kit(p, "SecurityCam", 10f, 4f, -17.95f, 0f); Kit(p, "TapeRecorder", 9.4f, 1.02f, -17.62f, 0f);
            SignText(f, "Sign_Security", "GÜVENLİK", new Vector3(10f, 2.7f, -17.92f), 180f, 2f, Palette.Paper);
            PointLight("ConsoleGlow", lights, new Vector3(10f, 1.6f, -16.8f), new Color(0.5f, 0.7f, 1f), 1.6f, 3.5f);

            // Intake: where people arrive lying down.
            Kit(p, "Gurney", -6f, 0, -17.2f, 90f, true); Kit(p, "IVStand", -7.4f, 0, -17.4f, 30f); Kit(p, "Wheelchair", -2f, 0, -17.1f, 20f, true);
            Kit(p, "WallClock", -6f, 3f, -17.96f, 0f); Kit(p, "Vent", -2f, 4.4f, -17.97f, 0f);

            // North: storage and the sealed door.
            Kit(p, "WallShelf", 5.3f, 0, 9.8f, 180f, true); Kit(p, "WallShelf", 6.6f, 0, 9.8f, 180f, true);
            Kit(p, "EmergencyLamp", 0f, 4.6f, 9.98f, 180f); Kit(p, "ArchiveBox", 12.4f, 0, 6.6f, 20f); Kit(p, "ArchiveBox", 12.5f, 0.26f, 6.6f, 5f);
            Kit(p, "SecurityCam", 3.47f, 4.6f, 2.6f, 90f); Kit(p, "SecurityCam", -3.47f, 4.6f, 2.9f, 270f); Kit(p, "Horn", -3.47f, 4.6f, -2.8f, 270f);
            for (float x = -13f; x <= 13f; x += 2f) Kit(p, "CableTray", x, 5.35f, -11f, 0f);

            // Cells: the same furniture, a different person each time.
            for (int i = 0; i < 5; i++)
            {
                float zc = -14f + i * 4f;
                Kit(p, "SinkUnit", -14.2f, 0, zc + 1.9f, 180f, true); Kit(p, "Toilet", -13.2f, 0, zc + 1.9f, 180f, true);
                Kit(p, "Vent", -15.98f, 2.6f, zc - 1f, 90f);
                Kit(p, "Shoes", -14.8f, 0, zc + 0.9f, 80f + i * 7f);
            }
            Kit(p, "Books", -14.9f, 0, -14.6f, 10f); Kit(p, "Doll", -15.4f, 0.56f, -10.2f, 70f); Kit(p, "ClothesPile", -13.2f, 0, -7.4f, 40f);
            Note(f, "38. sabah", new Vector3(-15.98f, 1.5f, -14f), 90f, 0.3f, 0.4f, 0.6f, ink); Note(f, "ADA", new Vector3(-15.98f, 1.5f, -10f), 90f, 0.3f, 0.4f, 1.2f, new Color(0.6f, 0.15f, 0.1f));
            Kit(p, "Mug", -12.8f, 0.77f, -2.7f, 10f); Kit(p, "Bin", -12.6f, 0, -1.1f, 0f);
            Kit(p, "FolderStack", -15.4f, 0.56f, 1.9f, 0f); Kit(p, "Shoes", -15.4f, 0.56f, 2.6f, 90f); // cell 42 has been made ready
            Note(f, "42 — HAZIR", new Vector3(-11.78f, 1.5f, 3.2f), 90f, 0.42f, 0.3f, 0.8f, ink);

            // Hidden: behind the crates.
            Stash(f, "7", new Vector3(13.4f, 0, 9.55f), 180f, content.secrets[7]);
        }

        // ===================================================================================== FLOOR 6: everything is watched
        private static void DressFloor6(Transform f, ContentFactory.Content content)
        {
            Transform p = Group("Dressing", f).transform, lights = f.Find("Lights");
            // ---- control room
            Kit(p, "ControlConsole", 11.9f, 0, -6.7f, 270f, true); Kit(p, "ControlConsole", 11.9f, 0, -0.6f, 270f, true);
            Model("SM_Chair", p, new Vector3(10.9f, 0, -6.7f), 100f);
            for (int i = 0; i < 4; i++) Kit(p, "ServerRack", 7.8f + i * 0.65f, 0, -8.6f, 0f, true);
            Kit(p, "CableTray", 8.8f, 4.45f, -8.5f, 0f); Kit(p, "CableTray", 10.8f, 4.45f, -8.5f, 0f); Kit(p, "CableTray", 12.8f, 4.45f, -8.5f, 0f);
            Kit(p, "CableFloor", 9.5f, 0, -7.6f, 15f); Kit(p, "CableFloor", 12.6f, 0, -5.2f, 80f); Kit(p, "CableFloor", 12.6f, 0, -2f, 95f);
            Kit(p, "TapeRecorder", 8.05f, 0.77f, 1.7f, 180f); Kit(p, "DeskLamp", 7.1f, 0.77f, 1.85f, 160f); Kit(p, "Telephone", 7.1f, 0.77f, 1.4f, 180f);
            Kit(p, "WallShelf", 6f, 0, 3.2f, 180f, true); Kit(p, "WallClock", 8f, 3f, 3.38f, 180f); Kit(p, "NoticeBoard", 7.6f, 1.8f, 3.38f, 180f);
            Kit(p, "ElectricPanel", 3.42f, 1.3f, -1.4f, 90f); Kit(p, "Bin", 6.6f, 0, 0.9f, 0f); Kit(p, "Mug", 11.75f, 0.8f, -7.4f, 0f);
            // ---- vestibule and corridor
            Kit(p, "EmergencyLamp", -4.98f, 3.4f, -8f, 90f); Kit(p, "SecurityCam", 4.98f, 3.7f, -8.4f, 270f); Kit(p, "Bench", -4.7f, 0, -4.4f, 90f, true);
            Kit(p, "FuseBox", 0f, 1.4f, 7.38f, 180f); Kit(p, "ToolBoard", 3f, 1.7f, 7.38f, 180f); Kit(p, "Toolbox", 3f, 0, 7.1f, 10f); Kit(p, "Vent", 6f, 3.2f, 7.38f, 180f);
            for (float x = -3f; x <= 13f; x += 2f) Kit(p, "CableTray", x, 4.45f, 4.4f, 0f);
            Kit(p, "Radio", -4.6f, 0.95f, 6.6f, 160f); Kit(p, "Books", -3.75f, 0, 1.2f, 30f); Kit(p, "Mug", -3.7f, 0, 0.8f, 0f); Kit(p, "PhotoFrame", -4.7f, 0, 1.0f, 130f); // Teo's things
            Kit(p, "Shoes", -4.0f, 0, -0.3f, 200f); Kit(p, "ToolBoard", -4.98f, 1.8f, 0.6f, 90f); Kit(p, "CableFloor", -3.9f, 0, 4.2f, 85f);
            // ---- archive
            Kit(p, "TapeRecorder", -7.55f, 0.77f, -1.6f, 180f); Kit(p, "WallShelf", -9.7f, 0, -0.2f, 180f, true); Kit(p, "WallShelf", -11f, 0, -0.2f, 180f, true);
            Kit(p, "ArchiveBox", -13.6f, 0, -0.4f, 10f); Kit(p, "ArchiveBox", -13.6f, 0.26f, -0.4f, -8f); Kit(p, "ArchiveBox", -13.1f, 0, -0.45f, 30f);
            for (int i = 0; i < 5; i++) Kit(p, i % 2 == 0 ? "ArchiveBox" : "FolderStack", -13.2f + i * 0.7f, 1.36f, -7.8f + (i % 2) * 2.8f, i * 20f);
            Stash(f, "6", new Vector3(-6f, 0, -0.42f), 180f, content.secrets[6]);
            // ---- yard: watched from every side, and full of things that make noise
            Vector3 cab = new Vector3(0, 6.9f, -17.5f);
            foreach (Vector3 a in new[] { new Vector3(-12.6f, 3.7f, -11f), new Vector3(-12.6f, 3.7f, -24.6f), new Vector3(12.6f, 3.7f, -24.6f) }) Wire(p, a, cab, 0.8f);
            Wire(p, new Vector3(-13.6f, 6.6f, -15.4f), cab, 0.5f); Wire(p, new Vector3(13.6f, 6.6f, -15.4f), cab, 0.5f);
            foreach (float s in new[] { -1f, 1f })
            {
                Kit(p, "SecurityCam", s * 1.52f, 5.2f, -17.5f, s * 90f); Kit(p, "Horn", s * 1.52f, 4.4f, -18.4f, s * 90f);
                Kit(p, "ElectricPanel", s * 13.97f, 1.3f, -17.5f, -s * 90f); Kit(p, "EmergencyLamp", s * 13.48f, 3.2f, -19.7f, -s * 90f);
                Pipe(p, "Steel", 0.12f, new Vector3(s * 13.9f, 2.9f, -17.5f), new Vector3(s * 13.9f, 6.6f, -17.5f), new Vector3(s * 13.9f, 6.6f, -15.4f));
                for (int i = 0; i < 2; i++) Kit(p, "Railing", s * 1.95f, 7.2f, -18.5f + i * 2f, 90f);
            }
            Kit(p, "Ladder", 0.9f, 0, -15.98f, 0f); Kit(p, "ElectricPanel", -0.6f, 1.3f, -15.98f, 0f);
            Kit(p, "Transformer", 12.9f, 0, -17.6f, 270f, true); Kit(p, "OilDrum", -13.2f, 0, -20.8f, 0f, true); Kit(p, "OilDrum", -13.1f, 0, -21.6f, 40f, true);
            Kit(p, "Hazard", -6.3f, 0, -15.2f, 0f); Kit(p, "Hazard", 6.3f, 0, -20.2f, 0f); Kit(p, "CableFloor", 10f, 0, -17f, 5f); Kit(p, "Rubble", 11f, 0, -25f, 40f); Kit(p, "Rubble", -11.4f, 0, -14.6f, 0f);
            GlassPatch(f, 4.6f, -15.2f); GlassPatch(f, -4.8f, -20.4f); GlassPatch(f, -10.2f, -22.6f); GlassPatch(f, 3.4f, -23f);
            Note(f, "KÖR.\nAMA DUYUYOR.", new Vector3(1.75f, 1.6f, -9.43f), 180f, 0.6f, 0.42f, 0.8f, new Color(0.55f, 0.1f, 0.08f));
            // A loudspeaker in the far corner, worked from the control room: he follows the sound.
            Kit(p, "Horn", 13.97f, 3f, -10.3f, 270f);
            GameObject lure = Group("SpeakerSwitch", f, new Vector3(11.3f, 1.15f, -0.6f));
            lure.layer = LayerInteractable;
            var lc = lure.AddComponent<BoxCollider>(); lc.isTrigger = true; lc.size = new Vector3(0.5f, 0.6f, 1.2f);
            Transform horn = Group("YardSpeaker", f, new Vector3(12.8f, 0.2f, -10.6f)).transform;
            AudioSource tone = Speaker(horn.gameObject, 5f, 45f);
            lure.AddComponent<NoiseLure>().Configure("Avlu hoparlörünü çal", "Avlunun kuzeydoğu köşesinde hoparlör ötüyor. Gözcü sese gider.", horn, tone, A["SFX_SpeakerTone"]);
            SignText(f, "Sign_Speaker", "AVLU HOPARLÖRÜ", new Vector3(12.4f, 1.12f, -0.6f), 90f, 0.7f, Palette.Amber);
        }

        // ===================================================================================== FLOOR 5: a garden that is dying
        private static void DressFloor5(Transform f, ContentFactory.Content content)
        {
            Dust(f, new Vector3(0, 2.4f, -17.5f), new Vector3(24f, 4f, 15f), 140);
            Transform p = Group("Dressing", f).transform, lights = f.Find("Lights");
            // ---- one painted pipe per valve, from the manifold to its bed: the lines can be followed with the eye
            for (int i = 0; i < ContentFactory.F5Lines.Length; i++)
            {
                string v = ContentFactory.F5Lines[i].valve, line = "Line_" + v;
                Transform bed = f.Find("Bed_" + v);
                float zv = -23f + 1.8f - i * 1.2f, y = 4.7f + i * 0.22f, bx = bed.localPosition.x, bz = bed.localPosition.z;
                Pipe(p, line, 0.13f, new Vector3(13.72f, 1.3f, zv), new Vector3(13.72f, y, zv), new Vector3(bx, y, zv), new Vector3(bx, y, bz), new Vector3(bx, 0.75f, bz));
                Flange(p, new Vector3(bx, 0.8f, bz), Vector3.up, 0.2f);
                Transform stake = bed.Find("LabelStake");
                Object.DestroyImmediate(Box("LineColour", stake, new Vector3(0, 1.12f, 0.03f), new Vector3(0.42f, 0.07f, 0.03f), M[line]).GetComponent<Collider>());
                Object.DestroyImmediate(Box("LineColour", f.Find("ValveManifold"), new Vector3(-0.12f, 2.03f, 1.8f - i * 1.2f), new Vector3(0.03f, 0.08f, 0.42f), M[line]).GetComponent<Collider>());
            }
            Kit(f.Find("ValveManifold"), "Pump", 0f, 0, -2.3f, 90f);
            // ---- greenhouse: neglected corners
            Kit(p, "GardenTools", -3.9f, 0, -9.85f, 180f); Kit(p, "WateringCan", -3.5f, 0, -15.6f, 60f); Kit(p, "WateringCan", 2.2f, 0, -25.3f, 200f);
            Kit(p, "Pots1", -3.4f, 0, -14.3f, 0f); Kit(p, "Pots1", 12.6f, 0, -15.6f, 80f); Kit(p, "BrokenPot", 3.0f, 0, -15.4f, 40f); Kit(p, "BrokenPot", -12.4f, 0, -19f, 150f);
            Kit(p, "DeadPlant", -13.2f, 0, -10.6f, 0f); Kit(p, "DeadPlant", 13.2f, 0, -13.6f, 90f); Kit(p, "DeadPlant", 2.6f, 0, -10.5f, 50f); Kit(p, "DeadPlant", -2.4f, 0, -25.2f, 200f); Kit(p, "DeadPlant", -13f, 0, -25.3f, 20f);
            var r = new System.Random(12);
            for (int i = 0; i < 16; i++) Kit(p, "DryLeaves", (float)r.NextDouble() * 25f - 12.5f, 0.025f, -10.5f - (float)r.NextDouble() * 15f, i * 47f);
            Kit(p, "BrokenGlass", -13f, 0.02f, -16f, 0f); Kit(p, "BrokenGlass", -12.6f, 0.02f, -22.8f, 90f); Kit(p, "BrokenGlass", 13f, 0.02f, -19.6f, 40f);
            for (int i = 0; i < 6; i++) Kit(p, "PlantClimber", i % 2 == 0 ? -13.6f : 13.6f, 0, -11.8f - i * 1.9f, i % 2 == 0 ? 90f : 270f);
            // ---- reception
            Kit(p, "Wheelchair", -4.4f, 0, -4.3f, 130f, true); Kit(p, "Telephone", 3.0f, DeskTop, -7.75f, 0f); Kit(p, "FolderStack", 4.0f, DeskTop, -7.8f, 20f);
            Kit(p, "NoticeBoard", -3.6f, 1.7f, -9.38f, 0f); Kit(p, "WallClock", 3.6f, 2.9f, -9.38f, 0f); Kit(p, "DeadPlant", 4.5f, 0, -4.1f, 0f); Kit(p, "DryLeaves", 0.6f, 0.01f, -8.7f, 10f);
            // ---- laboratory
            Kit(p, "Microscope", 9.05f, 0.92f, -1.4f, 180f); Kit(p, "Glassware", 9.5f, 0.92f, -1.65f, 170f); Kit(p, "Glassware", 10.1f, 0.77f, -6.15f, 20f); Kit(p, "DeskLamp", 8.95f, 0.77f, -6.2f, 150f);
            for (int i = 0; i < 4; i++) Kit(p, "SpecimenJar", 6f + i * 0.75f, 0, -9.05f, 0f, true);
            Kit(p, "SinkUnit", 5.21f, 0, 1.6f, 90f); Kit(p, "InstrumentTrolley", 11.4f, 0, 1.6f, 30f, true); Kit(p, "BrokenGlass", 7.4f, 0.01f, 1f, 0f); Kit(p, "Vent", 9.5f, 3.6f, -9.38f, 0f);
            Kit(p, "FolderStack", 10.1f, 0.77f, -5.8f, 100f); Kit(p, "WallClock", 13.97f, 3f, -5f, 270f);
            // ---- exam rooms: the first is ready for you, the second never emptied
            Kit(p, "SurgicalLamp", -11.6f, 4.5f, -6.6f, 180f); Kit(p, "IVStand", -13.5f, 0, -7.6f, 40f); Kit(p, "InstrumentTrolley", -11.6f, 0, -5.1f, 10f, true);
            Kit(p, "DeskLamp", -10.0f, 0.77f, -8.5f, 200f); Kit(p, "SpecimenJar", -13.5f, 0, -9f, 0f); Kit(p, "WallClock", -11.5f, 2.8f, -9.38f, 0f);
            Kit(p, "Wheelchair", -10.2f, 0, 2.4f, 220f, true); Kit(p, "IVStand", -13.4f, 0, 0f, 0f); Kit(p, "SinkUnit", -11.4f, 0, 3.19f, 180f); Kit(p, "ClothesPile", -12.2f, 0.56f, 0.6f, 40f);
            Kit(p, "Bench", -5.5f, 0, -1.5f, 270f, true); Kit(p, "NoticeBoard", -5.21f, 1.7f, -1.5f, 270f);
            Note(f, "40 KEZ AYNI YÜZ", new Vector3(-9.21f, 1.6f, -8f), 270f, 0.45f, 0.3f, 0.6f, new Color(0.5f, 0.1f, 0.1f));
            // ---- record room
            Kit(p, "DeskLamp", -10.75f, 0.77f, 4.95f, 160f); Kit(p, "Typewriter", -6.45f, 0.77f, 6.65f, 270f); Kit(p, "FolderStack", -9.7f, 0.77f, 4.9f, 30f);
            Stash(f, "5", new Vector3(12.6f, 0, 3.05f), 180f, content.secrets[5]);
            _ = lights;
        }

        // ===================================================================================== FLOOR 4: machines
        private static void DressFloor4(Transform f, ContentFactory.Content content)
        {
            Transform p = Group("Dressing", f).transform, lights = f.Find("Lights");
            const float H = 8f;
            // ---- pipe runs: rust along the south wall, steel under the ceiling
            for (int i = 0; i < 4; i++)
            {
                float x = -12f + i * 8f;
                Pipe(p, "", 0.45f, new Vector3(x, 0, -29.65f), new Vector3(x, H, -29.65f));
                Flange(p, new Vector3(x, 1.4f, -29.65f), Up, 0.48f); Flange(p, new Vector3(x, 4.6f, -29.65f), Up, 0.48f);
                Kit(p, "ValveWheel", x, 1.1f, -29.3f, 0f); Kit(p, "Gauge", x + 0.9f, 1.8f, -29.95f, 180f);
                Pipe(p, "Steel", 0.08f, new Vector3(x, 1.8f, -29.8f), new Vector3(x + 0.9f, 1.8f, -29.8f));
            }
            Pipe(p, "", 0.5f, new Vector3(-16f, 5.9f, -29.6f), new Vector3(16f, 5.9f, -29.6f));
            Pipe(p, "Steel", 0.45f, new Vector3(-15.65f, 6.5f, -30f), new Vector3(-15.65f, 6.5f, -9.8f)); Pipe(p, "", 0.3f, new Vector3(-15.7f, 5.8f, -30f), new Vector3(-15.7f, 5.8f, -9.8f));
            for (int i = 0; i < 3; i++) Pipe(p, i == 1 ? "" : "Steel", 0.34f - i * 0.07f, new Vector3(-16f, 7.4f, -20.6f - i * 0.55f), new Vector3(16f, 7.4f, -20.6f - i * 0.55f));
            foreach (float s in new[] { -1f, 1f })
            {
                Pipe(p, "M_Copper", 0.16f, new Vector3(s * 7f, 7.2f, -20.6f), new Vector3(s * 7f, 7.2f, -17f), new Vector3(s * 7f, 4.2f, -17f));
                for (float z = -16f; z <= -10f; z += 2f) Kit(p, "CableTray", s * 4.4f, 6.9f, z, 90f);
            }
            for (float x = -13f; x <= 13f; x += 2f) Kit(p, "CableTray", x, 6.6f, -10.6f, 0f);
            // ---- walls: panels, transformers, tools
            for (int i = 0; i < 4; i++) Kit(p, "ElectricPanel", 4f + i * 1.1f, 1.3f, -9.83f, 180f);
            SignText(f, "Sign_Danger", "YÜKSEK GERİLİM", new Vector3(5.6f, 3.4f, -9.87f), 0f, 1.8f, Palette.Amber);
            Kit(p, "Transformer", 15f, 0, -24.4f, 270f, true); Kit(p, "Transformer", 15f, 0, -18.6f, 270f, true); Kit(p, "Transformer", -15f, 0, -24.8f, 90f, true);
            Kit(p, "Pump", -8.4f, 0, -10.6f, 0f, true); Pipe(p, "Steel", 0.2f, new Vector3(-8.15f, 0.8f, -10.6f), new Vector3(-8.15f, 5.6f, -10.6f), new Vector3(-8.15f, 5.6f, -9.9f));
            Kit(p, "OilDrum", 13.6f, 0, -29.2f, 0f, true); Kit(p, "OilDrum", 12.9f, 0, -29.4f, 40f, true); Kit(p, "OilDrum", 13.3f, 0, -28.6f, 90f, true); Kit(p, "OilDrum", -14.9f, 0, -11f, 0f, true);
            Kit(p, "ToolBoard", -5.6f, 1.7f, -9.83f, 180f); Kit(p, "Toolbox", 4.2f, 1f, -12.4f, 40f); Kit(p, "Horn", -3.2f, 4.2f, -9.83f, 180f);
            for (float z = -28f; z <= -12f; z += 2f) Kit(p, "Railing", 14.25f, 4.4f, z, 90f);
            Kit(p, "Ladder", 14.12f, 0.35f, -21.4f, 270f);
            foreach (float x in new[] { -9.6f, -4.4f, 4.4f, 9.6f }) Kit(p, "Hazard", x, 0.4f, -15.4f, 0f);
            Kit(p, "CableFloor", 3.2f, 0, -17f, 90f); Kit(p, "CableFloor", -3f, 0, -15.8f, 70f); Kit(p, "CableFloor", 9f, 0, -21f, 10f); Kit(p, "Rubble", -14.6f, 0, -29f, 30f);
            // ---- boiler room: every pipe ends in the boiler, one shaft ends in G3
            Pipe(p, "", 0.3f, new Vector3(-24.1f, 3f, -22f), new Vector3(-25.7f, 3f, -22f), new Vector3(-25.7f, 3f, -14.3f)); Pipe(p, "M_Copper", 0.14f, new Vector3(-24.1f, 2.2f, -23f), new Vector3(-25.8f, 2.2f, -23f), new Vector3(-25.8f, 2.2f, -14.3f));
            Pipe(p, "Steel", 0.22f, new Vector3(-20.9f, 3.4f, -23f), new Vector3(-16.7f, 3.4f, -23f), new Vector3(-16.7f, 3.4f, -14.2f)); Pipe(p, "", 0.4f, new Vector3(-26f, 4.6f, -15f), new Vector3(-16.4f, 4.6f, -15f));
            Pipe(p, "", 0.34f, new Vector3(-22.5f, 4.5f, -27f), new Vector3(-22.5f, 4.5f, -14f)); Kit(p, "Gauge", -25.97f, 1.8f, -19f, 270f); Kit(p, "Gauge", -25.97f, 1.8f, -20f, 270f); Kit(p, "ValveWheel", -25.5f, 1.6f, -21f, 90f);
            Kit(p, "ElectricPanel", -25.97f, 1.3f, -17.8f, 90f); Kit(p, "OilDrum", -17f, 0, -26.4f, 0f, true); Kit(p, "Bucket", -20f, 0, -21f, 0f); Kit(p, "ToolBoard", -25.97f, 1.7f, -15f, 90f); Kit(p, "DeskLamp", -24.9f, 0.77f, -16.7f, 90f);
            // G3's hand crank: a pedestal, a shaft to the machine, a painted cable that leads to it and a half-torn plate.
            Box("CrankPost", p, new Vector3(-18.75f, 0.5f, -17.4f), new Vector3(0.22f, 1f, 0.3f), M["M_Dark"]);
            Pipe(p, "Steel", 0.12f, new Vector3(-19.7f, 1.1f, -17.4f), new Vector3(-18.6f, 1.1f, -17.4f)); Kit(p, "Hazard", -18.75f, 1.18f, -17.4f, 0f);
            foreach (var (a, b) in new[] { (new Vector3(-17.3f, 0.004f, -20.3f), new Vector3(-17.2f, 0.01f, -17.6f)), (new Vector3(-18.4f, 0.004f, -17.7f), new Vector3(-17.2f, 0.01f, -17.6f)) })
                Object.DestroyImmediate(BoxMinMax("CrankTrail", p, a, b, M["M_FloorPaint"]).GetComponent<Collider>());
            Note(f, "G3 DÜŞERSE:\nKRANK ELLE.\nÖNCE HAT BOŞ!", new Vector3(-16.43f, 1.65f, -18.6f), 270f, 0.55f, 0.6f, 0.7f, M_TextDark);
            PointLight("CrankGlow", lights, new Vector3(-18.3f, 1.8f, -17.2f), Palette.Amber, 1.4f, 2.6f);
            Stash(f, "4", new Vector3(-16.75f, 0, -24.4f), 270f, content.secrets[4]);
            // ---- switch room: Bekir's corner
            Kit(p, "ToolBoard", 5.22f, 1.75f, -1.4f, 90f); Kit(p, "Toolbox", 6.4f, 1f, 0.4f, 20f); Kit(p, "FuseBox", 7.3f, 1.4f, 3.38f, 180f); Kit(p, "FuseBox", 12.4f, 1.4f, 3.38f, 180f);
            Kit(p, "Mug", 9.9f, 0.77f, -6.4f, 0f); Kit(p, "Radio", 8.95f, 0.77f, -6.8f, 0f); Kit(p, "DeskLamp", 9.95f, 0.77f, -6.85f, 0f); Kit(p, "WallClock", 13.98f, 3.4f, -6f, 270f); Kit(p, "Bin", 8.2f, 0, -7.2f, 0f);
            for (float z = -8.6f; z <= 2.5f; z += 2f) Kit(p, "CableTray", 13.6f, 4.45f, z, 90f);
            Kit(p, "ServerRack", 6.2f, 0, -9.0f, 0f, true); Kit(p, "ElectricPanel", 7.6f, 1.3f, -9.38f, 0f); Kit(p, "ElectricPanel", 8.6f, 1.3f, -9.38f, 0f);
            Kit(p, "Bench", -4.9f, 0, -6.4f, 90f, true); Kit(p, "ElectricPanel", -5.18f, 1.3f, -8.6f, 90f); Kit(p, "EmergencyLamp", -5.18f, 3.3f, -6.4f, 90f);
        }

        // ===================================================================================== FLOOR 3: too many people, too little room
        private static void DressFloor3(Transform f, ContentFactory.Content content)
        {
            Dust(f, new Vector3(0, 1.8f, -17f), new Vector3(30f, 3f, 14f), 160);
            Transform p = Group("Dressing", f).transform, lights = f.Find("Lights");
            Color ink = M_TextDark, red = new Color(0.6f, 0.14f, 0.1f), blue = new Color(0.15f, 0.25f, 0.5f);
            // ---- ward: every bunk belongs to somebody
            Kit(p, "Doll", -13.9f, 0, -12.5f, 100f); Kit(p, "Shoes", -13.6f, 0, -13.2f, 90f); Kit(p, "Books", -13.7f, 0, -15.8f, 30f); Kit(p, "Shoes", -13.6f, 0, -16.6f, 100f);
            Kit(p, "PhotoFrame", -13.7f, 0, -19f, 110f); Kit(p, "Mug", -13.7f, 0, -19.4f, 0f); Kit(p, "Radio", -11.0f, 0, -23f, 0f); Kit(p, "Shoes", -11.8f, 0, -21.5f, 0f); Kit(p, "ClothesPile", -9.6f, 0, -23.4f, 10f); Kit(p, "Shoes", -8.2f, 0, -21.5f, 10f);
            Kit(p, "ClothesLine", -5f, 3.2f, -19.4f, 90f); Kit(p, "LaundryBasket", -3.6f, 0, -23.2f, 80f, true); Kit(p, "Bin", -3.4f, 0, -11.2f, 0f); Kit(p, "WallClock", -9.5f, 2.9f, -10.22f, 180f);
            Kit(p, "Mug", -9.1f, 0.77f, -16.8f, 0f); Kit(p, "Books", -9.9f, 0.77f, -17.25f, 50f); Kit(p, "PendantLamp", -9.5f, 4f, -17f, 0f); Kit(p, "Vent", -15.98f, 3f, -11.4f, 90f);
            Note(f, "deniz\n~~~~~", new Vector3(-15.98f, 1.6f, -14.8f), 90f, 0.42f, 0.32f, 0.9f, blue); Note(f, "EVE KAÇ GÜN?\n| | | | | | |\n| | | | | | |", new Vector3(-15.98f, 2.2f, -18f), 90f, 0.5f, 0.45f, 0.6f, ink);
            Note(f, "BURADA\nKONUŞMA", new Vector3(-2.92f, 1.7f, -15.4f), 270f, 0.42f, 0.32f, 0.8f, red); Note(f, "Duru'ya", new Vector3(-10f, 1.6f, -23.98f), 0f, 0.3f, 0.4f, 0.8f, blue);
            // ---- corridor
            Kit(p, "NoticeBoard", 2.48f, 1.7f, -17f, 270f); Kit(p, "Bench", 2.2f, 0, -18.8f, 270f, true); Kit(p, "Horn", -2.48f, 3.2f, -21.8f, 90f); Kit(p, "SecurityCam", 2.48f, 3.3f, -10.6f, 270f);
            Pipe(p, "Steel", 0.14f, new Vector3(-2.3f, 3.75f, -9.9f), new Vector3(-2.3f, 3.75f, -24.4f)); Pipe(p, "", 0.1f, new Vector3(-2.1f, 3.8f, -9.9f), new Vector3(-2.1f, 3.8f, -24.4f));
            // ---- dining hall
            Kit(p, "Pots", 6.3f, 1f - 0.08f, -23.2f, 0f); Kit(p, "Pots", 10.6f, 0.92f, -23.2f, 180f);
            for (int i = 0; i < 4; i++) Kit(p, "Tray", 8f + i * 0.45f, 0.92f, -23.1f, 90f);
            foreach (Vector3 t in new[] { new Vector3(5.4f, 0.77f, -13f), new Vector3(9.5f, 0.77f, -17f), new Vector3(13.2f, 0.77f, -20.8f) })
            {
                Kit(p, "Tray", t.x - 0.45f, t.y, t.z + 0.12f, 85f); Kit(p, "Mug", t.x + 0.25f, t.y, t.z + 0.2f, 0f); Kit(p, "Tray", t.x + 0.46f, t.y, t.z - 0.12f, 95f);
                Kit(p, "PendantLamp", t.x, 4f, t.z, 0f);
            }
            Kit(p, "Vent", 15.98f, 3f, -15f, 270f); Kit(p, "WallClock", 13f, 2.9f, -10.22f, 180f); Kit(p, "Bin", 15.5f, 0, -23.2f, 0f); Kit(p, "Bench", 15.6f, 0, -13.4f, 270f, true); Kit(p, "ArchiveBox", 15.4f, 0, -16f, 0f);
            Note(f, "ÇORBA.\nYİNE ÇORBA.", new Vector3(12f, 1.7f, -10.22f), 180f, 0.5f, 0.35f, 0.7f, ink); SignText(f, "Sign_Kitchen", "MUTFAK", new Vector3(9.5f, 2.9f, -23.95f), 180f, 1.8f, Palette.Paper);
            Pipe(p, "Steel", 0.4f, new Vector3(13.1f, 1.9f, -23.75f), new Vector3(13.1f, 4f, -23.75f));
            // ---- laundry: dryer 2 is the one still running
            Kit(p, "ClothesLine", 0.6f, 3.1f, -27f, 0f); Kit(p, "ClothesLine", 0.6f, 3.1f, -31f, 0f); Kit(p, "ClothesLine", -3f, 3.1f, -28.6f, 0f);
            Kit(p, "LaundryBasket", -2.4f, 0, -26.4f, 0f, true); Kit(p, "LaundryBasket", 2.7f, 0, -31.8f, 40f, true); Kit(p, "ClothesPile", -5.6f, 0, -31.8f, 0f); Kit(p, "ClothesPile", 5.9f, 0, -31.4f, 70f);
            Kit(p, "WallShelf", 5.4f, 0, -33.8f, 0f, true); Kit(p, "Bucket", 0.8f, 0, -33.4f, 0f); Kit(p, "Vent", 0f, 3f, -33.98f, 0f);
            for (int i = 0; i < 4; i++) Pipe(p, "M_Copper", 0.08f, new Vector3(-6.4f + i * 1.6f, 1.6f, -33.92f), new Vector3(-6.4f + i * 1.6f, 3.5f, -33.92f)); Pipe(p, "Steel", 0.16f, new Vector3(-8f, 3.5f, -33.9f), new Vector3(8f, 3.5f, -33.9f));
            for (int i = 0; i < 3; i++) Pipe(p, "Steel", 0.26f, new Vector3(7.65f, 1.9f, -25.55f - i * 2.8f), new Vector3(7.65f, 4f, -25.55f - i * 2.8f));
            Object.DestroyImmediate(Box("Dryer2_Lamp", p, new Vector3(7.93f, 2.42f, -29.4f), new Vector3(0.08f, 0.1f, 0.3f), M["M_Amber"]).GetComponent<Collider>());
            PointLight("Dryer2_Glow", lights, new Vector3(6.2f, 1.2f, -29.4f), new Color(1f, 0.65f, 0.3f), 1.5f, 2.8f);
            Stash(f, "3", new Vector3(3.5f, 0, -33.65f), 0f, content.secrets[3]);
            // ---- guard post, vestibule, maintenance room
            Kit(p, "CRT", 9.6f, 0.77f, -8f, 270f); Kit(p, "Telephone", 9.35f, 0.77f, -7.3f, 270f); Kit(p, "Mug", 9.2f, 0.77f, -7.7f, 0f); Kit(p, "Radio", 9.65f, 0.77f, -7.0f, 270f); Kit(p, "WallClock", 10.98f, 2.5f, -7.6f, 270f); Kit(p, "NoticeBoard", 8.2f, 1.7f, -9.78f, 0f);
            Kit(p, "Bench", -4.9f, 0, -8.6f, 90f, true); Kit(p, "NoticeBoard", -3.9f, 1.7f, -9.78f, 0f); Kit(p, "SecurityCam", 4.98f, 3.6f, -4f, 270f);
            Kit(p, "FuseBox", -6.4f, 1.3f, -3.83f, 180f); Kit(p, "ElectricPanel", -9.7f, 1.2f, -3.83f, 180f); Kit(p, "ToolBoard", -7.6f, 1.6f, -9.77f, 0f); Kit(p, "Toolbox", -7f, 0, -9.4f, 0f); Kit(p, "Ladder", -10.2f, -0.9f, -9.76f, 0f); Kit(p, "CableHang", -8.2f, 3.2f, -6.4f, 0f);
            // ---- tunnel: somebody waited here
            Kit(p, "Shoes", -19.5f, 0, -8.4f, 0f); Kit(p, "Doll", -19.6f, 0, -7.7f, 90f); Kit(p, "Rubble", -18.95f, 0, -25f, 0f); Pipe(p, "", 0.12f, new Vector3(-19.7f, 1.2f, -30.6f), new Vector3(-19.7f, 1.2f, -5.4f));
        }

        // ===================================================================================== FLOOR 2: a labyrinth of paper
        private static void DressFloor2(Transform f, ContentFactory.Content content)
        {
            Dust(f, new Vector3(0, 2f, -25f), new Vector3(34f, 3.4f, 24f), 200);
            Transform p = Group("Dressing", f).transform, lights = f.Find("Lights");
            Color paper = Palette.Paper, red = new Color(0.55f, 0.1f, 0.08f);
            // ---- checkpoint
            Kit(p, "Telephone", 3.6f, 0.82f, -8.0f, 90f); Kit(p, "Mug", 3.7f, 0.82f, -6.3f, 0f); Kit(p, "ServerRack", 4.6f, 0, -4.6f, 270f, true); Kit(p, "SecurityCam", 4.98f, 3.6f, -10.6f, 270f); Kit(p, "SecurityCam", -4.98f, 3.6f, -4.6f, 90f);
            Kit(p, "Bench", -4.7f, 0, -9.8f, 90f, true); Kit(p, "WallClock", -4.98f, 3f, -9.8f, 90f); Kit(p, "Bin", -4.6f, 0, -11.4f, 0f); Kit(p, "Railing", -2.6f, 0, -10.6f, 90f, true); Kit(p, "Horn", 4.98f, 3.9f, -5f, 270f);
            Kit(p, "Tray", 2.9f, 1.1f, -8.6f, 90f); Kit(p, "FileCabinet", 4.65f, 0, -10.2f, 270f, true); Kit(p, "FileCabinet", 4.65f, 0, -10.7f, 270f, true);
            // ---- aisles: boxes that did not fit any more
            var r = new System.Random(5);
            foreach (float z in new[] { -16.5f, -22f, -27.5f, -33f })
                for (int i = 0; i < 6; i++)
                {
                    float x = -14f + i * 5.4f + (float)r.NextDouble(); bool gap = z is -16.5f or -27.5f ? Mathf.Abs(x) < 3f : x is > -9.4f and < -4.6f || x is > 6.6f and < 11.4f; if (gap) continue;
                    float zz = z + (i % 2 == 0 ? 0.62f : -0.62f);
                    Kit(p, "ArchiveBox", x, 0, zz, r.Next(-12, 12)); if (i % 3 == 0) Kit(p, "ArchiveBox", x + 0.02f, 0.26f, zz, r.Next(-15, 15)); if (i % 3 == 1) Kit(p, "FolderStack", x + 0.4f, 0, zz, r.Next(0, 90)); if (i % 4 == 2) Kit(p, "Papers", x + 1f, 0.004f, zz, r.Next(0, 360));
                }
            SignText(f, "Sign_Row_B", "B — GÖZETİM", new Vector3(-13f, 2.95f, -21.55f), 180f, 1.6f, paper); SignText(f, "Sign_Row_C", "C — BAHÇE", new Vector3(8f, 2.95f, -27.05f), 180f, 1.6f, paper);
            SignText(f, "Sign_Way_W", "< SORGU", new Vector3(-2.44f, 2.2f, -24.7f + 2.7f), 180f, 1.2f, Palette.Amber); SignText(f, "Sign_Way_E", "MÜDÜRLÜK >", new Vector3(4.6f, 2.2f, -21.55f), 180f, 1.2f, Palette.Amber);
            Pipe(p, "Steel", 0.35f, new Vector3(-18f, 4.6f, -19.2f), new Vector3(18f, 4.6f, -19.2f)); Pipe(p, "Steel", 0.35f, new Vector3(-18f, 4.6f, -30.2f), new Vector3(18f, 4.6f, -30.2f));
            for (float x = -15f; x <= 15f; x += 2f) Kit(p, "CableTray", x, 4.9f, -24.7f, 0f);
            foreach (float x in new[] { -13f, 13f }) foreach (float z in new[] { -19.2f, -30.2f, -35.6f })
                { Kit(p, "PendantLamp", x, 5f, z, 0f); SpotLight("AislePool", lights, new Vector3(x, 4f, z), new Vector3(90, 0, 0), new Color(0.75f, 0.82f, 1f), 11f, 6f, 62f, false); }
            Kit(p, "WallShelf", -17.75f, 0, -15.6f, 90f, true); Kit(p, "TapeRecorder", 17.4f, 1.36f, -37.4f, 270f); Kit(p, "Ladder", 0.4f, 0, -33.42f, 180f); Kit(p, "Ladder", -12.2f, 0, -16.08f, 0f);
            NoiseRadio(f, new Vector3(-17.4f, 1.32f, -13f));
            // ---- interrogation room: one lamp, one table, someone behind the mirror
            Kit(p, "PendantLamp", -22.4f, 3.4f, -24.6f, 0f); Kit(p, "TapeRecorder", -22.25f, 0.77f, -24.05f, 90f); Kit(p, "SecurityCam", -25.97f, 2.8f, -29.4f, 90f); Kit(p, "Gurney", -25.3f, 0, -28.4f, 0f, true); Kit(p, "IVStand", -24.6f, 0, -29.3f, 0f);
            Kit(p, "InstrumentTrolley", -19.2f, 0, -29.4f, 0f, true); Kit(p, "Bucket", -19f, 0, -20f, 0f); Kit(p, "WallClock", -25.97f, 2.4f, -24.6f, 90f); Kit(p, "Projector", -19.4f, 0, -21.4f, 230f);
            Note(f, "ADINI SÖYLE", new Vector3(-22f, 1.7f, -29.98f), 0f, 0.8f, 0.3f, 1f, red);
            // ---- the Director's office: warm, tidy, somebody's own room
            Kit(p, "DeskLamp", 23.05f, 0.81f, -25.35f, 90f); Kit(p, "Telephone", 23.1f, 0.81f, -23.95f, 90f); Kit(p, "PhotoFrame", 22.8f, 0.81f, -25.1f, 60f); Kit(p, "Typewriter", 26.4f, 1.36f - 0.06f, -20.7f, 270f);
            Kit(p, "WallShelf", 21f, 0, -19.2f, 180f, true); Kit(p, "WallShelf", 22.3f, 0, -19.2f, 180f, true); Kit(p, "WallShelf", 23.6f, 0, -19.2f, 180f, true); Kit(p, "WallClock", 26.98f, 2.6f, -24.6f, 270f); Kit(p, "DeadPlant", 26.4f, 0, -29.3f, 0f);
            Kit(p, "Projector", 20f, 0, -28.6f, 60f); Kit(p, "Armchair", 20.2f, 0, -20.4f, 150f, true); Kit(p, "PhotoFrame", 21f, 1.9f, -19.2f, 180f);
            Stash(f, "2", new Vector3(22.2f, 0, -29.65f), 0f, content.secrets[2]);
        }

        /// <summary>An old radio in the archive: it pulls a Hunter within 30 m to its corner for a while.</summary>
        private static void NoiseRadio(Transform f, Vector3 at)
        {
            Kit(f, "Radio", at.x, at.y, at.z, 90f);
            GameObject g = Group("ArchiveRadio", f, at + new Vector3(0.4f, 0f, 0f));
            g.layer = LayerInteractable;
            var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = new Vector3(0.9f, 0.9f, 0.8f);
            AudioSource a = Speaker(g, 4f, 40f);
            g.AddComponent<NoiseLure>().Configure("Radyoyu aç", "Radyo cızırdıyor. Yakındaki Avcı bu köşeye bakmaya gelecek; oyalanma.", g.transform, a, A["SFX_SpeakerTone"]);
        }

        // ===================================================================================== FLOOR 1: what all of it feeds
        private static void DressFloor1(Transform f, ContentFactory.Content content)
        {
            Dust(f, new Vector3(0, 3f, -30f), new Vector3(30f, 5f, 24f), 160);
            Transform p = Group("Dressing", f).transform, lights = f.Find("Lights");
            Color cold = new Color(0.72f, 0.86f, 1f);
            // ---- the core, behind the breaker panel, and everything that runs into it
            Vector3 core = new Vector3(0, 0, -35f);
            Kit(p, "EnergyCore", core.x, 0, core.z, 0f, true);
            Pipe(p, "Steel", 0.9f, new Vector3(0, 7.4f, -35f), new Vector3(0, 10f, -35f));
            PointLight("CoreGlow_Low", lights, new Vector3(0, 2.4f, -32.4f), cold, 9f, 9f); PointLight("CoreGlow_High", lights, new Vector3(0, 5.6f, -37.6f), cold, 11f, 12f);
            foreach (float s in new[] { -1f, 1f })
            {
                Kit(p, "Transformer", s * 5.6f, 0, -33.4f, 0f, true); Kit(p, "Transformer", s * 5.6f, 0, -37.4f, 180f, true);
                Wire(p, new Vector3(s * 5.6f, 2.3f, -33.4f), new Vector3(s * 0.6f, 6.9f, -35f), 0.6f); Wire(p, new Vector3(s * 5.6f, 2.3f, -37.4f), new Vector3(s * 0.6f, 6.6f, -35f), 0.6f);
                // trunk lines from the outer walls to the core, high enough to walk under
                Pipe(p, "", 0.6f, new Vector3(s * 24f, 7f, -35f), new Vector3(s * 0.9f, 7f, -35f)); Pipe(p, "Steel", 0.35f, new Vector3(s * 23.6f, 0, -36f), new Vector3(s * 23.6f, 8f, -36f), new Vector3(s * 0.6f, 8f, -36f));
                Pipe(p, "", 0.4f, new Vector3(s * 23.5f, 5f, -50f), new Vector3(s * 23.5f, 5f, -8.4f));
                Kit(p, "CableFloor", s * 3.4f, 0, -34.2f, s * 20f); Kit(p, "CableFloor", s * 3.2f, 0, -36.4f, -s * 25f); Kit(p, "CableFloor", s * 6.6f, 0, -31f, 80f);
                for (int i = 0; i < 6; i++) Kit(p, "ServerRack", s * (13f + i * 0.62f), 0, -49.4f, 0f, true); // recorders of forty descents
                for (int i = 0; i < 4; i++) Kit(p, "ElectricPanel", s * 23.97f, 1.3f, -38f - i * 1.6f, -s * 90f);
                for (int i = 0; i < 5; i++) Kit(p, "CableTray", s * (5f + i * 2f), 9.6f, -28f, 0f);
                Kit(p, "Ladder", s * 12f, 0, -15.38f, 0f); Kit(p, "EmergencyLamp", s * 4.02f, 3.3f, -8.42f, 180f);
                Kit(p, "Railing", s * 2.6f, 0, -48f, 90f, true); Kit(p, "Railing", s * 2.6f, 0, -46f, 90f, true);
                Kit(p, "Rubble", s * 18f, 0, -20f, 0f); Kit(p, "OilDrum", s * 21.4f, 0, -46f, 0f, true);
            }
            Kit(p, "ElectricPanel", 3.98f, 1.2f, -6f, 270f); Kit(p, "FuseBox", -3.98f, 1.3f, -6f, 90f);
            // ---- observation booth: they sat here and watched
            Kit(p, "CRT", -22.5f, 0.77f, -26.3f, 90f); Kit(p, "TapeRecorder", -22.35f, 0.77f, -27.75f, 90f); Kit(p, "MonitorWall", -20.6f, 0, -31.0f, 0f, true); Kit(p, "ServerRack", -23.5f, 0, -30.9f, 0f, true);
            for (int i = 0; i < 5; i++) Kit(p, "FileCabinet", -23.4f + i * 0.5f, 0, -22.8f, 180f, true);
            Kit(p, "Mug", -22.2f, 0.77f, -26.55f, 0f); Kit(p, "Projector", -18f, 0, -23.2f, 200f);
            // ---- the Director's room: forty pictures, one empty frame
            for (int i = 0; i < 41; i++)
            {
                Transform t = Group("Portrait", p, new Vector3(17.2f + (i % 14) * 0.45f, 1.05f + (i / 14) * 0.5f, -31.5f)).transform; t.localScale = Vector3.one * 1.7f;
                if (i < 40) Kit(t, "PhotoFrame", 0, 0, 0, 0f);
                else { Transform e = Group("Fallen", p, new Vector3(23.2f, 0.02f, -31f)).transform; e.localRotation = Quaternion.Euler(-80, 30, 0); e.localScale = t.localScale; Kit(e, "PhotoFrame", 0, 0, 0, 0f); }
            }
            Kit(p, "Armchair", 20.8f, 0, -24.4f, 200f, true); Kit(p, "Projector", 18f, 0, -23.4f, 110f); Kit(p, "TapeRecorder", 23.1f, 1.02f, -27.5f, 270f); Kit(p, "Telephone", 22.8f, 0.81f, -26.4f, 270f);
            Kit(p, "WallShelf", 22.6f, 0, -22.6f, 180f, true); Kit(p, "PendantLamp", 20f, 3.2f, -27f, 0f); Kit(p, "DeadPlant", 17.2f, 0, -30.4f, 0f);
            // ---- cell 42: already built, already furnished
            Transform geo = f.Find("Geometry"); Material conc = M["Concrete"];
            BoxMinMax("C42_E", geo, new Vector3(-20.4f, 0, -12.2f), new Vector3(-20.2f, 3f, -8.4f), conc); BoxMinMax("C42_S1", geo, new Vector3(-24f, 0, -12.2f), new Vector3(-22.9f, 3f, -12f), conc);
            BoxMinMax("C42_S2", geo, new Vector3(-21.6f, 0, -12.2f), new Vector3(-20.4f, 3f, -12f), conc); BoxMinMax("C42_L", geo, new Vector3(-22.9f, 2.4f, -12.2f), new Vector3(-21.6f, 3f, -12f), conc); BoxMinMax("C42_C", geo, new Vector3(-24f, 3f, -12.2f), new Vector3(-20.2f, 3.2f, -8.4f), M["ConcreteDark"]);
            SignText(f, "Sign_42", "42", new Vector3(-22.25f, 2.7f, -12.25f), 0f, 2.6f, Palette.Amber);
            Model("SM_Bed", p, new Vector3(-23.4f, 0, -9.8f), 0f); Kit(p, "SinkUnit", -22.4f, 0, -8.42f, 180f, true); Kit(p, "FolderStack", -23.4f, 0.56f, -9.3f, 0f); Kit(p, "Shoes", -22.7f, 0, -9.6f, 80f);
            PointLight("Cell42_Lamp", lights, new Vector3(-22f, 2.6f, -10.2f), Palette.Amber, 1.6f, 4f);
            Note(f, "YENİDEN KAYIT\nDENEK 41\nKAYIT 42", new Vector3(-20.42f, 1.6f, -10.6f), 270f, 0.45f, 0.55f, 0.7f, M_TextDark);
            Stash(f, "1", new Vector3(-20.8f, 0, -8.75f), 180f, content.secrets[1]);
        }
    }
}
