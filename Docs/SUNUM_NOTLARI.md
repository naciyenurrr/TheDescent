# THE DESCENT — Sunum Notları (yaklaşık 12–15 dakika)

## Sunumdan önce (5 dk)
1. Build klasörünü sunum bilgisayarına kopyala: `Builds/Windows/TheDescent_20261227_2118` (klasörün tamamı).
2. Oyunu bir kez aç ve kapat. Ayarlar'dan çözünürlüğü projektöre göre seç.
3. Hazır kayıtlar build klasörünün içinde de var: `SunumKayitlari\KayitYukle.ps1 kat2` (README'de anlatılıyor).
4. Ses açık olsun. Oyunun havası büyük ölçüde seslerden geliyor.
5. Yedek plan: oyun açılmazsa `Docs/EkranGoruntuleri/` klasöründeki ekran görüntüleri (geliştirme sırasında editörde alındı) ve bu notlarla anlat.

## Akış

### 1. Giriş (1 dk)
- "THE DESCENT: yeraltında yedi katlı bir tesiste geçen psikolojik gizem ve kaçış oyunu."
- Merkezî soru: *Bir insanın hafızası silinirse, aynı insan olarak geri döner mi?*
- Oyuncu Kat 7'de belleksiz uyanıyor ve aşağı iniyor. Her kat gerçeğin bir parçasını açıyor.

### 2. Canlı oynanış: Kat 7 (3 dk)
- **Yeni oyun.** Hücre, açılış rehberi, kontroller (WASD, Shift, C, E, Tab, H).
- Formu oku → Tab ile defter → Mara'yla konuş.
- Kayıt Memuru: önce yanlış bir cevap göster (alarm; Memur masasından kalkıp seni hücrene götürür), sonra **"Ben Denek 41'im."**
- Defterde **Kabul formu** ile **duvardaki çentikler**i bağla → çıkarım: "41 bir isim değil, sayaç". Tek cümleyle: iki ipucu bir bayrak açıyor.
- H'ye üç kez bas: ipucu → yol tarifi → çözüm.
- Asansör: fiziksel asansör, katlar arasında yükleme ekranı yok.
- Vurgulanacak teknik nokta: ipucu olmadan doğru seçenek kapalı (koşullu diyalog sistemi).

### 3. Yapay zekâ: Kat 2 (3 dk) — `kat2` kaydı
- **Arşivci** kör ama her sesi duyuyor. Önünde kıpırdamadan dur: seni fark etmez. Eğilerek yürü, sonra bilerek koş.
- Yakalanınca oyun bitmiyor, kontrol noktasına dönülüyor; ama son belge rafına geri gidiyor.
- Terminal: yanlış kod → alarm, Arşivci terminale geliyor. Doğru kodlar: **952 → 3142 → 1403**.
- Anlatılacak: kodun her parçası başka bir kattan geliyor (Kat 6 kamerası, Kat 4 kapatma sırası, Kat 3'teki tarih).
- Ofiste belgeler: "El yazısı senin."

### 4. Final: Kat 1 (3 dk) — `kat1` kaydı
- Tek beyaz ışığın altındaki boşluk. Gözlem terminali → kayıtlar işlenir ve **Gölge** uyanır.
- Gölge: ona dön, durur; sırtını dön, yaklaşır. Kapatma işini ışığın altında yap, oraya giremez.
- Kapatma: vanalar **A, C, D açık, B kapalı**, şalterler **3-1-4-2**. Önce yanlış sırayı göstermek etkileyici.
- Müdür'le konuşma: "Müdür sensin."
- **"Döngüyü kırıyorum…"** → merdivenlerden yüzeye → **SON — YÜZEY**.
- (Vakit kalırsa `kat1_hap` kaydıyla **SON — KAYIT 42**: hapı alan oyuncuya teklif geliyor.)

### 5. Teknik taraf (3 dk)
- Unity 6.3 URP; 121 C# dosyası, yaklaşık 16.000 satır. Eşyalar Blender'da, sesler Python ile üretildi; insanlar MakeHuman (CC0) tabanlı, hareketler CMU mocap.
- Sahnenin tamamı kodla üretiliyor (GameSceneBuilder). Tasarım değişince sahne tek komutla yeniden kuruluyor.
- Bayrak tabanlı ilerleme: kararlar katlar arasında taşınıyor (hap → son, muhbir → son).
- Yedi kat, yedi farklı algı: bilgi, görüş, dokunma, zamanlama, güven, ses, bakış. Yürüyenler `GuardAI`, yürümeyenler `FloorThreat` ailesinden (tablo: `KOD_CALISMA_REHBERI.md`).
- Performans: 60 FPS sabit, karede 0 KB çöp toplama. Benchmark modu var (F3 ile canlı katman da gösterilebilir).
- Test: her kat için otomatik oyun testi betikleri; ekran görüntüleriyle görsel kontrol.

### 6. Kapanış (1 dk)
- Yapılmayanlar dürüstçe: dudak eşleme ve seslendirme yok, pişirilmiş ışık yok, oyun baştan sona tek seferde elle oynanmadı.
- Geliştirme fikirleri: dudak eşleme, seslendirme, daha fazla son, pişirilmiş ışık.

## Olası sorular
- **Neden tek sahne?** Toplam bellek çok küçük (7–8 MB yönetilen). Komşu katlar hazır tutulduğu için asansörde takılma yok.
- **Göz nasıl görüyor?** Mesafe, ışık konisinin açısı, iki ışınla görüş hattı ve zamanla dolan bir fark etme değeri.
  Ekranda gördüğün ışık, kodun kontrol ettiği koninin aynısı.
- **Kayıt nasıl çalışıyor?** Bütün durum bayraklar ve sayaçlardan oluşuyor. JSON olarak yazılıyor.
  Önce geçici dosyaya yazılıp sonra yerine konuyor ve bir yedek tutuluyor.
- **Hazır varlık kullandınız mı?** Hazır oyun, şablon ya da kit yok. İnsanlar için açık lisanslı kaynak var:
  MakeHuman temel modeli ve kıyafetleri (CC0) ile CMU hareket yakalama kayıtları. Bunları Blender'da betiklerle düzenledik, iskelete bağladık ve
  Unity'ye aktardık. Mekân, mobilya, bitkiler, dokular ve sesler bu proje için üretildi. Liste README'de.
- **Nasıl test ettiniz?** Editörde oyunu gerçek bileşenlerle oynatan betiklerle (PlaytestF*.cs), kayıttan yükleme
  testleriyle, ekran görüntüleriyle ve build'de benchmark ile.
