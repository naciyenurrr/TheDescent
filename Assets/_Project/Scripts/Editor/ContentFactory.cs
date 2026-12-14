using System.Collections.Generic;
using TheDescent.Core;
using TheDescent.Dialogue;
using TheDescent.Inventory;
using UnityEditor;
using UnityEngine;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// Creates (or updates) the story data assets: clues, floors and dialogues.
    /// All story text lives here so it can be regenerated, but the resulting .asset files
    /// are ordinary ScriptableObjects that can also be edited by hand in the Inspector.
    /// </summary>
    public static class ContentFactory
    {
        public const string DataRoot = "Assets/_Project/ScriptableObjects";

        // ---- Flag ids (one place, so typos are impossible) ----
        public const string F7ReadForm = "F7_READ_FORM";
        public const string F7MetMara = "F7_MET_MARA";
        public const string F7MaraWarned = "F7_MARA_WARNED";
        public const string F7ReadRules = "F7_READ_RULES";
        public const string F7Registered = "F7_REGISTERED";
        public const string F7WrongAnswer = "F7_WRONG_ANSWER";
        public const string ArrivedF6 = "ARRIVED_F6";

        public const string F6MetTeo = "F6_MET_TEO";
        public const string F6TeoTruth = "F6_TEO_TRUTH";
        public const string F6LoopSet = "F6_LOOP_SET";
        public const string F6SawTapes = "F6_SAW_TAPES";
        public const string ArrivedF5 = "ARRIVED_F5";

        /// <summary>Camera loop codes (written on the posts, checked by the terminal).</summary>
        public static readonly (string id, string code, bool required, string where)[] F6Cameras =
        {
            ("K1", "418", false, "avlunun kuzeybatı köşesi"),
            ("K2", "952", true,  "avlunun güneybatı köşesi"),
            ("K3", "207", true,  "avlunun güneydoğu köşesi"),
            ("K4", "663", true,  "kulenin arkası, güney duvarı"),
        };

        public class Content
        {
            public ClueData intakeForm, rules, maraWarning, scratches;
            public FloorData floor7, floor6, floor5;
            public ClueData teoList, maintenanceLog, tape39, tape40;
            public ClueData[] cameraCodes;
            public List<ConditionalDialogue> teo = new List<ConditionalDialogue>();
            public List<ConditionalDialogue> mara = new List<ConditionalDialogue>();
            public List<ConditionalDialogue> registrar = new List<ConditionalDialogue>();
            public List<ClueData> allClues = new List<ClueData>();
        }

        public static Content CreateAll()
        {
            var c = new Content();

            // ---------------- Clues ----------------
            c.intakeForm = Clue("F7_INTAKE_FORM", "Kabul Formu", 7,
                "TESİS KABUL FORMU\nDenek No: 41\nİsim: ████████ (silinmiş)\nDurum: YENİDEN KAYIT\nFotoğraf: yok\n\nKenara el yazısıyla: \"Bu sefer kendini hatırla.\"");
            c.rules = Clue("F7_RULES", "Kurallar Levhası", 7,
                "1. İsimler bu binaya girmez.\n2. Kayıt Memuru yalnızca numaraları duyar.\n3. Asansör kayıtsız kimseyi taşımaz.\n4. Aşağıda olanı sorma.");
            c.maraWarning = Clue("F7_MARA_WARNING", "17'nin Uyarısı", 7,
                "Memur sana kim olduğunu soracak. Senden önce biri ismini söyledi: Ada. Işıklar söndü ve onu bir daha gören olmadı.\n\"Bu bina sana ne diyorsa, o ol.\"");
            c.scratches = Clue("F7_SCRATCHES", "Duvardaki Çentikler", 7,
                "Yatağın arkasında, duvara kazınmış tam 40 çentik. Sonuncusu taze.\nAltında titrek harflerle: \"AŞAĞIDA SENİ BEKLİYOR.\"");
            c.allClues.AddRange(new[] { c.intakeForm, c.rules, c.maraWarning, c.scratches });

            // ---------------- Floors ----------------
            c.floor7 = Floor("Floor_07_Registry", 7, "Kayıt Katı", "Burada herkes bir numaradır.", F7Registered,
                new Color(0.1f, 0.11f, 0.14f), 0.014f, new Color(0.42f, 0.43f, 0.48f),
                ("Hücreni incele: masadaki kâğıdı oku.", F7ReadForm,
                 "Uyandığın hücrenin içindesin. Yatağın yanındaki küçük masaya yürü: üstünde beyaz bir kâğıt var. Yaklaşınca ekranın altında <color=#E0A33A>[E] Kâğıdı oku</color> yazısı çıkar, E'ye bas."),
                ("Diğer mahkûmlardan bilgi topla.", F7MaraWarned,
                 "Hücre kapın açık. Dışarı çık ve salonun <b>doğu</b> tarafındaki ortak alana (masalar ve sandalyeler) git. Orada dolaşan yaşlı mahkûm <b>17</b> ile konuş: \"Memur'u nasıl geçerim?\" diye sor."),
                ("Kayıt Memuru'na kendini kaydettir.", F7Registered,
                 "Kayıt Memuru, salonun ortasında, asansörün önündeki masada oturuyor. Sana kim olduğunu soracak. Cevap kâğıtta yazıyordu; unuttuysan <color=#E0A33A>[Tab]</color> ile defterine bak. Yanlış cevap alarm çaldırır, 3 yanlışta oyun biter."),
                ("Asansörü çağır ve aşağı in.", ArrivedF6,
                 "Asansör kapısının sağındaki küçük paneldeki lamba artık yeşil. Panele <color=#E0A33A>E</color> ile bas, kapılar açılınca içeri gir ve kabindeki panelden aşağı in."));
            BuildFloor6Content(c);

            // ---------------- Mara (Denek 17), a long-time prisoner ----------------
            DialogueData maraRegistered = Dialogue("DLG_Mara_AfterRegistration",
                N("start", "Demek seni kaydetti. (Sana uzun uzun bakıyor.) Kırk birinci kez, değil mi?", "s2"),
                N("s2", "...Hayır. Boş ver. Yaşlı bir kadının saçmalığı. İyi yolculuklar, 41.", ""));

            DialogueData maraWaiting = Dialogue("DLG_Mara_Waiting",
                N("start", "Memur bekliyor. Bu bina sana ne diyorsa, o ol. Ama aşağıda... kendini unutma.", ""));

            DialogueData maraWithForm = Dialogue("DLG_Mara_WithForm",
                N("start", "Formu okudun. Yüzünden belli.", null,
                    Ch("Formda ismim silinmiş.", "names"),
                    Ch("\"Yeniden kayıt\" ne demek?", "rereg", SetFlag("F7_ASKED_REREG")),
                    Ch("Memur'u nasıl geçerim?", "memur")),
                N("names", "Herkesinki silinir. Bu binaya isimler girmez. Duvardaki levhayı oku, kurallar orada yazıyor.", "memur"),
                N("rereg", "...Bilmiyorum. (Gözlerini kaçırıyor.) Bazı formlarda öyle yazar. Burada sormamayı öğrenirsin.", "memur"),
                N("memur", "Dinle beni. Memur sana kim olduğunu soracak. Senden önce biri vardı, ismini söyledi: Ada.", "memur2"),
                N("memur2", "Işıklar söndü. Bir daha gören olmadı onu. Bu bina sana ne diyorsa, o ol. Ben 17'yim, sen de... kâğıtta ne yazıyorsa osun.", "",
                    onEnter: new[] { GiveClue(c.maraWarning), SetFlag(F7MaraWarned) }));

            DialogueData maraFirst = Dialogue("DLG_Mara_First",
                N("start", "Uyandın demek. Yavaş ol. Burada hızlı hareket edenleri fark ederler.", null,
                    Ch("Neredeyim?", "where"),
                    Ch("Sen kimsin?", "who"),
                    Ch("Çıkış nerede?", "exit")),
                N("where", "Yedinci kat. En üst. Herkes buradan başlar... en azından herkesin buradan başladığını sanıyorum.", "ask"),
                N("who", "Bana 17 diyorlar. Sen de öyle de. Gerisi burada pek işe yaramıyor.", "ask"),
                N("exit", "Ortadaki asansör. Ama kayıtsız kimseyi taşımaz. Önce Memur'a kendini kaydettirmen lazım.", "ask"),
                N("ask", "Hücrene dön, masaya bak. Seni getirdiklerinde bir kâğıt bıraktılar. Onu okumadan konuşmamızın anlamı yok.", "",
                    onEnter: new[] { SetFlag(F7MetMara) }));

            c.mara.Add(Cond("Kayıttan sonra", maraRegistered, required: new[] { F7Registered }));
            c.mara.Add(Cond("Uyarıdan sonra", maraWaiting, required: new[] { F7MaraWarned }));
            c.mara.Add(Cond("Formu okuduysa", maraWithForm, clues: new[] { c.intakeForm }));
            c.mara.Add(Cond("İlk karşılaşma", maraFirst));

            // ---------------- The Registrar: guardian of floor 7 ----------------
            DialogueData registrarDone = Dialogue("DLG_Registrar_Done",
                N("start", "Kaydın tamam, 41. Asansör seni taşıyacak.", "s2"),
                N("s2", "(Kalemini bırakmadan, fısıltıyla) Bu sefer daha uzağa git.", ""));

            DialogueData registrarQuestion = Dialogue("DLG_Registrar_Question",
                N("start", "Sıradaki. (Kalemi kâğıda değmeden bekliyor.) Aşağı inmek isteyen kaydolur. Kayıtsız olan bu katta kalır.", "q"),
                N("q", "Söyle bana. Sen kimsin?", null,
                    Ch("Benim adım Ada.", "wrong_name", RaiseEvent(F7WrongAnswer)),
                    Ch("Ben Denek 17'yim.", "wrong_17", RaiseEvent(F7WrongAnswer)),
                    ChCond("Ben Denek 41'im.", "right", new[] { c.intakeForm }),
                    Ch("Hatırlamıyorum.", "dontknow")),
                N("wrong_name", "İsim. (Kalem ucu kırılıyor.) Bu binaya isimler girmez. RET.", ""),
                N("wrong_17", "Denek 17 kayıtlı ve hayatta. Sen o değilsin. RET.", ""),
                N("dontknow", "Hatırlamak gerekmez. Bilmek gerekir. Git, öğren, sonra gel.", ""),
                N("right", "Kırk bir. (Uzun bir sessizlik. Kalem nihayet kâğıda değiyor.) Kayıt... yenilendi.", "right2"),
                N("right2", "Asansör seni taşıyacak, 41. Aşağıda seni hatırlayan biri var.", "",
                    onEnter: new[] { SetFlag(F7Registered) }));

            c.registrar.Add(Cond("Kayıtlı", registrarDone, required: new[] { F7Registered }));
            c.registrar.Add(Cond("Soru", registrarQuestion));

            AssetDatabase.SaveAssets();
            return c;
        }

        // =====================================================================================
        //  FLOOR 6 — SURVEILLANCE ("Gözetim Katı")
        //  Teo (Denek 29), the blind guardian Gözcü, the camera-loop terminal, the archive tapes.
        // =====================================================================================
        private static void BuildFloor6Content(Content c)
        {
            // ---------------- clues ----------------
            c.cameraCodes = new ClueData[F6Cameras.Length];
            for (int i = 0; i < F6Cameras.Length; i++)
            {
                var cam = F6Cameras[i];
                c.cameraCodes[i] = Clue($"F6_CAM_{cam.id}", $"Kamera {cam.id} Kodu", 6,
                    $"Kamera direğine kazınmış plaka ({cam.where}):\nKAMERA {cam.id} — DÖNGÜ KODU <b>{cam.code}</b>");
            }
            c.teoList = Clue("F6_TEO_LIST", "Teo'nun Kamera Listesi", 6,
                "Teo'ya göre arşiv kapısını üç kamera görüyor: <b>K1, K3, K4</b>.\nÜçünün kodunu kontrol odasındaki terminale girersen kameralar tekrar moduna geçer ve kapı açılır.\n\"Yanlış kod girersen alarm çalar. O zaman O gelir.\"");
            c.maintenanceLog = Clue("F6_MAINT_LOG", "Bakım Defteri", 6,
                "Kontrol odasındaki defter, son sayfa:\n\"K1 — lens kırık, 3 haftadır sinyal yok. Arşiv kapısı geçici olarak <b>K2</b>'ye devredildi.\"\nAltında imza: <b>Teknisyen 29</b>.");
            c.tape39 = Clue("F6_TAPE_39", "Arşiv Kaydı: İniş 39", 6,
                "Ekranda bu katın avlusu. Tarih damgası kazınmış; köşede yalnızca <b>İNİŞ 39</b> yazıyor.\n" +
                "Görüntüdeki mahkûm sensin: aynı yürüyüş, sol elindeki aynı yara izi.\n" +
                "Kameraya dönüyorsun ve dudakların tek bir şey söylüyor: <b>\"Kayıt 42'ye izin verme.\"</b>");
            c.tape40 = Clue("F6_TAPE_40", "Arşiv Kaydı: İniş 40", 6,
                "Aynı avlu, başka bir gece. Teo'yla konuşuyorsun; o sana bir kamera listesi veriyor.\n" +
                "Terminale yanlış kodu giriyorsun. Alarm. Görüntü karlanıyor.\nBantta son bir ses: \"Bu sefer kendini hatırla.\"");
            c.allClues.AddRange(c.cameraCodes);
            c.allClues.AddRange(new[] { c.teoList, c.maintenanceLog, c.tape39, c.tape40 });

            // ---------------- floor ----------------
            c.floor6 = Floor("Floor_06_Surveillance", 6, "Gözetim Katı", "Kameralar seni yıllardır izliyor.", F6LoopSet,
                new Color(0.04f, 0.06f, 0.1f), 0.018f, new Color(0.3f, 0.34f, 0.44f),
                ("Bu katta birinin saklandığını duydun. Onu bul.", F6MetTeo,
                 "Asansörden çıkınca <b>sağdaki</b> kapıdan kontrol odasına gir, oradan kuzeydeki <b>bakım koridoruna</b> geç. Koridorun dibinde biri saklanıyor."),
                ("Arşiv kapısını gören kameraları döngüye al.", F6LoopSet,
                 "Kodlar avludaki <b>kamera direklerinde</b> yazılı. Avluda kör bekçi <b>Gözcü</b> dolaşıyor: seni görmez ama duyar. <color=#E0A33A>[C]</color> ile eğil, koşma. " +
                 "Kodları kontrol odasındaki terminale gir. Teo'nun listesine körü körüne güvenme: kontrol odasındaki <b>bakım defterini</b> oku."),
                ("Arşivdeki kayıtları izle.", F6SawTapes,
                 "Arşiv, asansörün <b>solundaki</b> kapı. Döngü kurulunca kilidi açıldı. İçerideki monitöre bak."),
                ("Asansörle aşağı in.", ArrivedF5,
                 "Asansör kapısının sağındaki panelden asansörü çağır, kabine gir ve aşağı in."));
            c.floor6.elevatorLockedMessage = "ERİŞİM REDDEDİLDİ — Kameralar asansörü izliyor. Önce döngüyü kur.";
            EditorUtility.SetDirty(c.floor6);

            c.floor5 = Floor("Floor_05_Garden", 5, "Bahçe", "Revir ve sera. Burada her şey büyür.", "F5_UNLOCKED",
                new Color(0.05f, 0.08f, 0.06f), 0.03f, new Color(0.25f, 0.32f, 0.26f),
                ("Kat 5'i keşfet.", "F5_EXPLORED", "Bu kat henüz yapım aşamasında."));

            // ---------------- Teo (Denek 29): paranoid former technician ----------------
            DialogueData teoAfterLoop = Dialogue("DLG_Teo_AfterLoop",
                N("start", "Kameralar tekrarda. Şu an ekranlarda dünün koridoru dönüyor. Kimse seni görmüyor... bir süreliğine.", "s2"),
                N("s2", "Arşive bak. Gördüğüne inanma. Ya da inan. Burada ikisi de aynı kapıya çıkıyor.", ""));

            DialogueData teoConfront = Dialogue("DLG_Teo_Confront",
                N("start", "Yine mi sen? Kodları buldun mu? Eğil, diyorum, eğil!", null,
                    ChCond("Bakım defterine göre K1 üç haftadır bozuk. İmza: Teknisyen 29.", "truth", new[] { c.maintenanceLog }),
                    Ch("Neden bana yardım ediyorsun?", "why"),
                    Ch("Sonra konuşuruz.", "bye")),
                N("truth", "(Uzun bir sessizlik. Tık... tık... uzaktan Gözcü'nün sesi.) ...Demek okuyorsun. İyi.", "truth2"),
                N("truth2", "Evet, defteri ben yazdım. K1 kör. Kapıyı K2 görüyor. Seni denemem gerekiyordu. Geçen sefer listeye körü körüne güvendin ve...", "truth3"),
                N("truth3", "Boş ver. Doğru liste: <b>K2, K3, K4</b>. Bu sefer işe yarasın.", "",
                    onEnter: new[] { SetFlag(F6TeoTruth) }),
                N("why", "Yardım mı? (Gülüyor.) Burada kimse kimseye yardım etmez. Ben sadece sonunu görmek istiyorum. Bu sefer farklı mı bitecek?", ""),
                N("bye", "Sessiz ol. O hep dinliyor.", ""));

            DialogueData teoFirst = Dialogue("DLG_Teo_First",
                N("start", "Şşşt! Eğil! (Fısıltıyla) Duyuyor musun? Tık... tık... Gözcü. Kör ama her adımını duyar.", null,
                    Ch("Sen kimsin?", "who"),
                    Ch("Gözcü ne?", "gozcu"),
                    Ch("Buradan nasıl aşağı inerim?", "down")),
                N("who", "Yirmi dokuz. Eskiden bu kameraları ben kurardım. Şimdi onlar beni izliyor. Sen... yüzün tanıdık. Daha önce burada mıydın?", "down"),
                N("gozcu", "Avludaki bekçi. Gözleri yok, kulakları var. Koşarsan tüm avlu duyar. Eğilirsen dibinden geçebilirsin. Yakalarsa uyandığında yine asansörün önündesin. Ama her seferinde biraz daha az şey hatırlarsın.", "down"),
                N("down", "Asansörü kameralar izliyor, döngüye almadan inemezsin. Önce arşiv kapısını gören kameraları tekrar moduna al.", "list"),
                N("list", "Kapıyı üç kamera görüyor: <b>K1, K3 ve K4</b>. Kodları direklerde yazar. Kontrol odasındaki terminale gir. Yanlış kod girersen alarm çalar... ve O gelir.", "",
                    onEnter: new[] { GiveClue(c.teoList), SetFlag(F6MetTeo) }));

            c.teo.Add(Cond("Döngüden sonra", teoAfterLoop, required: new[] { F6LoopSet }));
            c.teo.Add(Cond("Tanıştıktan sonra", teoConfront, required: new[] { F6MetTeo }));
            c.teo.Add(Cond("İlk karşılaşma", teoFirst));
        }

        // ================= helpers =================

        private static T LoadOrCreate<T>(string folder, string name) where T : ScriptableObject
        {
            string dir = $"{DataRoot}/{folder}";
            string path = $"{dir}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static ClueData Clue(string id, string title, int floor, string description)
        {
            var clue = LoadOrCreate<ClueData>("Items", "Clue_" + id);
            clue.id = id; clue.title = title; clue.floor = floor; clue.description = description;
            EditorUtility.SetDirty(clue);
            return clue;
        }

        private static FloorData Floor(string asset, int number, string name, string subtitle, string unlockFlag,
            Color fog, float density, Color ambient, params (string text, string flag, string hint)[] steps)
        {
            var f = LoadOrCreate<FloorData>("Floors", asset);
            f.floorNumber = number; f.displayName = name; f.subtitle = subtitle; f.elevatorUnlockFlag = unlockFlag;
            f.fogColor = fog; f.fogDensity = density; f.ambientColor = ambient;
            f.objectives = new List<ObjectiveStep>();
            foreach (var s in steps) f.objectives.Add(new ObjectiveStep { text = s.text, completeFlag = s.flag, hint = s.hint });
            EditorUtility.SetDirty(f);
            return f;
        }

        private static DialogueData Dialogue(string asset, params DialogueNode[] nodes)
        {
            var d = LoadOrCreate<DialogueData>("Dialogue", asset);
            d.startNodeId = "start";
            d.nodes = new List<DialogueNode>(nodes);
            EditorUtility.SetDirty(d);
            return d;
        }

        private static DialogueNode N(string id, string text, string next, params DialogueChoice[] choices) =>
            new DialogueNode { id = id, text = text, nextNodeId = next ?? "", choices = new List<DialogueChoice>(choices) };

        private static DialogueNode N(string id, string text, string next, DialogueAction[] onEnter) =>
            new DialogueNode { id = id, text = text, nextNodeId = next, onEnter = new List<DialogueAction>(onEnter) };

        private static DialogueChoice Ch(string text, string next, params DialogueAction[] actions) =>
            new DialogueChoice { text = text, nextNodeId = next, actions = new List<DialogueAction>(actions) };

        /// <summary>A choice that needs clues; shown greyed out (not hidden) so the player knows something is missing.</summary>
        private static DialogueChoice ChCond(string text, string next, ClueData[] clues) =>
            new DialogueChoice
            {
                text = text, nextNodeId = next, hideIfUnavailable = false,
                condition = new DialogueCondition { requiredClues = new List<ClueData>(clues) }
            };

        private static DialogueAction SetFlag(string id) => new DialogueAction { type = DialogueActionType.SetFlag, value = id };
        private static DialogueAction RaiseEvent(string id) => new DialogueAction { type = DialogueActionType.RaiseEvent, value = id };
        private static DialogueAction GiveClue(ClueData clue) => new DialogueAction { type = DialogueActionType.GiveClue, clue = clue };

        private static ConditionalDialogue Cond(string note, DialogueData d, string[] required = null, ClueData[] clues = null) =>
            new ConditionalDialogue
            {
                note = note, dialogue = d,
                condition = new DialogueCondition
                {
                    requiredFlags = new List<string>(required ?? new string[0]),
                    requiredClues = new List<ClueData>(clues ?? new ClueData[0])
                }
            };
    }
}
