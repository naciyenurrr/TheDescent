using System.Collections.Generic;
using TheDescent.Core;
using TheDescent.Inventory;
using UnityEditor;

namespace TheDescent.EditorTools
{
    /// <summary>
    /// The optional layer of the story: hidden records in locked safes, conclusions the player draws by linking two clues,
    /// and hints in three steps. Nothing here is required to reach an ending.
    /// </summary>
    public static partial class ContentFactory
    {
        /// <summary>A safe: the riddle names facts the player has met, never the number itself.</summary>
        public class Secret { public string riddle, code; public ClueData clue; }

        public const string D_Offer = "DEDUCED_OFFER";

        private static void BuildMysteries(Content c)
        {
            c.adaFile = Clue("F7_ADA_FILE", "Ada'nın Çekmecesi", 7,
                "Klasörlerin arasında boş bir kapak: <b>39 — ADA</b>. İsim iki kez çizilmiş.\n" +
                "İçinde tek satır: \"Denek kayıt masasında ismini söyledi. Numarası geri alındı.\"");
            c.allClues.Add(c.adaFile);

            // ---------------- seven hidden records, one per floor ----------------
            void Hide(int floor, string code, string riddle, string title, string text)
            {
                ClueData clue = Clue("SECRET_" + floor, title, floor, text);
                clue.secret = true;
                EditorUtility.SetDirty(clue);
                c.secrets[floor] = new Secret { code = code, riddle = riddle, clue = clue };
                c.allClues.Add(clue);
            }
            Hide(7, "4140", "KADRAN: <b>\"Önce kim olduğun, sonra kaç kez uyandığın.\"</b>  (2 + 2 hane)", "Gizli Kayıt — İniş 1",
                "Senin el yazın, daha genç ve daha düzgün:\n\"Kapıyı kimse üstüme kilitlemedi. İçeri kendim girdim. Bir hafta diye yazdım forma.\"");
            Hide(6, "814", "KADRAN: <b>\"Artık görmeyen gözün kodu. Bantlar gibi: sondan başa.\"</b>  (3 hane)", "Gizli Kayıt — İniş 12",
                "Kesilmiş bir bant ve bir not, imza: Teknisyen 29.\n\"Müdür diye çalınan ses tek bir kayıt değil. Kelimeler ayrı ayrı günlerden kesilip yan yana konmuş. " +
                "Cümleleri kim kuruyor, bilmiyorum.\"");
            Hide(5, "4075", "KADRAN: <b>\"Kaç kez budandı · ilacın numarası · pompanın istediği basınç.\"</b>  (2 + 1 + 1 hane)", "Gizli Kayıt — İniş 19",
                "Bir hasta fişinin arkası, Selin'in yazısı:\n\"İlk denek 41 değildi. İlk denek bir kız çocuğuydu: <b>Duru</b>. Direktör ondan sonra bir daha başkasının dozunu yazmadı. Önce kendininkini yazdı.\"");
            Hide(4, "6331", "KADRAN: <b>\"Asansörün istediği yük · jeneratörlerin sayısı · kapatırken ilk iki şalter.\"</b>  (1 + 1 + 2 hane)", "Gizli Kayıt — İniş 26",
                "Yağlı bir hesap kâğıdı:\n\"Üretilen: 6 birim. Asansörün yediği: 6 birim. Bu makine dışarıya hiçbir şey vermiyor. " +
                "Kırk yıl çalışsa yalnızca bir sonraki inişi besler.\"");
            Hide(3, "173", "KADRAN: <b>\"Çarşamba gelenin numarası · boş duran kanca.\"</b>  (2 + 1 hane)", "Gizli Kayıt — İniş 33",
                "Mara'nın yazısı:\n\"Otuz üçüncüde beni yukarı çıkardın. Kapı açıktı, gökyüzünü gördüm. Sonra senin geri indiğini duydum ve arkandan ben de indim. " +
                "Beni burada tutan kapı değil.\"");
            Hide(2, "3842", "KADRAN: <b>\"El yazısının alındığı iniş · izin verilmeyecek kayıt.\"</b>  (2 + 2 hane)", "Gizli Kayıt — İniş 38",
                "Sorgu tutanağının yırtılmış son sayfası:\n\"Soru: Adınız? Denek hiç duraksamadan cevap verdi. Sorgulayan tutanağı durdurdu: " +
                "<b>Silme işe yaramıyor. Biliyor ve susuyor.</b>\"");
            Hide(1, "4117", "KADRAN: <b>\"Kaçıncı inişin · söz verdiğin kişinin numarası.\"</b>  (2 + 2 hane)", "Gizli Kayıt — İniş 40",
                "Hücre 42'nin kasasında, kendine yazdığın bir not:\n\"Mara'yı serbest bırakacaklarını söyleyecekler. Hücrenin listesine bak: 42 numaralı yatağa <b>17</b> yazılmış. " +
                "Onu çıkarmıyorlar. Yerini değiştiriyorlar.\"");

            // ---------------- conclusions from two clues ----------------
            void Deduce(string flag, int floor, string title, string text, ClueData a, ClueData b)
            {
                var d = LoadOrCreate<DeductionData>("Deductions", "Deduction_" + flag);
                d.flag = flag; d.floor = floor; d.title = title; d.conclusion = text; d.first = a; d.second = b;
                EditorUtility.SetDirty(d);
                c.deductions.Add(d);
            }
            Deduce("DEDUCED_COUNTER", 7, "41 bir isim değil, sayaç", "Formda 41 yazıyor, duvarda 40 çentik var. Bu yatakta kırk kez uyandım. Bu, kırk birincisi.", c.intakeForm, c.scratches);
            Deduce("DEDUCED_CAMERA", 6, "Teo'nun listesi eski", "Teo K1 diyor, defter K1'in üç haftadır kör olduğunu. Kapıyı artık onun yerine <b>K2</b> izliyor.", c.teoList, c.maintenanceLog);
            Deduce("DEDUCED_THURSDAY", 5, "Günün hatları", "Çarpısız ilk gün Perşembe. Pompa yalnızca o gün sulanan hatlarla 5 bara çıkar: etiketlerinde Perşembe yazanlar açık, kalanı kapalı.", c.labCalendar, c.pumpPlate);
            Deduce("DEDUCED_DOSE", 5, "Gönüllü değildim", "Defterde 40 tik, dosyada 40 seans. \"Gönüllü alım düştü\" notundan sonra bile sayı aksamamış: hapı bana yemekle verdiler.", c.doseLedger, c.patientFile);
            Deduce("DEDUCED_CYCLE", 4, "Yük benim", "Şemada kabin inerken G3 döner, defterde her üretimin yanında Hücre 41 var. Ben indikçe makine çalışıyor, makine çalıştıkça ben uyanıyorum.", c.cycleDiagram, c.energyLedger);
            Deduce("DEDUCED_KAAN", 3, "Kaan yalan söylüyor", "\"Çamaşırhaneye hiç uğramadım\" dedi. Vardiya defteri 22:00 – 23:30 arası orada olduğunu yazıyor.", c.kaanStatement, c.laundryLog);
            Deduce("DEDUCED_KEY", 3, "Anahtarı kim alabilirdi", "Anahtar Kanca 3'ün. Panoya yalnızca Masa 3 uzanıyor. Ece revirde olduğuna göre o masada tek kişi vardı.", c.seating, c.hookKey);
            Deduce("DEDUCED_HAND", 2, "Aynı el", "Sorgudaki cümle ile kabul formunun kenarındaki cümle aynı. Notu bana biri bırakmadı. Kendime ben yazdım.", c.f2Sample, c.intakeForm);
            Deduce(D_Offer, 2, "Teklif bir tuzak", "39. inişin bandında \"Kayıt 42'ye izin verme\" diyorum. Taslağın kenarında aynı cümle, aynı el. Önceki ben bu teklifi görmüş ve pişman olmuş.", c.tape39, c.f2Kayit42);

            // ---------------- hints: a nudge first, the solution last ----------------
            Hints(c.floor7,
                ("Uyandığın yerde sana bırakılmış bir şey var.", "Masadaki kâğıt: numaran <b>41</b>. Bunu aklında tut."),
                ("Bu kuralları senden önce öğrenmiş biri var.", "Ortak alandaki 17 ile konuş. Öğreneceğin: Memur'a isim değil <b>numara</b> söylenir."),
                ("O senin kim olduğunu değil, ne yazdığını bilmek istiyor.", "Memur'a \"<b>Ben Denek 41'im</b>\" de."),
                ("Kayıtlı olanı asansör taşır.", "Kapının sağındaki paneli kullan, kabine gir, içerideki panele bas."));
            Hints(c.floor6,
                ("Kameraları iyi bilen biri, kameraların görmediği yerde yaşar.", "Kontrol odasından kuzeydeki koridora çık ve batıya, asansör kuyusunun arkasına yürü. Mum ışığının yanındaki Teo ile konuş."),
                ("Bir liste ne zaman yazıldıysa o günü anlatır. Kapıyı bugün kim izliyor? Göz sağırdır ama bir ışık onu oyalar.",
                 "K1 bozuk, yerine <b>K2</b> bakıyor. Terminale K2, K3 ve K4'ün kodlarını gir: <b>952</b>, <b>207</b>, <b>663</b>. Kontrol odasındaki <b>işaret lambası</b> Göz'ü uzak köşeye baktırır."),
                ("Artık kimse o kapıya bakmıyor.", "Asansörden çıkınca sağdaki (batı) kapıdan arşive gir, masadaki ekranı izle."),
                ("Kameralar dünü gösteriyor.", "Asansörü panelden çağır ve in."));
            Hints(c.floor5,
                ("Bu kadar yeşilin bir bakanı olmalı.", "Seranın ortasındaki masanın yanında duran Dr. Selin Aras ile konuş."),
                ("Her hattın bir rengi, her bitkinin bir günü var. Bugün günlerden ne?", "Bugün Perşembe. <b>A, C ve D</b> açık, <b>B</b> kapalı olmalı: 2 + 2 + 1 = 5 bar. Sonra pompa kolunu çek. Toprakta eğil: Sarmaşık adımları hisseder."),
                ("Basınç bir kapıyı daha tutuyordu.", "Batıdaki muayene koridorunun sonundaki odada, masadaki kırmızı dosyayı oku."),
                ("Yalanı söyleyene kendi yazısını göster.", "Laboratuvar masasındaki <b>doz defterini</b> de oku, sonra Selin'e iki belgeyi birden göster."),
                ("Bahçe seni bırakıyor.", "Asansörü panelden çağır ve in."));
            Hints(c.floor4,
                ("Uğultunun içinde insan sesi var.", "Doğudaki kapıdan şalter odasına gir, Usta Bekir ile konuş."),
                ("Her anahtar bir pay yer. Payların toplamı makinelerin verdiğini geçmesin.", "Kapasite 4 birim. <b>Kapı</b> (1) ve <b>Havalandırma</b> (1) açık olsun; ışıklar (1) açık kalabilir."),
                ("Üçüncü makine, ötekiler susmadan sesini uyduramaz. Yerdeki sarı çizgi nereye gidiyor?",
                 "Ana şalteri indir (zemindeki akım da kesilir), servis kapısından çık, batıdaki kazan dairesine git ve sarı çizginin ucundaki <b>krank kolunu</b> 30 saniye dolmadan çevir."),
                ("Asansör her şeyi ister. Gerçekten her şeyi.", "Panoda Işıklar, Kapı ve Havalandırma'yı kapat, Asansör'ü aç: 6 / 6."),
                ("Motorda güç var.", "Asansörü panelden çağır ve in."));
            Hints(c.floor3,
                ("Yukarıdan tanıdığın biri burada.", "Yemekhanenin ortasında duran Mara ile konuş."),
                ("Kim neredeydi, kim nereye uzanabilirdi, kim hiç burada değildi? Yalan söyleyen, defterin yazdığını bilmiyor.",
                 "Yusuf ve Ece revirdeydi, Mara Çarşamba geldi. Masa 3'te oturan ve 23:30'a kadar çamaşırhanede olan tek kişi <b>Kaan</b>. Anahtar <b>Kurutucu 2</b>'nin filtresinde. Hepsini bulunca Mara'ya <b>Kaan</b> de."),
                ("Bir insanı ele veren de insandır. Ne yapacağın sana kalmış.", "Koğuşta Kaan'la konuş: onu korursan tünel açılır, yönetime verirsen kapı açılır. Karar sonda karşına çıkar."),
                ("Duvarların arkasında bir yol daha var.", "Çamaşırhanedeki ızgaradan eğilerek gir, tüneli sonuna kadar izle, bakım odasındaki kolu çek."),
                ("Bir söz yarım kaldı.", "Yemekhaneye dönüp Mara ile konuş; söylediği tarihi unutma."),
                ("Sayım bitti.", "Asansörü panelden çağır ve in."));
            Hints(c.floor2,
                ("Burada bakan yok, dinleyen var.", "Güvenlik noktasından güneye geç. Eğilerek yürü, cam kırıklarına basma. Kuzeybatı köşesindeki radyo Arşivci'yi oraya çeker."),
                ("Bir yerde sana bir cümle yazdırdılar.", "Arşivin batı duvarındaki kapıdan sorgu odasına gir, masadaki tutanağı oku."),
                ("Kapı üç kattan üç şey soruyor. Üçünü de gördün.", "Sırayla <b>952</b>, <b>3142</b>, <b>1403</b>."),
                ("Masa sıcak, sanki biri az önce kalkmış.", "Müdürün masasındaki belgeleri oku."),
                ("Kapıyı açan, asansörü de açar.", "Ofisin doğu duvarındaki kolu çek."),
                ("Geriye tek bir kat kaldı.", "Asansörü panelden çağır ve in."));
            Hints(c.floor1,
                ("Yukarıda gördüğün her şey burada bir satır.", "Batıdaki ışıklı kabindeki terminalde kayıtları işle. Eksik satır varsa ekranda hangi kattan olduğu yazar."),
                ("Bahçenin suyu ve makinenin sırası: ikisini de biliyorsun. Karanlıktakine sırtını dönme.", "Vanalar: <b>A, C, D</b> açık, <b>B</b> kapalı. Kesiciler: <b>3 – 1 – 4 – 2</b>."),
                ("Bir kapı daha açıldı.", "Doğudaki kabine gir ve konsoldaki sesle konuş."),
                ("Kendi yazını hatırla.", "Müdür'le konuş. Döngüyü kırarsan yüzeye çıkarsın; Kayıt 42'yi kabul edersen döngü sürer."),
                ("Yukarısı açık.", "Güneydeki YÜZEY kapısından geç ve merdiveni sonuna kadar çık."));
        }

        /// <summary>First and last hint level for each objective of a floor, in order.</summary>
        private static void Hints(FloorData floor, params (string soft, string solution)[] steps)
        {
            if (steps.Length != floor.objectives.Count) UnityEngine.Debug.LogError($"{floor.name}: {floor.objectives.Count} objectives, {steps.Length} hint pairs");
            for (int i = 0; i < steps.Length && i < floor.objectives.Count; i++)
            {
                floor.objectives[i].softHint = steps[i].soft;
                floor.objectives[i].solution = steps[i].solution;
            }
            EditorUtility.SetDirty(floor);
        }
    }
}
