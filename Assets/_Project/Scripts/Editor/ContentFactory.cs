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
            public FloorData floor7, floor6, floor5, floor4, floor3;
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

            BuildFloor5Content(c);
            BuildFloor4Content(c);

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
                 "Vanalar ve pompa seranın <b>güneydoğu</b> köşesinde. Her saksının <b>etiketinde</b> hattı ve sulama günleri yazar. " +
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
                N("room", "Eski kayıtlar. Kilidi sulama hattına bağlı; o boruları kimse doğru açamıyor zaten. Bitkilerime dokunma, olur mu?", ""),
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
        //  Usta Bekir (maintenance man), the guardian Kazancı (hears only when the machines stop),
        //  the power-distribution puzzle, and the reveal: the elevator is powered by the cycle itself.
        // =====================================================================================
        private static void BuildFloor4Content(Content c)
        {
            // ---------------- clues ----------------
            c.loadChart = Clue("F4_LOAD_CHART", "Yük Çizelgesi", 4,
                "Şalter panosunun kapağındaki çizelge:\n" +
                "<b>G1</b> 2 birim · <b>G2</b> 2 birim · <b>G3</b> 2 birim (kazan dairesi)\n" +
                "Işıklar 1 · Kazan dairesi kapısı 1 · Havalandırma 1 · Asansör motoru <b>6</b>\n" +
                "\"Kapasiteyi aşan yük sigortayı attırır.\"");
            c.bekirLog = Clue("F4_BEKIR_LOG", "Bekir'in Vardiya Defteri", 4,
                "Yağ lekeli bir defter:\n\"G3 yine düştü. Senkron yalnızca <b>boş hatta</b> tutuyor: ana şalteri indir, " +
                "şalter <b>30 saniye</b> sonra kendini kurar.\"\n\"Kazancı uğultuda sağır. Makineler susunca başını çeviriyor. <b>Koşma.</b>\"");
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
                 "<b>ana şalteri</b> indir, sonra 30 saniye içinde kazan dairesine yürü ve G3'ün kolunu çevir. " +
                 "Şalterin sesi Kazancı'yı odaya çeker: <b>servis kapısından</b> çık. Makineler susunca her adımı duyar, <b>koşma</b>."),
                ("Asansöre güç ver.", F4LiftPowered,
                 "Asansör motoru 6 birim ister; üç jeneratörün toplamı da 6. Panoda diğer her şeyi kapat, sonra <b>Asansör</b>ü aç. " +
                 "Işıklar sönecek; Kazancı'nın lambasından uzak dur."),
                ("Asansörle aşağı in.", ArrivedF3,
                 "Asansör kapısının sağındaki panelden asansörü çağır, kabine gir ve aşağı in."));
            c.floor4.elevatorLockedMessage = "ASANSÖR KİLİTLİ — Motorda güç yok.";
            EditorUtility.SetDirty(c.floor4);

            c.floor3 = Floor("Floor_03_Ward", 3, "Koğuş", "Burada insanlar yaşıyor. Hâlâ.", "F3_UNLOCKED",
                new Color(0.1f, 0.08f, 0.05f), 0.02f, new Color(0.45f, 0.38f, 0.3f),
                ("Kat 3'ü keşfet.", "F3_EXPLORED", "Bu kat henüz yapım aşamasında."));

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
                           "Bu, ışıkları da kapatmak demek. Karanlıkta Kazancı'nın lambasından uzak dur.", null,
                    askTruth, Ch("Tamam.", "")),
                truth));

            DialogueData hints = Dialogue("DLG_Bekir_Hints", Nodes(
                N("start", "Yine mi sen? Söyle, uğultu yüzünden bağırman gerekmez.", null,
                    Ch("Panoda ne yapmalıyım?", "panel"),
                    Ch("G3'ü nasıl çalıştırırım?", "g3"),
                    askTruth,
                    Ch("Hiç.", "bye")),
                N("panel", "Kapı bir birim, havalandırma bir birim. Işıklar da açıksa üç eder, iki jeneratör dört verir: sığarsın. " +
                           "Altı birimlik asansörü şimdi zorlarsan sigorta atar, her şey susar ve Kazancı sesin geldiği yere gelir.", ""),
                N("g3", "Ana şalteri indir, hat boşalsın. Otuz saniyen olur. Şalterin gürültüsü Kazancı'yı buraya getirir; " +
                        "o ön kapıdan girerken sen arkadaki <b>servis kapısından</b> çık. Kazan dairesine <b>yürü</b>, kolu çevir. " +
                        "Koşarsan duyar, eğilirsen yetişemezsin.", ""),
                N("bye", "Uğultuyu dinle. Sustuğu an sen de sus.", ""),
                truth));

            DialogueData first = Dialogue("DLG_Bekir_First",
                N("start", "(Bir jeneratörün kapağına yarı gömülmüş, elinde bir İngiliz anahtarı.) Kapıyı aralık bırakma, uğultu kaçmasın. " +
                           "...Yeni misin? Burada herkes yeni. Ben Bekir. Eskiden Usta Bekir derlerdi, diyecek kimse kalmadı.", null,
                    Ch("Asansör neden inmiyor?", "lift", SetFlag(F4MetBekir)),
                    Ch("Salonda dolaşan o şey ne?", "kazanci", SetFlag(F4MetBekir))),
                N("lift", "Asansörün motoru altı birim çeker. Bu iki jeneratör ancak dört verir. Üçüncüsü, G3, kazan dairesinde sustu. Senkronu kaçtı.", "plan"),
                N("kazanci", "Kazancı. Bu katın bekçisi. Gözü var ama asıl kulağı keskin. Makineler dönerken uğultudan bir şey duymaz. " +
                             "Sustuklarında nefesini bile duyar.", "plan"),
                N("plan", "Kazan dairesinin kapısı elektrikli. İçerisi buhar dolu, çünkü havalandırma kapalı. Panodan ikisine güç ver. " +
                          "Sonra G3: dolu hatta senkron olmaz. Ana şalteri indirirsen her şey susar. Otuz saniyen olur.", null,
                    Ch("Otuz saniye mi?", "thirty"),
                    Ch("Anladım.", "end")),
                N("thirty", "Ana şalter kendini yeniden kurar; eski bir emniyet. Şalterden kazana yürüyerek yetişirsin. " +
                            "Şalterin sesi onu buraya çeker, sen servis kapısından çık. Koşarsan duyar. Eğilirsen geç kalırsın. Yürü.", "end"),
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
