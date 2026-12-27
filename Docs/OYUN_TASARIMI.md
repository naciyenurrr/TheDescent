# THE DESCENT — Oyun Tasarımı (yedi kat)

## Merkezî gizem
**Tesis:** Halk arasında *Kuyu* diye bilinir. Resmî adı **Tortu Programı**: yeraltında, yedi kat
derinliğinde bir "yeniden yapılandırma" kurumu.

**Gerçek:** Tortu Programı tek bir soruyu sınıyor: *Bir insanın hafızası silinirse, aynı insan
olarak geri döner mi?* Her mahkûm Kat 7'de belleksiz uyanır, aşağı iner ve Kat 1'de "sonuç"
ölçülür. Sonra silinip yeniden yukarı gönderilir.

**Oyuncu:** Denek 41. Bu inişi 40 kez yaptı (Kat 7'deki 40 çentik). Kat 1'de açılan son gerçek:
programı tasarlayan **Dr. Ilgaz Eren**'in kendisi. Programın başarısızlığını kanıtlamak (ya da
kendini cezalandırmak) için kendini deneğe dönüştürdü. Tesisi yöneten ses, **Müdür**, kendi
eski kayıtları.

Bilgi parça parça verilir. Her kat yalnızca bir parçayı açar:

| Kat | Açığa çıkan |
|---|---|
| 7 | Bu ilk kez değil (YENİDEN KAYIT, 40 çentik). |
| 6 | Kameralar seni yıllardır izliyor. Eski görüntülerde de sen varsın. |
| 5 | Hafızalar "budanıyor". Program bir ilaçla yürüyor. |
| 4 | Asansör, mahkûmların döngüsüyle besleniyor: biri inince biri yukarıda uyanıyor. |
| 3 | Mara 17. denekti ve seni tanıyor. İçeride bir muhbir var. |
| 2 | Program belgelerindeki el yazısı senin. |
| 1 | Müdür sensin. Son karar. |

## Ortak mekanikler (eklenecek)
- **Eğilme (C/Ctrl):** daha az ses çıkarır, gardiyanların duyma mesafesini kısaltır.
- **Ses yayılımı:** koşmak, zıplamak ve kapı çarpması gardiyanlara "şüpheli ses" olayı gönderir.
- **Gardiyan yapay zekâsı:** Bekle → Devriye → Araştır → Ara → Kovala → Yakala → Devriyeye dön.
  Görüş konisi, raycast ile görüş hattı ve duyma.
  Uzaktaki gardiyanlar düşük sıklıkta güncellenir (mesafeye göre 0,1 / 0,25 / 0,5 sn).
- **Yakalanma:** oyun bitmez, kontrol noktasına dönülür (son asansör inişi ya da kat içi kontrol noktası).
- **Kayıt sistemi:** her asansör inişinde ve kat içi kontrol noktalarında otomatik kayıt.

## Katlar

### Kat 7 — Kayıt Katı *(mevcut, cilalanacak)*
- **Tema:** soğuk beton, kâğıt işleri, numaralar.
- **Alanlar:** hücre bloğu, kayıt salonu, ortak alan, mühürlü kapı.
- **NPC:** Mara (Denek 17).
- **Bekçi:** Kayıt Memuru, kimlik sorusu soruyor.
- **Bulmaca:** kimliğini kanıtla. Doğru cevap ancak form bulunursa seçilebiliyor.
- **Eklenecek:** arşiv dolabında ikinci ipucu (eski kayıt kartı, "41 — 39. kayıt") ve ses kaydı.

### Kat 6 — Gözetim Katı
- **Tema:** ortada bir gözetleme kulesi, tavanda kamera rayı, monitör duvarları, kamera direkleri.
- **Alanlar:** kule avlusu, kamera kontrol odası, kayıt arşivi, bakım koridoru.
- **NPC:** **Teo** (Denek 29). Kameraları ezbere bilen, paranoyak bir eski teknisyen.
  Bilgisi doğru ama bir yeri kasıtlı olarak yanlış: kör noktalardan birini yanlış söylüyor.
- **Düşman:** **Göz**. Tavandaki rayda gezen kamera robotu. Sağır, yalnız ışık konisinin içini görür.
  Oyuncu ışığı okuyarak ve duvarların arkasına geçerek ilerler.
- **Bulmaca:** kamera döngüsü.
  1. Kontrol odasındaki terminale 3 kamera kodu girilerek kameralar tekrar moduna alınır.
  2. Kodlar ortamdaki kamera direklerinde yazılı.
  3. Terminal yanlış kod girilince alarm çalar, avlu kapısı iner ve Göz uyanır.
- **Açığa çıkan:** arşivde oyuncunun önceki inişlerine ait görüntüler.
- **Asansör koşulu:** kamera döngüsü kurulmuş olmalı.

### Kat 5 — Bahçe (Revir ve Sera)
- **Tema:** nemli yeşil ışık, büyüme lambaları, cam odalar, tıbbi kayıtlar.
- **Alanlar:** sera, ilaç laboratuvarı, muayene odaları, mühürlü kayıt odası.
- **NPC:** **Bahçıvan** (Dr. Selin Aras). Kibar, şefkatli ve tehlikeli. Oyuncuya "acıyı dindiren"
  bir hap teklif ediyor. Hapı almak alternatif sonun koşullarından biri.
