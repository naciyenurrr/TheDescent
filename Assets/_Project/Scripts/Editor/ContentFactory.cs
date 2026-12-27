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
    public static partial class ContentFactory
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

        public const string F5MetSelin = "F5_MET_SELIN";
        public const string F5TookPill = "F5_TOOK_PILL";       // condition for the alternative ending (Kat 1)
        public const string F5RefusedPill = "F5_REFUSED_PILL";
        public const string F5PressureOk = "F5_PRESSURE_OK";
        public const string F5ReadProtocol = "F5_READ_PROTOCOL";
        public const string F5SelinYielded = "F5_SELIN_YIELDED"; // unlocks the elevator
        public const string ArrivedF4 = "ARRIVED_F4";

        public const string F4MetBekir = "F4_MET_BEKIR";
        public const string F4BoilerOpen = "F4_BOILER_OPEN";
        public const string F4G3Online = "F4_G3_ONLINE";
        public const string F4LiftPowered = "F4_LIFT_POWERED";   // unlocks the elevator
        public const string F4ReadCycle = "F4_READ_CYCLE";
        public const string F4BekirTruth = "F4_BEKIR_TRUTH";
        public const string ArrivedF3 = "ARRIVED_F3";

        public const string F3MetMara = "F3_MET_MARA";
        public const string F3InformantKnown = "F3_INFORMANT_KNOWN";
        public const string F3Decided = "F3_DECIDED";
        public const string F3HandedOver = "F3_HANDED_OVER";       // read by Floor 1's ending
        public const string F3Spared = "F3_SPARED";                // read by Floor 1's ending
        public const string F3ElevatorOpen = "F3_ELEVATOR_OPEN";   // unlocks the elevator
        public const string F3MaraPromise = "F3_MARA_PROMISE";
        public const string ArrivedF2 = "ARRIVED_F2";

        public const string F2InArchive = "F2_IN_ARCHIVE";
        public const string F2ReadSample = "F2_READ_SAMPLE";
        public const string F2OfficeOpen = "F2_OFFICE_OPEN";
        public const string F2ReadDocs = "F2_READ_DOCS";
        public const string F2Unlocked = "F2_UNLOCKED";            // unlocks the elevator
        public const string ArrivedF1 = "ARRIVED_F1";

        public const string F1Records = "F1_RECORDS";
        public const string F1Shutdown = "F1_SHUTDOWN";
        public const string F1Truth = "F1_TRUTH";
        public const string F1Decided = "F1_DECIDED";
        public const string F1SurfaceOpen = "F1_SURFACE_OPEN";
        public const string EndingSurface = "ENDING_SURFACE";
        public const string Ending42 = "ENDING_42";

        /// <summary>Floor 2 access code: pieces learned on floors 6, 4 and 3.</summary>
        public static readonly (string label, string question, string answer)[] F2Code =
        {
            ("KAMERA", "1/3 · KAMERA — K1 bozuk. Arşiv kapısını onun yerine izleyen kameranın döngü kodu (3 hane).", "952"),
            ("KAPATMA SIRASI", "2/3 · KAPATMA SIRASI — Makine katındaki acil durum kapatma sırası (4 hane).", "3142"),
            ("TARİH", "3/3 · TARİH — Söz verilen gece. Gün ve ay, GGAA (4 hane).", "1403"),
        };

        /// <summary>Irrigation lines: which days each plant bed is watered. Today (lab calendar) is Thursday.</summary>
        public static readonly (string valve, string plant, string days, float bar)[] F5Lines =
        {
            ("A", "Eğrelti",  "Pazartesi, Perşembe", 2f),
            ("B", "Sarmaşık", "Salı, Cuma",          3f),
            ("C", "Yosun",    "Perşembe, Pazar",     2f),
            ("D", "Ihlamur",  "Çarşamba, Perşembe",  1f),
        };
        public static readonly bool[] F5Solution = { true, false, true, true }; // the Thursday lines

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
            public FloorData floor7, floor6, floor5, floor4, floor3, floor2, floor1;
            public ClueData f2Notice, f2Sample, f2Docs, f2Kayit42, f1Truth;
            public List<ConditionalDialogue> director = new List<ConditionalDialogue>();
            public ClueData maraAccount, roster, seating, laundryLog, hookKey, kaanStatement, defneStatement, kaanLetter, defnePhoto, maraDate;
            public List<ConditionalDialogue> mara3 = new List<ConditionalDialogue>(), defne = new List<ConditionalDialogue>(), kaan = new List<ConditionalDialogue>();
            public ClueData loadChart, bekirLog, breakerSequence, cycleDiagram, energyLedger;
            public List<ConditionalDialogue> bekir = new List<ConditionalDialogue>();
            public ClueData[] plantLabels;
            public ClueData labCalendar, pumpPlate, pillNote, doseLedger, patientFile, protocol, selinLetter;
            public List<ConditionalDialogue> selin = new List<ConditionalDialogue>();
            public ClueData teoList, maintenanceLog, tape39, tape40;
            public ClueData[] cameraCodes;
            public List<ConditionalDialogue> teo = new List<ConditionalDialogue>();
            public List<ConditionalDialogue> mara = new List<ConditionalDialogue>();
            public List<ConditionalDialogue> registrar = new List<ConditionalDialogue>();
            public List<ClueData> allClues = new List<ClueData>();
            public ClueData adaFile;
            public Dictionary<int, Secret> secrets = new Dictionary<int, Secret>();
            public List<DeductionData> deductions = new List<DeductionData>();
        }

        public static Content CreateAll()
        {
            var c = new Content();

            // ---------------- Clues ----------------
            c.intakeForm = Clue("F7_INTAKE_FORM", "Kabul Formu", 7,
                "Denek No: 41\nİsim: ████████ (silinmiş)\nDurum: YENİDEN KAYIT\nFotoğraf: yok\n\nKenara el yazısıyla: \"Bu sefer kendini hatırla.\"");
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
            BuildMysteries(c);
            return c;
        }

        // =====================================================================================
        //  FLOOR 6 — SURVEILLANCE ("Gözetim Katı")
        //  Teo (Denek 29), the Eye on its rail, the camera-loop terminal, the archive tapes.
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
                "Teo'ya göre arşiv kapısını üç kamera görüyor: <b>K1, K3, K4</b>.\nÜçünün kodunu kontrol odasındaki terminale girersen kameralar tekrar moduna geçer ve kapı açılır.\n\"Yanlış kod girersen alarm çalar. O zaman O uyanır.\"");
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
                 "Asansörden çıkınca <b>soldaki</b> (doğu) kapıdan kontrol odasına gir, oradan kuzeydeki <b>bakım koridoruna</b> geç. Koridorun dibinde biri saklanıyor."),
                ("Arşiv kapısını gören kameraları döngüye al.", F6LoopSet,
                 "Kodlar avludaki <b>kamera direklerinde</b> yazılı. Avlunun tavanındaki rayda <b>Göz</b> geziyor: sağırdır, yalnızca ışık konisinin içini görür. Işığın dışında kal, duvarların arkasına geç. " +
                 "Kodları kontrol odasındaki terminale gir. Teo'nun listesine körü körüne güvenme: kontrol odasındaki <b>bakım defterini</b> oku."),
                ("Arşivdeki kayıtları izle.", F6SawTapes,
                 "Arşiv, asansörden çıkınca <b>sağdaki</b> (batı) kapı. Döngü kurulunca kilidi açıldı. İçerideki monitöre bak."),
                ("Asansörle aşağı in.", ArrivedF5,
                 "Asansör kapısının sağındaki panelden asansörü çağır, kabine gir ve aşağı in."));
            c.floor6.elevatorLockedMessage = "ERİŞİM REDDEDİLDİ — Kameralar asansörü izliyor. Önce döngüyü kur.";
            EditorUtility.SetDirty(c.floor6);

            BuildFloor5Content(c);
            BuildFloor4Content(c);
            BuildFloor3Content(c);
            BuildFloor2Content(c);
            BuildFloor1Content(c);

            // ---------------- Teo (Denek 29): paranoid former technician ----------------
            DialogueData teoAfterLoop = Dialogue("DLG_Teo_AfterLoop",
                N("start", "Kameralar tekrarda. Şu an ekranlarda dünün koridoru dönüyor. Kimse seni görmüyor... bir süreliğine.", "s2"),
                N("s2", "Arşive bak. Gördüğüne inanma. Ya da inan. Burada ikisi de aynı kapıya çıkıyor.", ""));

            DialogueData teoConfront = Dialogue("DLG_Teo_Confront",
                N("start", "Yine mi sen? Kodları buldun mu? Işıktan uzak dur, diyorum!", null,
                    ChCond("Bakım defterine göre K1 üç haftadır bozuk. İmza: Teknisyen 29.", "truth", new[] { c.maintenanceLog }),
                    Ch("Neden bana yardım ediyorsun?", "why"),
                    Ch("Sonra konuşuruz.", "bye")),
                N("truth", "(Uzun bir sessizlik. Uzakta, rayın üstünde bir motor vızıldıyor.) ...Demek okuyorsun. İyi.", "truth2"),
                N("truth2", "Evet, defteri ben yazdım. K1 kör. Kapıyı K2 görüyor. Seni denemem gerekiyordu. Geçen sefer listeye körü körüne güvendin ve...", "truth3"),
                N("truth3", "Boş ver. Doğru liste: <b>K2, K3, K4</b>. Bu sefer işe yarasın.", "",
                    onEnter: new[] { SetFlag(F6TeoTruth) }),
                N("why", "Yardım mı? (Gülüyor.) Burada kimse kimseye yardım etmez. Ben sadece sonunu görmek istiyorum. Bu sefer farklı mı bitecek?", ""),
                N("bye", "Gölgede kal. O hep bakıyor.", ""));

            DialogueData teoFirst = Dialogue("DLG_Teo_First",
                N("start", "Işıktan çekil! (Seni duvarın dibine çekiyor.) Duyuyor musun? Rayın üstünde bir motor. Göz. Sağırdır, istediğin kadar bağır. Ama ışığı değerse seni görür.", null,
                    Ch("Sen kimsin?", "who"),
                    Ch("Göz ne?", "goz"),
                    Ch("Buradan nasıl aşağı inerim?", "down")),
                N("who", "Yirmi dokuz. Eskiden bu kameraları ben kurardım. Şimdi onlar beni izliyor. Sen... yüzün tanıdık. Daha önce burada mıydın?", "down"),
                N("goz", "Avlunun tavanında, rayda gezen bir kamera. Gördüğü tek yer ışığının içi. Seni görürse avlu kapısını indirir ve kırmızıya döner. O zaman bir duvarın arkasına geç, sabret. Kırmızı ışıkta kalırsan yine asansörün önünde uyanırsın.", "down"),
                N("down", "Asansörü kameralar izliyor, döngüye almadan inemezsin. Önce arşiv kapısını gören kameraları tekrar moduna al.", "list"),
                N("list", "Kapıyı üç kamera görüyor: <b>K1, K3 ve K4</b>. Kodları direklerde yazar. Kontrol odasındaki terminale gir. Yanlış kod girersen alarm çalar... ve O uyanır.", "",
                    onEnter: new[] { GiveClue(c.teoList), SetFlag(F6MetTeo) }));

            c.teo.Add(Cond("Döngüden sonra", teoAfterLoop, required: new[] { F6LoopSet }));
            c.teo.Add(Cond("Tanıştıktan sonra", teoConfront, required: new[] { F6MetTeo }));
            c.teo.Add(Cond("İlk karşılaşma", teoFirst));
        }

        // =====================================================================================
        //  FLOOR 5 — THE GARDEN ("Bahçe": infirmary and greenhouse)
        //  Dr. Selin Aras, the Gardener. Guardian by persuasion: her pill, her lies, the pruning protocol.
        // =====================================================================================
        private static void BuildFloor5Content(Content c)
        {
            // ---------------- clues ----------------
            c.plantLabels = new ClueData[F5Lines.Length];
            for (int i = 0; i < F5Lines.Length; i++)
            {
                var l = F5Lines[i];
                c.plantLabels[i] = Clue($"F5_LABEL_{l.valve}", $"Bitki Etiketi: {l.plant}", 5,
                    $"Saksıya iliştirilmiş plastik etiket:\n<b>{l.plant.ToUpper()}</b> — hat <b>{l.valve}</b>\nSulama günleri: <b>{l.days}</b>");
            }
            c.labCalendar = Clue("F5_CALENDAR", "Laboratuvar Takvimi", 5,
                "Duvar takvimi. <b>Pazartesi, Salı ve Çarşamba</b> kalın çarpılarla işaretlenmiş.\n" +
                "<b>Perşembe</b> kutusunda kırmızı mürekkep: \"SK-7 dağıtımı — 41 dahil.\"\nBugün, çarpısı olmayan ilk gün.");
            c.pumpPlate = Clue("F5_PUMP_PLATE", "Pompa Talimatı", 5,
                "Pompanın üstündeki pirinç plaka:\n\"Çalışma basıncı <b>5 bar</b>. Yalnızca <b>günün hatlarını</b> açın.\n" +
                "Kuru hatta basınç = patlama. Hidrolik kilit yalnızca doğru basınçta açılır.\"");
            c.pillNote = Clue("F5_PILL", "Sükûn (SK-7)", 5,
                "Bahçıvan'ın verdiği küçük yeşil hap. Ambalajında yalnızca <b>SK-7 — SÜKÛN</b> yazıyor.\n" +
                "Yuttuktan sonra omuzların gevşedi. Bir şey hatırlamaya çalıştın; ne olduğunu hatırlamıyorsun.");
            c.doseLedger = Clue("F5_DOSE_LEDGER", "SK-7 Doz Defteri", 5,
                "İlaç laboratuvarındaki defter. Her satırda bir denek numarası ve bir tarih.\n" +
                "<b>41</b> numaralı satırda 40 tik var. Yanındaki not: \"Gönüllü alım düştü. Dozlar akşam yemeğine karıştırılsın. — S.A.\"");
            c.patientFile = Clue("F5_PATIENT_41", "Hasta Dosyası: Denek 41", 5,
                "Muayene odasındaki dosya.\nDENEK 41 — Budama seansı: <b>40</b>. Yan etki: rüyalarda tekrar eden bir asansör.\n" +
                "Hekim notu: \"Denek her inişte aynı cümleyi kuruyor: 'Kayıt 42'ye izin verme.' Kaynağı bulunamadı.\"");
            c.protocol = Clue("F5_PROTOCOL", "Budama Protokolü", 5,
                "MÜHÜRLÜ BELGE — TORTU PROGRAMI\n\n<b>BUDAMA PROTOKOLÜ</b>\n" +
                "1. Her inişin sonunda denek SK-7 ile 'budanır': bir önceki inişin anıları silinir, beceriler kalır.\n" +
                "2. Silinen anı yerine bir kimlik numarası verilir. Denek kendini numarasıyla tanır.\n" +
                "3. Uygulayıcı hekim, deneğe hapın <i>acıyı dindirdiğini</i> söyler. Bu, rızayı kolaylaştırır.\n\n" +
                "Onay: <b>Program Direktörü</b> — imza mürekkep lekesiyle örtülmüş. Harflerin eğimi... tanıdık.");
            c.selinLetter = Clue("F5_SELIN_LETTER", "Bahçıvan'ın Yarım Mektubu", 5,
                "Kayıt odasındaki masada, gönderilmemiş bir mektup:\n\"Direktör, artık kendime bile yalan söyleyemiyorum. " +
                "Onlara hap acıyı alır diyorum; hap yalnızca onları alıyor. Kırk birinci kez aynı yüzü budamak istemiyorum.\" — S.A.");
            c.allClues.AddRange(c.plantLabels);
            c.allClues.AddRange(new[] { c.labCalendar, c.pumpPlate, c.pillNote, c.doseLedger, c.patientFile, c.protocol, c.selinLetter });

            // ---------------- floor ----------------
            c.floor5 = Floor("Floor_05_Garden", 5, "Bahçe", "Burada her şey büyür. Anılar hariç.", F5SelinYielded,
                new Color(0.05f, 0.09f, 0.06f), 0.022f, new Color(0.3f, 0.38f, 0.3f),
                ("Seradaki kadınla konuş.", F5MetSelin,
                 "Asansörden çıkınca <b>güneydeki</b> geniş açıklıktan yeşil ışıklı seraya gir. Bitkilerin arasında beyaz önlüklü biri var."),
                ("Mühürlü kayıt odasını aç: seranın sulama basıncını ayarla.", F5PressureOk,
                 "Vanalar ve pompa seranın <b>güneydoğu</b> köşesinde. Toprağın altında <b>Sarmaşık</b> var: adımları hisseder. Taş yolda kal, toprakta eğil ve ara ver. Her saksının <b>etiketinde</b> hattı ve sulama günleri yazar. " +
                 "Bugünün hangi gün olduğunu doğudaki <b>ilaç laboratuvarının</b> takviminden öğren. Yalnızca bugünün hatlarını aç, sonra pompayı çalıştır."),
                ("Kayıt odasındaki belgeleri oku.", F5ReadProtocol,
                 "Kayıt odası, batıdaki <b>muayene koridorunun</b> kuzey ucunda. Hidrolik kapı artık açık."),
                ("Bahçıvan'ı yüzleştir: belgeleri ona göster.", F5SelinYielded,
                 "Bahçıvan asansörün iznini veriyor. Seraya dön ve onunla konuş. <b>Budama Protokolü</b> ve laboratuvardaki <b>doz defteri</b> yanında olsun."),
                ("Asansörle aşağı in.", ArrivedF4,
                 "Asansör kapısının sağındaki panelden asansörü çağır, kabine gir ve aşağı in."));
            c.floor5.elevatorLockedMessage = "ASANSÖR KİLİTLİ — Bahçıvan'ın onayı olmadan kimse aşağı inmez.";
            EditorUtility.SetDirty(c.floor5);


            // ---------------- Dr. Selin Aras, the Gardener ----------------
            DialogueData yielded = Dialogue("DLG_Selin_Yielded",
                N("start", "Asansör açık. Git. (Sırtını dönüyor, bir yaprağı siliyor.) Aşağıda bir makine var, seni bekleyen. Beni affetme.", ""));

            DialogueData confront = Dialogue("DLG_Selin_Confront",
                N("start", "Kayıt odasını açmışsın. (Sesi hâlâ yumuşak, elleri değil.) Bir şey mi buldun, canım?", null,
                    ChCond("Budama Protokolü: \"Hapın acıyı dindirdiğini söyle, rızayı kolaylaştırır.\" Bu senin cümlen.", "p1",
                        new[] { c.protocol, c.doseLedger }),
                    Ch("Hiçbir şey. Gitmek istiyorum.", "stall")),
                N("p1", "O bir... yönerge. Ben yazmadım. Ben sadece uyguluyorum.", null,
                    ChCond("Doz defteri: \"Dozlar akşam yemeğine karıştırılsın. — S.A.\" Bunu da mı başkası yazdı?", "p2",
                        new[] { c.doseLedger }),
                    Ch("Peki. Özür dilerim.", "stall")),
                N("p2", "(Uzun bir sessizlik. Bir damla su yere düşüyor.) ...Gönüllü almayı bıraktınız. Sen bıraktın. Kırk kez yüzüme bakıp hayır dedin.", "p3"),
                N("p3", "Hap acıyı almıyor, biliyorum. Seni alıyor. Ama sen her seferinde geri geliyorsun ve ben her seferinde yeniden budamak zorundayım.", "p4"),
                N("p4", "Git. Asansörün kilidini açtım. Ve 41... protokoldeki imza. O eğimi ben de tanıyorum.", "",
                    onEnter: new[] { SetFlag(F5SelinYielded) }),
                N("stall", "O zaman bahçede kal biraz. Acele etme. Burada hiçbir şey acı vermez.", ""));

            DialogueData second = Dialogue("DLG_Selin_Second",
                N("start", "Hâlâ ayaktasın. Yorgunsun, görüyorum.", null,
                    Ch("Asansör neden çalışmıyor?", "lift"),
                    Ch("Kayıt odasında ne var?", "room"),
                    ChFlagNot("Hapı... yine de alayım.", "pill", F5TookPill, new[] { GiveClue(c.pillNote), SetFlag(F5TookPill) }),
                    Ch("Hiç.", "bye")),
                N("lift", "Çünkü ben izin vermedim. Aşağıdakiler yeni gelenleri hazır olmadan istemez. Hazır olduğunda bilirim.", ""),
                N("room", "Eski kayıtlar. Kilidi sulama hattına bağlı; o boruları kimse doğru açamıyor zaten. Toprağa basma, olur mu? Kökler her adımı hisseder. Yalnız buhardan korkarlar.", ""),
                N("pill", "(Gülümsüyor.) Aferin. Bak, hemen geçiyor. Hiçbir şey acı vermiyor artık, değil mi?", ""),
                N("bye", "Bahçe seni bekler.", ""));

            DialogueData first = Dialogue("DLG_Selin_First",
                N("start", "(Bir saksıya eğilmiş, yapraklardan tozu siliyor.) Ah. Yeni bir yüz... yoksa eski bir yüz mü? Hoş geldin bahçeme.", null,
                    Ch("Sen kimsin?", "who"),
                    Ch("Buradan nasıl aşağı inerim?", "down")),
                N("who", "Burada bana Bahçıvan derler. Kâğıtlarda Dr. Selin Aras. Ben iyileştiririm. Yukarıdan gelenlerin çoğu çok yorgun olur.", "offer"),
                N("down", "Acele ediyorsun. Herkes eder. Asansör benim iznimle çalışır ve sen henüz hazır değilsin.", "offer"),
                N("offer", "(Önlüğünün cebinden küçük yeşil bir hap çıkarıyor.) Al bunu. <b>Sükûn</b>. Acıyı dindirir. Gördüklerin, kameralar, o bant... hepsi yumuşar.", null,
                    Ch("Hapı al.", "took", GiveClue(c.pillNote), SetFlag(F5TookPill), SetFlag(F5MetSelin)),
                    Ch("Almayacağım.", "refuse", SetFlag(F5RefusedPill), SetFlag(F5MetSelin))),
                N("took", "(Hap dilinin üstünde eriyor, tadı nane ve demir.) Aferin. Bak, omuzların indi bile. Şimdi dolaş biraz. Bahçe seni bekler.", ""),
                N("refuse", "(Gülümsemesi bir an donuyor.) Elbette. Zorla olmaz. Hiçbir şey zorla olmaz burada. Fikrini değiştirirsen bahçedeyim.", ""));

            c.selin.Add(Cond("Teslim olduktan sonra", yielded, required: new[] { F5SelinYielded }));
            c.selin.Add(Cond("Protokolü okuduktan sonra", confront, required: new[] { F5ReadProtocol }));
            c.selin.Add(Cond("Tanıştıktan sonra", second, required: new[] { F5MetSelin }));
            c.selin.Add(Cond("İlk karşılaşma", first));
        }

        // =====================================================================================
        //  FLOOR 4 — THE MACHINE FLOOR ("Makine Katı")
        //  Usta Bekir (maintenance man), the current in the metal floor (gone while the machines stand still),
        //  the power-distribution puzzle, and the reveal: the elevator is powered by the cycle itself.
        // =====================================================================================
        private static void BuildFloor4Content(Content c)
        {
            // ---------------- clues ----------------
            c.loadChart = Clue("F4_LOAD_CHART", "Yük Çizelgesi", 4,
                "Şalter panosunun yanına asılmış çizelge:\n" +
                "<b>G1</b> 2 birim · <b>G2</b> 2 birim · <b>G3</b> 2 birim (kazan dairesi)\n" +
                "Işıklar 1 · Kazan dairesi kapısı 1 · Havalandırma 1 · Asansör motoru <b>6</b>\n" +
                "\"Kapasiteyi aşan yük sigortayı attırır.\"");
            c.bekirLog = Clue("F4_BEKIR_LOG", "Bekir'in Vardiya Defteri", 4,
                "Yağ lekeli bir defter:\n\"G3 yine düştü. Senkron yalnızca <b>boş hatta</b> tutuyor: ana şalteri indir, " +
                "şalter <b>30 saniye</b> sonra kendini kurar.\"\n\"Salonun zemini kaçak yapıyor. Şerit önce <b>sarı</b> yanar, sonra çarpar. Hat boşken zemin ölüdür.\"");
            c.breakerSequence = Clue("F4_BREAKER_SEQ", "Acil Durum Kapatma Sırası", 4,
                "Ana şalterin yanındaki metal etiket:\nACİL DURUM KAPATMA SIRASI — <b>3 · 1 · 4 · 2</b>\n" +
                "<size=80%>Altına kazınmış: \"arşiv kapısı da bunu sorar\"</size>");
            c.cycleDiagram = Clue("F4_CYCLE_DIAGRAM", "Döngü Şeması", 4,
                "Kazan dairesinin duvarındaki şema. Asansör kabini bir halatla <b>karşı ağırlığa</b> bağlı. " +
                "Karşı ağırlığın yolunda bir dinamo: <b>G3 — DÖNGÜ JENERATÖRÜ</b>.\n" +
                "Dinamodan yukarı çıkan kablonun etiketi: \"KAT 7 — HÜCRE UYANDIRMA\".\n" +
                "Altta bir damga: <b>BİR DENEK İNER, BİR DENEK UYANIR.</b>");
            c.energyLedger = Clue("F4_ENERGY_LEDGER", "Enerji Defteri", 4,
                "Her satır bir iniş. Son satır:\n<b>İniş 40 — Denek 41 — üretim tamam. Karşı yük: Hücre 41 yeniden uyandırıldı.</b>\n" +
                "Üstteki otuz dokuz satırda da aynı hücre numarası var.");
            c.allClues.AddRange(new[] { c.loadChart, c.bekirLog, c.breakerSequence, c.cycleDiagram, c.energyLedger });

            // ---------------- floor ----------------
            c.floor4 = Floor("Floor_04_Machine", 4, "Makine Katı", "Asansörü besleyen şey burada.", F4LiftPowered,
                new Color(0.12f, 0.07f, 0.03f), 0.026f, new Color(0.42f, 0.31f, 0.22f),
                ("Makine katındaki bakımcıyı bul.", F4MetBekir,
                 "Asansörden çıkınca <b>doğudaki</b> şalter odasına gir. Uğultunun içinde biri çalışıyor."),
                ("Kazan dairesini aç: kapıya ve havalandırmaya güç ver.", F4BoilerOpen,
                 "Şalter odasındaki panodan <b>Kapı</b>yı ve <b>Havalandırma</b>yı aç. Panonun ekranında yük ve kapasite yazar. " +
                 "Kapasiteyi aşarsan sigorta atar ve makineler susar."),
                ("Üçüncü jeneratörü (G3) ana hatta bağla.", F4G3Online,
                 "G3, jeneratör salonunun batısındaki <b>kazan dairesinde</b>. Dolu hatta senkron olmaz: önce şalter odasındaki " +
                 "<b>ana şalteri</b> indir, sonra 30 saniye içinde kazan dairesine git ve G3'ün kolunu çevir. " +
                 "Hat boşken zeminde <b>akım</b> da yoktur: <b>servis kapısından</b> çık, salonu dümdüz geç."),
                ("Asansöre güç ver.", F4LiftPowered,
                 "Asansör motoru 6 birim ister; üç jeneratörün toplamı da 6. Panoda diğer her şeyi kapat, sonra <b>Asansör</b>ü aç. " +
                 "Işıklar sönecek; zemindeki <b>akım</b> sürecek. Sarı yanan şeride basma."),
                ("Asansörle aşağı in.", ArrivedF3,
                 "Asansör kapısının sağındaki panelden asansörü çağır, kabine gir ve aşağı in."));
            c.floor4.elevatorLockedMessage = "ASANSÖR KİLİTLİ — Motorda güç yok.";
            EditorUtility.SetDirty(c.floor4);


            // ---------------- Usta Bekir ----------------
            DialogueChoice askTruth = ChCond("Kazan dairesindeki şema: \"Bir denek iner, bir denek uyanır.\" Bu ne demek?", "truth",
                new[] { c.cycleDiagram });
            DialogueNode[] truth =
            {
                N("truth", "(İngiliz anahtarını yere bırakıyor.) Okudun demek. Asansör aşağı inerken bir karşı ağırlık yukarı çıkar. " +
                           "O ağırlık bir dinamoyu döndürür. Dinamo da yukarıda bir hücrenin kapısını açar.", "truth2"),
                N("truth2", "Biri iner, biri uyanır. Döngü kendini besliyor. Otuz yıldır bu makinenin yağını ben değiştiriyorum, evlat. " +
                            "Kırk kez indin. Her seferinde yukarıda biri gözlerini açtı.", "truth3"),
                N("truth3", "Kim olduğunu soracaksın. Defterde yazmaz. Ama Hücre 41 bir gün bile boş kalmadı.", "",
                    onEnter: new[] { SetFlag(F4BekirTruth) }),
            };

            DialogueData afterLift = Dialogue("DLG_Bekir_AfterLift", Nodes(
                N("start", "Motor dönüyor, duyuyor musun? Işıksız in. Aşağıda insanlar var: Kat 3, koğuş. Sıcak, kalabalık. " +
                           "Orada kimse kimseye güvenmez.", null,
                    askTruth, Ch("Sen gelmiyor musun?", "stay"), Ch("Hoşça kal, Bekir.", "bye")),
                N("stay", "Ben gidersem bu kolu kim çeker? (Gülüyor, gülmüyor.) Git.", ""),
                N("bye", "Kolu ben çektim, sen inersin. Hep böyle oldu.", ""),
                truth));

            DialogueData afterG3 = Dialogue("DLG_Bekir_AfterG3", Nodes(
                N("start", "G3 dönüyor! Otuz yıl sonra ilk kez kendi sesiyle. Şimdi asansöre altı birim ver. " +
                           "Bu, ışıkları da kapatmak demek. Karanlıkta zemine bak: sarı yanan şerit birazdan çarpar.", null,
                    askTruth, Ch("Tamam.", "")),
                truth));

            DialogueData hints = Dialogue("DLG_Bekir_Hints", Nodes(
                N("start", "Yine mi sen? Söyle, uğultu yüzünden bağırman gerekmez.", null,
                    Ch("Panoda ne yapmalıyım?", "panel"),
                    Ch("G3'ü nasıl çalıştırırım?", "g3"),
                    askTruth,
                    Ch("Hiç.", "bye")),
                N("panel", "Kapı bir birim, havalandırma bir birim. Işıklar da açıksa üç eder, iki jeneratör dört verir: sığarsın. " +
                           "Altı birimlik asansörü şimdi zorlarsan sigorta atar, her şey susar. Zemindeki akım da, sekiz saniyeliğine.", ""),
                N("g3", "Ana şalteri indir, hat boşalsın. Otuz saniyen olur. Makineler durunca zemindeki akım da kesilir; " +
                        "arkadaki <b>servis kapısından</b> çık, salonu dümdüz geç, kazan dairesinde kolu çevir. " +
                        "Otuz saniye dolunca zemin yeniden canlanır.", ""),
                N("bye", "Zemini izle. Sarı yanan yere basma.", ""),
                truth));

            DialogueData first = Dialogue("DLG_Bekir_First",
                N("start", "(Bir jeneratörün kapağına yarı gömülmüş, elinde bir İngiliz anahtarı.) Kapıyı aralık bırakma, uğultu kaçmasın. " +
                           "...Yeni misin? Burada herkes yeni. Ben Bekir. Eskiden Usta Bekir derlerdi, diyecek kimse kalmadı.", null,
                    Ch("Asansör neden inmiyor?", "lift", SetFlag(F4MetBekir)),
                    Ch("Salonun zemini neden parlıyor?", "akim", SetFlag(F4MetBekir))),
                N("lift", "Asansörün motoru altı birim çeker. Bu iki jeneratör ancak dört verir. Üçüncüsü, G3, kazan dairesinde sustu. Senkronu kaçtı.", "plan"),
                N("akim", "Akım kaçıyor. Jeneratörler dönerken zemin canlı: elektrik kuzeyden güneye dalga dalga yürür. Şerit önce sarı yanar, sonra çarpar. " +
                             "Dalganın arkasından yürü, siyah paspaslarda dinlen. Üst üste üç kez çarpılan bir daha kalkmaz.", "plan"),
                N("plan", "Kazan dairesinin kapısı elektrikli. İçerisi buhar dolu, çünkü havalandırma kapalı. Panodan ikisine güç ver. " +
                          "Sonra G3: dolu hatta senkron olmaz. Ana şalteri indirirsen her şey susar. Otuz saniyen olur.", null,
                    Ch("Otuz saniye mi?", "thirty"),
                    Ch("Anladım.", "end")),
                N("thirty", "Ana şalter kendini yeniden kurar; eski bir emniyet. Şalterden kazana yetişirsin. " +
                            "O otuz saniye zemin de ölüdür. Servis kapısından çık, oyalanma.", "end"),
                N("end", "Ben buradayım. Hep buradaydım.", ""));

            c.bekir.Add(Cond("Asansöre güç verildikten sonra", afterLift, required: new[] { F4LiftPowered }));
            c.bekir.Add(Cond("G3 bağlandıktan sonra", afterG3, required: new[] { F4G3Online }));
            c.bekir.Add(Cond("Tanıştıktan sonra", hints, required: new[] { F4MetBekir }));
            c.bekir.Add(Cond("İlk karşılaşma", first));
        }

        /// <summary>Flattens nodes and node arrays (shared branches) into one list.</summary>
        private static DialogueNode[] Nodes(params object[] items)
        {
            var all = new List<DialogueNode>();
            foreach (object o in items)
            {
                if (o is DialogueNode n) all.Add(n);
                else if (o is DialogueNode[] arr) all.AddRange(arr);
            }
            return all.ToArray();
        }

        // =====================================================================================
        //  FLOOR 3 — THE WARD ("Koğuş")
        //  Mara (17, came down from above), Defne, Kaan. The guardian is the informant: one of them
        //  reports, and a report starts a roll call. Deduction from physical evidence, then a decision.
        // =====================================================================================
        private static void BuildFloor3Content(Content c)
        {
            // ---------------- clues ----------------
            c.maraAccount = Clue("F3_MARA_ACCOUNT", "Mara'nın Anlattığı", 3,
                "\"Salı gecesi biri nöbet kulübesinin <b>arka kapısını</b> açıp ihbar kutusuna not bıraktı. Ertesi sabah tünel planımız ortaya çıktı.\"\n" +
                "\"O kapı yalnızca yemekhanedeki <b>Kanca 3</b>'te asılı anahtarla açılır.\"");
            c.roster = Clue("F3_ROSTER", "Koğuş Listesi", 3,
                "KOĞUŞ 3 — MEVCUT\nDefne — 2 yıldır · Kaan — 3 yıldır\nYusuf, Ece — <b>Pazartesi'den beri revirde</b>\n" +
                "El yazısıyla eklenmiş: <b>Mara (17)</b> — üst kattan transfer, <b>Çarşamba 06:00</b>.");
            c.seating = Clue("F3_SEATING", "Yemekhane Oturma Düzeni", 3,
                "SALI AKŞAM YEMEĞİ\nMasa 1 (kapı yanı): Defne, Yusuf <size=80%>(boş)</size>\nMasa 2: —\n" +
                "Masa 3 (anahtar panosunun önü): <b>Kaan</b>, Ece <size=80%>(boş)</size>\n" +
                "Aşçının notu: \"Salı yemekten sonra <b>Kanca 3</b> boştu. Masa 3'ten başka kimse panoya uzanamaz.\"");
            c.laundryLog = Clue("F3_LAUNDRY_LOG", "Çamaşırhane Vardiya Defteri", 3,
                "SALI GECE VARDİYASI\nDefne 22:00 – 02:00\nKaan 22:00 – 23:30\n" +
                "Not: <b>Kurutucu 2</b> o gün yalnızca gece vardiyasında çalıştırıldı.");
            c.hookKey = Clue("F3_HOOK_KEY", "Kurutucudaki Anahtar", 3,
                "Kurutucu 2'nin tüy filtresinin içinde, hâlâ ılık bir anahtar.\nEtiketi: <b>KANCA 3 — Nöbet kulübesi, arka kapı</b>.\n" +
                "Biri onu kullandıktan sonra çamaşırların arasına saklamış.");
            c.kaanStatement = Clue("F3_KAAN_STATEMENT", "Kaan'ın İfadesi", 3,
                "\"Salı akşamı yemekten sonra doğruca koğuşa döndüm. Çamaşırhaneye o gece hiç uğramadım.\"");
            c.defneStatement = Clue("F3_DEFNE_STATEMENT", "Defne'nin İfadesi", 3,
                "\"Kaan 23:30'da çıktı. Çıkmadan önce kurutucu 2'nin başında oyalandı; ben katlamaya dönmüştüm, ne yaptığını görmedim.\"");
            c.kaanLetter = Clue("F3_KAAN_LETTER", "Dolaptaki Mektup", 3,
                "Kaan'ın dolabında, katlanmış bir mektup: \"Baba, mektubun geldi. Annem iyi. Ne zaman geleceksin?\"\n" +
                "Zarfın üstünde mor bir damga: <b>TESİS POSTASI — ÖDÜL 12</b>.");
            c.defnePhoto = Clue("F3_DEFNE_PHOTO", "Yıpranmış Fotoğraf", 3,
                "Yemekhanede bir masanın altından ucu görünüyordu: denize bakan iki kız çocuğu. Arkasında: \"Defne ve Duru, 2009\".");
            c.maraDate = Clue("F3_MARA_DATE", "Mara'nın Tarihi", 3,
                "Bana verdiğin söz: \"Bir dahaki sefere ikimiz birden çıkacağız.\"\nTarih: <b>14 MART</b>. Kırkıncı inişinden önceki gece.");
            c.allClues.AddRange(new[] { c.maraAccount, c.roster, c.seating, c.laundryLog, c.hookKey,
                                        c.kaanStatement, c.defneStatement, c.kaanLetter, c.defnePhoto, c.maraDate });
            ClueData[] evidence = { c.roster, c.seating, c.laundryLog, c.hookKey };

            // ---------------- floor ----------------
            c.floor3 = Floor("Floor_03_Ward", 3, "Koğuş", "Burada insanlar yaşıyor. Hâlâ.", F3ElevatorOpen,
                new Color(0.12f, 0.09f, 0.05f), 0.018f, new Color(0.5f, 0.42f, 0.32f),
                ("Koğuştakilerle tanış: Mara'yı bul.", F3MetMara,
                 "Mara <b>yemekhanede</b>, koridorun doğusunda."),
                ("Muhbiri bul.", F3InformantKnown,
                 "Dört kanıt gerek: <b>koğuş listesi</b>, <b>yemekhane oturma düzeni</b>, <b>çamaşırhane defteri</b> ve kayıp <b>anahtar</b>. " +
                 "Hepsine uyan tek bir kişi var. Bulunca Mara'ya söyle. Birinin eşyalarını karıştırırken kimin baktığına dikkat et: " +
                 "<b>muhbir</b> görürse ihbar eder, <b>sayım</b> başlar. Süre dolmadan 41 numaralı ranzana dön."),
                ("Muhbirle yüzleş ve kararını ver.", F3Decided,
                 "Kaan <b>koğuşta</b>, dolapların yanında."),
                ("Asansörün kilidini aç.", F3ElevatorOpen,
                 "Kaan'ı koruduysan: çamaşırhanenin batı duvarındaki ızgaradan tünele gir (<b>eğilerek</b>), " +
                 "bakım odasındaki <b>asansör kilidi</b> kolunu çek."),
                ("Mara'yla son kez konuş.", F3MaraPromise,
                 "Mara yemekhanede."),
                ("Asansörle aşağı in.", ArrivedF2,
                 "Asansör kapısının sağındaki panelden asansörü çağır, kabine gir ve aşağı in."));
            c.floor3.elevatorLockedMessage = "ASANSÖR KİLİTLİ — Koğuş 3'te sayım sürüyor.";
            EditorUtility.SetDirty(c.floor3);
            // ---------------- Mara ----------------
            DialogueData MaraReveal(string asset, string decisionLine) => Dialogue(asset,
                N("start", "(Uzun süre yüzüne bakıyor.) Yedinci katta, hücrenin altına o notu ben bıraktım. Çünkü seni tanıyordum.", "two"),
                N("two", decisionLine, "three"),
                N("three", "Sen kırk kez indin. Ben on yedi. Bir keresinde, tam bu masada, bana bir söz verdin.", null,
                    Ch("Ne sözü?", "promise"), Ch("Hatırlamıyorum.", "forgot")),
                N("forgot", "Biliyorum. Hiçbir zaman hatırlamıyorsun. O yüzden ben hatırlıyorum.", "promise"),
                N("promise", "\"Bir dahaki sefere ikimiz birden çıkacağız.\" Tarihi unutmadım: <b>14 Mart</b>. Kırkıncı inişinden önceki gece. " +
                             "Aşağıda birileri sana tarih soracak. Bunu söyle.", "end",
                    new[] { GiveClue(c.maraDate), SetFlag(F3MaraPromise) }),
                N("end", "Git. Bu sefer sözünü tut.", ""));

            DialogueData maraAfter = Dialogue("DLG_Mara_F3_After",
                N("start", "Asansör seni bekliyor. 14 Mart. Unutma.", ""));
            DialogueData revealHanded = MaraReveal("DLG_Mara_F3_Reveal_Handed",
                "Kaan'ı verdin. Belki haklıydın. Ama buradakiler de hep böyle başladı: birini vererek.");
            DialogueData revealSpared = MaraReveal("DLG_Mara_F3_Reveal_Spared",
                "Kaan'ı korudun. Eskiden de böyleydin. Herkesi kurtarmaya çalışırdın, sonunda kendini bile.");
            DialogueData maraWaiting = Dialogue("DLG_Mara_F3_Waiting",
                N("start", "Kaan koğuşta, dolapların yanında. Ne yapacağına sen karar ver. Ben karışmam.", ""));

            DialogueData maraHub = Dialogue("DLG_Mara_F3_Hub",
                N("start", "Bir şey buldun mu?", null,
                    ChIf("Muhbiri buldum.", "accuse", null, new[] { DistrustFlag("MARA") }, evidence, false),
                    Ch("O gece ne olduğunu bir daha anlat.", "story"),
                    ChIf("Eşyalarını karıştırdığım için özür dilerim.", "sorry", new[] { DistrustFlag("MARA") }, null, null, true, RaiseEvent("TRUST+MARA")),
                    ChIf("(Mara sana güvenmiyor. Önce özür dile.)", "", new[] { DistrustFlag("MARA") }, null, null, true),
                    Ch("Sonra konuşuruz.", "")),
                N("story", "Salı gecesi biri nöbet kulübesinin arka kapısını açtı ve ihbar kutusuna not bıraktı. O kapıyı Kanca 3'teki anahtar açar. " +
                           "Kimin aldığını, nereye sakladığını bul. Kanıtlar konuşur; insanlar yalan söyler.", ""),
                N("sorry", "(Omuz silkiyor.) Burada herkes herkesi karıştırıyor. Bir dahakine bana sor.", ""),
                N("accuse", "Kim?", null,
                    Ch("Defne.", "wrong", RaiseEvent("TRUST-MARA")),
                    Ch("Kaan.", "right", SetFlag(F3InformantKnown)),
                    Ch("Sensin, Mara.", "wrongMara", RaiseEvent("TRUST-MARA"))),
                N("wrong", "(Başını sallıyor.) Kanıtların bunu söylemiyor. Bir daha bak: kim nerede oturdu, kim ne zaman oradaydı.", ""),
                N("wrongMara", "Salı gecesi ben daha yukarıdaydım. Listeye bak.", ""),
                N("right", "(Sesini alçaltıyor.) Masa 3. Gece vardiyası. Kurutucu. ...Kaan'ın bir kızı var dışarıda. " +
                           "Onu yönetime verirsen sayımlar biter, asansör açılır. Vermezsen... başka bir yol bulman gerekir. Karar senin.", ""));

            DialogueData maraFirst = Dialogue("DLG_Mara_F3_First",
                N("start", "(Tabağını itip sana bakıyor. Bir an bir şey söyleyecek gibi oluyor.) ...Otur. Burada ayakta durana bakarlar.", null,
                    Ch("Seni yukarıda gördüm. Kat 7'de.", "seen"),
                    Ch("Asansör neden kilitli?", "lock")),
                N("seen", "Herkes birini bir yerde görmüştür. Şimdi bunun sırası değil.", "lock"),
                N("lock", "Sayım. Biri bizi sattı: Salı gecesi nöbet kulübesinin arka kapısını açıp ihbar kutusuna not bıraktı. " +
                          "Tünel planımız ertesi sabah ortaya çıktı. Muhbir bulunana kadar koğuş kilitli, asansör de.", "who",
                    new[] { GiveClue(c.maraAccount), SetFlag(F3MetMara) }),
                N("who", "O kapı yalnızca yemekhanedeki Kanca 3'teki anahtarla açılır. Anahtar o geceden beri kayıp. " +
                         "Koğuş listesine, oturma düzenine, çamaşırhane defterine bak. Bulunca bana gel.", null,
                    Ch("Neden ben?", "why"), Ch("Bakacağım.", "")),
                N("why", "Çünkü sen kimseye ait değilsin. Henüz.", ""));

            c.mara3.Add(Cond("Söz verildikten sonra", maraAfter, required: new[] { F3MaraPromise }));
            c.mara3.Add(Cond("Teslim ettikten sonra: tanıma", revealHanded, required: new[] { F3HandedOver }));
            c.mara3.Add(Cond("Kurtardıktan sonra: tanıma", revealSpared, required: new[] { F3Spared }));
            c.mara3.Add(Cond("Muhbir bulundu, karar bekleniyor", maraWaiting, required: new[] { F3InformantKnown }));
            c.mara3.Add(Cond("Tanıştıktan sonra", maraHub, required: new[] { F3MetMara }));
            c.mara3.Add(Cond("İlk karşılaşma", maraFirst));

            // ---------------- Defne ----------------
            DialogueData defneAfter = Dialogue("DLG_Defne_After",
                N("start", "Kaan'ın kızı da bir fotoğraf olarak kalacak artık, değil mi? (Çamaşırı katlamaya devam ediyor.)", ""));
            DialogueData defneSpared = Dialogue("DLG_Defne_Spared",
                N("start", "Kaan bana anlattı. Onu vermedin. ...Teşekkür etmeyeceğim. Ama unutmayacağım.", ""));
            DialogueData defneCold = Dialogue("DLG_Defne_Cold",
                N("start", "(Sırtını dönüyor.) Benim eşyalarımla ne işin vardı?", null,
                    Ch("Özür dilerim. Bir daha olmayacak.", "sorry", RaiseEvent("TRUST+DEFNE")),
                    Ch("(Git.)", "")),
                N("sorry", "...Göreceğiz.", ""));
            DialogueData defneTrusting = Dialogue("DLG_Defne_Trust",
                N("start", "Fotoğraf için... sağ ol. Duru, kız kardeşim. Bir şey sormak istiyordun.", null,
                    Ch("Salı gecesi çamaşırhanede ne gördün?", "tuesday"),
                    Ch("Kaan nasıl biri?", "kaan"),
                    Ch("Yok bir şey.", "")),
                N("tuesday", "Kaan 23:30'da çıktı. Çıkmadan önce kurutucu 2'nin başında oyalandı. Ben katlamaya dönmüştüm, ne yaptığını görmedim.", "",
                    new[] { GiveClue(c.defneStatement) }),
                N("kaan", "İyi biridir. Fazla iyi. Dışarıda bir kızı var; her hafta mektup bekler. Burada kimseye her hafta mektup gelmez.", ""));
            DialogueData defneWary = Dialogue("DLG_Defne_Wary",
                N("start", "(Çarşafları kurutucudan çekiyor, sana bakmıyor.) Yeni misin? Burada yeni olanlar çok soru sorar.", null,
                    ChIf("Yemekhanede bunu buldum. Senin mi?", "photo", null, new[] { "F3_PHOTO_RETURNED" }, new[] { c.defnePhoto }, true,
                        RaiseEvent("TRUST+DEFNE"), SetFlag("F3_PHOTO_RETURNED")),
                    Ch("Salı gecesi burada mıydın?", "guarded"),
                    Ch("Kolay gelsin.", "")),
                N("photo", "(Fotoğrafı elinden alıyor, uzun süre bakıyor.) ...Duru. Bunu üç gündür arıyordum. Peki. Sor bakalım.", ""),
                N("guarded", "Seni tanımıyorum. Tanımadığım biriyle o geceyi konuşmam.", ""));
            c.defne.Add(Cond("Teslim ettikten sonra", defneAfter, required: new[] { F3HandedOver }));
            c.defne.Add(Cond("Kurtardıktan sonra", defneSpared, required: new[] { F3Spared }));
            c.defne.Add(Cond("Güven kırıldı", defneCold, required: new[] { DistrustFlag("DEFNE") }));
            c.defne.Add(Cond("Güveniyor", defneTrusting, required: new[] { TrustFlag("DEFNE") }));
            c.defne.Add(Cond("Temkinli", defneWary));

            // ---------------- Kaan ----------------
            DialogueData kaanSpared = Dialogue("DLG_Kaan_Spared",
                N("start", "Izgara çamaşırhanenin batı duvarında. Tünel alçak; eğilerek git. Bakım odasındaki kol asansörün kilidini açar. " +
                           "...Kızım bir gün sorarsa, babası kimseyi satmadı de. Yalan olsun.", ""));
            DialogueData kaanConfront = Dialogue("DLG_Kaan_Confront",
                N("start", "(Dolabın kapağını kapatıyor. Sesin tonundan anlıyor.) ...Mara'ya söyledin, değil mi?", null,
                    Ch("Anahtar kurutucudaydı, Kaan. Masa 3'te sen oturuyordun.", "admit")),
                N("admit", "Her ihbara bir mektup veriyorlar. Kızımdan. On iki mektup oldu. On ikinci mektupta \"ne zaman geleceksin\" diye soruyor.", "plead"),
                N("plead", "Beni yönetime verirsen sayımlar biter, asansörün açılır. Vermezsen... çamaşırhanenin arkasında bir tünel var. " +
                           "Bakım odasına çıkar. Kilidi oradan açabilirsin. Kimse bilmez.", null,
                    Ch("Seni yönetime teslim ediyorum.", "handover",
                        SetFlag(F3HandedOver), SetFlag(F3Decided), SetFlag(F3ElevatorOpen)),
                    Ch("Kimseye söylemeyeceğim. Tüneli göster.", "spare",
                        SetFlag(F3Spared), SetFlag(F3Decided), RaiseEvent("TRUST+KAAN"))),
                N("handover", "(Gözlerini kapatıyor.) Anlıyorum. ...Ben de senin yerinde olsam belki böyle yapardım.", ""),
                N("spare", "(Bir süre konuşamıyor.) Izgara batı duvarında. Tünel alçak, eğilerek git. Bakım odasındaki kol asansörün kilidini açar.", ""));
            DialogueData kaanFriendly = Dialogue("DLG_Kaan_Friendly",
                N("start", "Hoş geldin, komşu. Güney duvarındaki 41 numaralı ranza senin. Sayım başlarsa oraya koş. Burada kimse kimseye güvenmez ama ben denerim.", null,
                    Ch("Salı akşamı neredeydin?", "tuesday"),
                    Ch("Muhbir kim olabilir?", "who"),
                    Ch("Sonra görüşürüz.", "")),
                N("tuesday", "Yemekten sonra doğruca koğuşa döndüm. Çamaşırhaneye o gece hiç uğramadım. Neden sordun?", "",
                    new[] { GiveClue(c.kaanStatement) }),
                N("who", "Bilmem. Defne pek konuşmaz, Mara yeni geldi. Herkes birini suçluyor. Ben kimseyi suçlamam.", ""));
            c.kaan.Add(Cond("Kurtarıldıktan sonra", kaanSpared, required: new[] { F3Spared }));
            c.kaan.Add(Cond("Muhbir bulundu", kaanConfront, required: new[] { F3InformantKnown }));
            c.kaan.Add(Cond("Dostça (henüz bilinmiyor)", kaanFriendly));
        }

        private static void BuildFloor2Content(Content c)
        {
            c.f2Notice = Clue("F2_NOTICE", "Güvenlik Talimatı", 2,
                "GÜVENLİK NOKTASI — TALİMAT 4\n\"Rafları <b>Arşivci</b> bekler. Gözü yoktur, borusu her sesi toplar. Yakaladığının elindeki <b>son belgeyi</b> yerine koyar.\"\n" +
                "\"Müdürlük kapısındaki terminal üç aşamalıdır. <b>Hatalı giriş alarm verir</b> ve sırayı sıfırlar.\"");
            c.f2Sample = Clue("F2_SAMPLE", "Sorgu Tutanağı", 2,
                "SORGU TUTANAĞI — DENEK 41, İNİŞ 38\n\"Denekten el yazısı örneği istendi. Denek tek bir cümle yazdı: <b>'Bu sefer kendini hatırla.'</b>\"\n" +
                "Sorgulayanın notu: \"Kabul formundaki yazıyla aynı. <b>Direktörün dosyalarıyla da karşılaştırın.</b>\"");
            c.f2Docs = Clue("F2_DOCS", "Program Belgeleri", 2,
                "TORTU PROGRAMI — KURUCU DOSYA. Kenarlar el yazısı notlarla dolu; imza: <b>Dr. Ilgaz Eren</b>.\n" +
                "Sorgu tutanağındaki örneği yanına koyuyorsun: aynı eğik 'k', aynı kapanmayan 'a', satır sonunda aynı küçük çizgi.\n" +
                "<b>Notları yazan el ile örneği yazan el aynı. Senin elin.</b>\n" +
                "Son sayfada, aynı yazıyla: \"Program başarısız olursa haklıydım. Başarılı olursa beni de içine koyun.\"");
            c.f2Kayit42 = Clue("F2_KAYIT42", "Kayıt 42 Taslağı", 2,
                "MÜDÜRLÜK TASLAĞI — <b>KAYIT 42</b>\n\"Ölçüm başarılı sayılırsa denek son kez silinir; döngü onun yerine kendi sesiyle sürer.\"\n" +
                "\"Karşılığında bir denek serbest bırakılabilir. Öneri: <b>Denek 17</b>.\"\nKenarda, aynı el yazısıyla, sonradan çizilmiş: \"İzin verme.\"");
            c.allClues.AddRange(new[] { c.f2Notice, c.f2Sample, c.f2Docs, c.f2Kayit42 });

            c.floor2 = Floor("Floor_02_Archive", 2, "Arşiv ve Güvenlik", "Her şeyin yazıldığı yer.", F2Unlocked,
                new Color(0.1f, 0.03f, 0.03f), 0.02f, new Color(0.45f, 0.34f, 0.36f),
                ("Güvenlik noktasını geç, arşive gir.", F2InArchive,
                 "Güvenlik noktası holün güneyinde. Raflar arasında kör <b>Arşivci</b> geziyor: görmez ama her sesi duyar. " +
                 "<color=#E0A33A>[C]</color> ile eğil, cam kırıklarına basma, koşma."),
                ("Sorgu odasını ara.", F2ReadSample,
                 "Sorgu odası arşivin <b>batısında</b>. Masadaki tutanağı oku."),
                ("Müdür'ün ofisinin kapısını aç.", F2OfficeOpen,
                 "Ofis arşivin <b>doğusunda</b>; kapıdaki terminal üç parça ister: Kat 6'da <b>K1'in yerine</b> arşiv kapısını izleyen kameranın kodu, " +
                 "Kat 4'teki <b>acil durum kapatma sırası</b> ve Mara'nın verdiği <b>tarih</b> (GGAA). <color=#E0A33A>[Tab]</color> ile defterine bak."),
                ("Program belgelerini oku.", F2ReadDocs,
                 "Belgeler ofisteki masada."),
                ("Asansörün kilidini aç.", F2Unlocked,
                 "Kilit kolu ofisin arka duvarında."),
                ("Asansörle Temel'e in.", ArrivedF1,
                 "Asansör kapısının sağındaki panelden asansörü çağır, kabine gir ve aşağı in."));
            c.floor2.elevatorLockedMessage = "ASANSÖR KİLİTLİ — Müdürlük onayı gerekli.";
            EditorUtility.SetDirty(c.floor2);
        }

        private static void BuildFloor1Content(Content c)
        {
            c.f1Truth = Clue("F1_TRUTH", "Müdür'ün Sesi", 1,
                "Tesisi yöneten ses, Dr. Ilgaz Eren'in eski kayıtları. Programı o tasarladı, sonra kendini deneğe dönüştürdü: <b>Denek 41</b>.\n" +
                "Müdür sensin. Ya da senden geriye kalan.");
            c.allClues.Add(c.f1Truth);

            c.floor1 = Floor("Floor_01_Foundation", 1, "Temel", "Her şeyin başladığı yer.", "F1_NO_FURTHER",
                new Color(0.02f, 0.02f, 0.025f), 0.012f, new Color(0.2f, 0.2f, 0.22f),
                ("Kayıtları gözlem terminaline işle.", F1Records,
                 "Gözlem odası boşluğun <b>batısında</b>, ışıklı kabin. Yerdeki ince çizgiyi izle."),
                ("Sistemi boşalt: vanaları ayarla, kesicileri sırayla indir.", F1Shutdown,
                 "Ortadaki ışığın altında. <b>Vanalar</b> Kat 5'in sulama hatları: bugün Perşembe, yalnızca o günün hatları açık kalmalı. " +
                 "<b>Kesiciler</b> Kat 4'teki acil durum kapatma sırasıyla indirilir. Yanlış vana ya da yanlış sıra kesicileri geri attırır."),
                ("Sonuç odasında Müdür'le yüzleş.", F1Truth,
                 "Sonuç odası boşluğun <b>doğusunda</b>; kapısı sistem boşalınca açılır."),
                ("Son kararını ver.", F1Decided,
                 "Müdür'le konuş."),
                ("Merdivenlerden yüzeye çık.", EndingSurface,
                 "Merdiven boşluğu boşluğun en dibinde, <b>güneyde</b>: YÜZEY yazan kapı."));
            EditorUtility.SetDirty(c.floor1);

            // ---------------- the Director (your own recorded voice) ----------------
            DialogueNode[] Truth(string next) => new[]
            {
                N("start", "(Hoparlörden tanıdık bir ses. Fazla tanıdık.) Kırk birinci iniş. Ölçüm tamamlandı. Hoş geldin.", "voice"),
                N("voice", "Bu ses sana yabancı gelmiyor, değil mi? Çünkü bu ses senin. Ben Dr. Ilgaz Eren'in kayıtlarıyım. " +
                           "Tortu Programı'nı o tasarladı. Sonra kendini programın içine koydu.", null,
                    Ch("Neden?", "why"), Ch("Yalan söylüyorsun.", "lie")),
                N("lie", "Arşivdeki el yazısını gördün. Kendi elini tanımamak, bu programın en başarılı sonucu.", "why"),
                N("why", "Soru şuydu: bir insanın hafızası silinirse aynı insan olarak geri döner mi? Kırk kez döndün. " +
                         "Kırk kez aynı kapıları açtın, aynı insanları kurtarmaya çalıştın. Cevap belli: dönüyorsun.", "director"),
                N("director", "Müdür sensin. Ya da senden geriye kalan. Bu tesisi kendini cezalandırmak için kurdun ve her seferinde nedenini unuttun.", next,
                    new[] { GiveClue(c.f1Truth), SetFlag(F1Truth) }),
            };
            const string trapLine = "Bu teklifi daha önce de gördüm. Kendime iki kez 'izin verme' yazdım.";
            DialogueNode Decide(string id, string line, bool offer) => offer
                ? N(id, line, null,
                    Ch("Teklifi kabul et. (Kayıt 42)", "accept", SetFlag(Ending42), SetFlag(F1Decided)),
                    Ch("Hayır. Döngüyü kırıyorum. İkimiz birden çıkacağız.", "surface", SetFlag(F1SurfaceOpen), SetFlag(F1Decided)),
                    ChIf(trapLine, "trap", new[] { D_Offer }, null, null, true),
                    Ch("Biraz düşüneyim.", ""))
                : N(id, line, null,
                    Ch("Döngüyü kırıyorum. Yukarı çıkacağım.", "surface", SetFlag(F1SurfaceOpen), SetFlag(F1Decided)),
                    Ch("Biraz düşüneyim.", ""));
            DialogueNode trap = N("trap", "(Hoparlörde bir kesik, sonra aynı kelimeler başka bir tonla.) ...Bunu fark eden ilk iniş bu. O hâlde ne yapacağını da biliyorsun.", null,
                Ch("Döngüyü kırıyorum. İkimiz birden çıkacağız.", "surface", SetFlag(F1SurfaceOpen), SetFlag(F1Decided)),
                Ch("Yine de kabul ediyorum. (Kayıt 42)", "accept", SetFlag(Ending42), SetFlag(F1Decided)));
            DialogueNode surface = N("surface", "(Uzun bir sessizlik.) ...Kırk kez sordum, ilk kez cevap verdin. Merdiven güneyde, YÜZEY yazan kapının ardında. Git.", "");
            DialogueNode accept = N("accept", "Akıllıca. Işıklar birazdan beyaza döner. Mara'ya söyleyeceğin bir şey varsa... hayır. Hatırlamayacaksın.", "");

            const string plainLine = "Sistem boşaldı. Döngü artık yalnızca bir kararla dönüyor. Merdiven yukarı çıkar ve kimse seni durdurmayacak. Durduracak kimse kalmadı.";
            const string offerTail = " Bir teklifim var: <b>Kayıt 42</b>. Sen son kez silinirsin, döngü benim sesimle sürer. Karşılığında Denek 17, <b>Mara</b>, yüzeye çıkar. Ölçüm biter, o özgür kalır.";

            var plainNodes = new List<DialogueNode>(Truth("decide")) { Decide("decide", plainLine, false), surface };
            var pillNodes = new List<DialogueNode>(Truth("decide"))
            {
                Decide("decide", "Bahçıvan'ın hapını aldın. Unutmanın ne kadar kolay olduğunu biliyorsun." + offerTail, true), trap, surface, accept
            };
            var handedNodes = new List<DialogueNode>(Truth("decide"))
            {
                Decide("decide", "Kaan'ı yönetime verdin. Bir canı bir kapıyla takas etmeyi biliyorsun." + offerTail, true), trap, surface, accept
            };
            DialogueData plain = Dialogue("DLG_Director_Truth", plainNodes.ToArray());
            DialogueData pill = Dialogue("DLG_Director_Offer_Pill", pillNodes.ToArray());
            DialogueData handed = Dialogue("DLG_Director_Offer_Handed", handedNodes.ToArray());

            DialogueData again = Dialogue("DLG_Director_Undecided",
                N("start", "Hâlâ buradasın. Karar bekliyor.", null,
                    Ch("Döngüyü kırıyorum. Yukarı çıkacağım.", "surface", SetFlag(F1SurfaceOpen), SetFlag(F1Decided)),
                    ChIf("Teklifi kabul et. (Kayıt 42)", "accept", new[] { F5TookPill }, null, null, true, SetFlag(Ending42), SetFlag(F1Decided)),
                    ChIf("Teklifi kabul et. (Kayıt 42)", "accept", new[] { F3HandedOver }, new[] { F5TookPill }, null, true, SetFlag(Ending42), SetFlag(F1Decided)),
                    ChIf(trapLine, "trap", new[] { D_Offer, F5TookPill }, null, null, true),
                    ChIf(trapLine, "trap", new[] { D_Offer, F3HandedOver }, new[] { F5TookPill }, null, true),
                    Ch("Biraz daha.", "")),
                trap,
                N("surface", "Merdiven güneyde, YÜZEY yazan kapının ardında. Git.", ""),
                N("accept", "Işıklar birazdan beyaza döner.", ""));
            DialogueData after = Dialogue("DLG_Director_After",
                N("start", "Merdiven güneyde, YÜZEY yazan kapının ardında. Kırk bir iniş, tek bir çıkış. Git.", ""));
            DialogueData before = Dialogue("DLG_Director_Before",
                N("start", "(Hoparlör cızırdıyor.) ...Sistem hâlâ çalışıyor. Önce onu sustur. Sonra konuşuruz.", ""));

            c.director.Add(Cond("Karar verildi", after, required: new[] { F1Decided }));
            c.director.Add(Cond("Gerçek söylendi, karar bekliyor", again, required: new[] { F1Truth }));
            c.director.Add(Cond("Teklif (hap)", pill, required: new[] { F1Shutdown, F5TookPill }));
            c.director.Add(Cond("Teklif (teslim)", handed, required: new[] { F1Shutdown, F3HandedOver }));
            c.director.Add(Cond("Gerçek", plain, required: new[] { F1Shutdown }));
            c.director.Add(Cond("Sistem çalışırken", before));
        }

        private static string TrustFlag(string id) => "F3_TRUST_" + id;
        private static string DistrustFlag(string id) => "F3_DISTRUST_" + id;

        /// <summary>A choice with any mix of required/forbidden flags and required clues.</summary>
        private static DialogueChoice ChIf(string text, string next, string[] required, string[] forbidden, ClueData[] clues, bool hide,
                                           params DialogueAction[] actions) =>
            new DialogueChoice
            {
                text = text, nextNodeId = next, hideIfUnavailable = hide, actions = new List<DialogueAction>(actions),
                condition = new DialogueCondition
                {
                    requiredFlags = new List<string>(required ?? new string[0]),
                    forbiddenFlags = new List<string>(forbidden ?? new string[0]),
                    requiredClues = new List<ClueData>(clues ?? new ClueData[0])
                }
            };

        // ================= helpers =================

        private static T LoadOrCreate<T>(string folder, string name) where T : ScriptableObject
        {
            string dir = $"{DataRoot}/{folder}";
            string path = $"{dir}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(DataRoot, folder);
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

        /// <summary>A choice that disappears once <paramref name="flag"/> is set (e.g. the pill can only be taken once).</summary>
        private static DialogueChoice ChFlagNot(string text, string next, string flag, DialogueAction[] actions) =>
            new DialogueChoice
            {
                text = text, nextNodeId = next, hideIfUnavailable = true, actions = new List<DialogueAction>(actions),
                condition = new DialogueCondition { forbiddenFlags = new List<string> { flag } }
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