- **Düşman:** **Sarmaşık**. Bütün seranın altında kök salmış bir bitki. Toprağa basanı hisseder, taş yol güvenlidir.
- **Bahçıvan:** onu geçmenin yolu kavga değil, ikna: topladığın kayıtlarla yalanını yüzüne vurmak.
- **Bulmaca:** sulama basıncı. Dört vana ve bir basınç göstergesi var.
  Doğru vana kombinasyonu, seradaki bitki etiketlerinde yazan "sulama çizelgesi"nden çıkarılıyor.
  Yanlış kombinasyon boruyu patlatıp o alanı buharla kapatıyor (geçici).
- **Açığa çıkan:** "Budama protokolü" belgesi.

### Kat 4 — Makine Katı
- **Tema:** turuncu sodyum lambalar, dev jeneratörler, buhar, sürekli uğultu.
- **Alanlar:** jeneratör salonu, şalter odası, kazan dairesi, servis tünelleri.
- **NPC:** **Usta Bekir**. Yıllardır buraya hapsolmuş bakımcı, tesisin "kalbini" tanıyor.
- **Düşman:** **Akım**. Jeneratörler metal zemine kaçak yapıyor; elektrik ritimle yürüyor.
  Ana şalter inince zemin 30 saniye ölü: bulmaca aynı zamanda düşmanı durduruyor.
- **Bulmaca:** güç dağıtımı. Üç jeneratör ve dört tüketici var: ışıklar, kapı, havalandırma, asansör.
  Toplam kapasite sınırlı. Şalter panosunda güç atanıyor. Asansöre güç vermek için ışıkları
  kapatmak, yani akımlı zemini karanlıkta geçmek gerekiyor.
  Çok aşamalı ve zamanlamalı bir bulmaca.
- **Açığa çıkan:** asansörün enerjisi "döngü"den geliyor.

### Kat 3 — Koğuş
- **Tema:** kalabalık, sıcak sarı ışık, eşyalarla dolu yaşam alanları. En "insani" kat.
- **Alanlar:** koğuş, yemekhane, çamaşırhane, gizli tünel.
- **NPC'ler:** **Mara** (yukarıdan inmiş olarak), **Defne** ve **Kaan**. Her birinin güven puanı var.
- **Düşman:** **Muhbir**. Koğuştaki biri tesis adına çalışıyor. Seni eşya karıştırırken görürse ihbar eder ve sayım başlar.
- **Bulmaca:** çıkarım. Üç mahkûmun ifadelerinden ve fiziksel ipuçlarından muhbir bulunuyor
  (çamaşırhane kayıtları, yemekhane oturma düzeni, kayıp anahtar). Mantık bulmacası, tahmin gerektirmiyor.
- **Karar:** muhbiri gardiyanlara mı teslim edeceksin, yoksa onu mu kurtaracaksın?
  Karar Kat 1'deki son seçenekleri etkiliyor.
- **Açığa çıkan:** Mara seni tanıyor. Sen ona bir şey vaat etmiştin.

### Kat 2 — Arşiv ve Güvenlik
- **Tema:** kırmızı alarm ışıkları, güvenlik kapıları, uzun arşiv rafları.
- **Alanlar:** güvenlik kontrol noktası, arşiv labirenti, sorgu odası, Müdür'ün ofisi.
- **Düşman:** **Arşivci**. Kâğıttan, altı bacaklı, kör bir yaratık. Gramofon borusuyla her sesi duyar,
  yakaladığının elindeki son belgeyi yerine geri koyar.
- **Bulmaca:** çok aşamalı erişim kodu. Kod üç parçadan oluşuyor:
  Kat 6'daki kamera numarası, Kat 4'teki şalter dizisi ve Kat 3'te Mara'nın verdiği tarih.
  Önceki katlarda toplanan ipuçları burada birleşiyor.
- **Açığa çıkan:** program belgelerinde Dr. Eren'in el yazısı oyuncunun el yazısıyla aynı.

### Kat 1 — Temel
- **Tema:** neredeyse boş, devasa beton boşluk, tek bir beyaz ışık. Tesisin ilk inşa edilen yeri.
- **Alanlar:** gözlem odası, sonuç odası, yüzeye çıkan merdiven boşluğu.
- **Karşılaşma:** Müdür'ün sesi oyuncuyla konuşuyor. Çok aşamalı son bulmaca:
  1. Topladığın kayıtları gözlem terminaline işle.
  2. Sistemi kapatmak için üç vanayı (Kat 5 bilgisi) ve gücü (Kat 4 bilgisi) doğru sırayla ayarla.
  3. Son kararı ver.
- **Sonlar:**
  - **Ana son — "Yüzey":** döngü kırılır, oyuncu kendi gerçeğiyle merdivenlerden çıkar.
    Mara'yla verilen söz tutulur.
  - **Alternatif son — "Kayıt 42":** Bahçıvan'ın hapını alan ya da Kat 3'te muhbiri teslim eden
    oyuncuya Müdür bir teklif sunar: döngüyü sürdür, sen silin ama Mara özgür kalsın.
    Kabul edersen ekran beyaza döner ve hücre 41'de yeni bir "Kayıt" başlar.

## Görsel kimlik (kat başına)
| Kat | Ana ışık | Vurgu | His |
|---|---|---|---|
| 7 | soğuk beyaz | amber | bürokratik soğukluk |
| 6 | mavi monitör | kırmızı kamera ışığı | izlenme |
| 5 | yeşil büyüme ışığı | beyaz klinik | yapışkan rahatsızlık |
| 4 | turuncu sodyum | buhar beyazı | gürültü, tehlike |
| 3 | sıcak sarı | yumuşak kırmızı | insanlık, güvensizlik |
| 2 | kırmızı alarm | soğuk mavi | panik |
| 1 | tek beyaz ışık | yok | sessizlik, gerçek |
