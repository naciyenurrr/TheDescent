# THE DESCENT — Geliştirme Günlüğü

## 2026-12-14 — Faz 0–1: Proje ve Kat 7
- Unity 6000.3 URP projesi, `feature/milestone-1` dalı.
- Blender'da 15 çevre modeli ve eklemli insan modeli hazırlandı. Python ile 15 ses dosyası üretildi.
- Çekirdek sistemler kuruldu: durum, ilerleme bayrakları, diyalog, envanter, asansör, etkileşim, arayüz.
- Kat 7 döngüsü (form → Mara → Kayıt Memuru → asansör) Play modunda uçtan uca test edildi.
- Commit'ler: 298fc26 ve de8f86b (açılış rehberi, ipucu tuşu, aydınlatma).

## 2026-12-14 — Faz 2: Teknik denetim ve performans (`feature/full-game`)
Yedek dal: `backup/milestone-1-final`. Ayrıntılar: `Docs/TEKNIK_DENETIM.md`.

**Ölçülen sorun:** FPS sınırı yoktu (~230 FPS). Bunun yanında 6 gölgeli ışık (16 gölge haritası),
443 gölge düşüren nesne, tam çözünürlüklü SSAO ve 772 batch vardı.

**Yapılanlar**
- `GraphicsSetup` (editör): 4 kalite seviyesi (Düşük/Orta/Yüksek/Ultra), her biri kendi URP varlığıyla.
  Düşük ve Orta'da SSAO kapalı. SSAO yarım çözünürlüğe alındı. Gölge kademesi (cascade) sayısı 1'e indirildi,
  çünkü yeraltında güneş yok.
- `GraphicsSettingsManager` (oyun içi): VSync, FPS sınırı (varsayılan 60), çözünürlük, ekran modu,
  gölge, efekt ve doku kalitesi. Ayarlar PlayerPrefs'e JSON olarak kaydediliyor.
- `LightBudget`: kameradan uzak ışıkları kapatıyor. Sadece en yakın N spot ışık gölge düşürüyor
  (Yüksek'te 6, Orta'da 4, Düşük'te 2). Point light gölgeleri kaldırıldı. Saniyede 5 kez çalışıyor
  ve bellek ayırmıyor.
- `SceneOptimizer` (editör):
  - Hareket etmeyen her şey statik işaretleniyor (statik birleştirme + occlusion).
  - Zemin/tavan levhaları, küçük eşyalar ve tavandaki borular gölge düşürmüyor.
  - Occlusion culling pişiriliyor.
  - Çevre FBX'lerine lightmap UV ekleniyor.
- Hücre ışıkları point light yerine spot ışık oldu (1 gölge haritası, 6 yerine).
- Kamera uzak düzlemi 5000 m'den 120 m'ye indi.
- HUD artık etkileşim yazısını her karede yeniden oluşturmuyor (GC).
- `SettingsMenu`: Duraklat → Ayarlar ekranı. 8 satır, ◄ ► ile seçiliyor, "Uygula" ile uygulanıyor.
- `PerformanceMonitor`:
  - F3 ile FPS, CPU ve GPU süresi, GC ve ışık sayısını gösteren katman.
  - `-benchmark` komut satırı modu, sonucu `benchmark.txt`'ye yazıyor.
- `BuildTools`: her Windows build'i zaman damgalı ayrı bir klasöre yazıyor, eski build'lerin üzerine yazmıyor.

**Bulunan hatalar**
- Eski "Mobile" kalite seviyesi PC'de gizliydi ve seviye numaralarını kaydırıyordu. Düzeltildi.
- Ayar satırları uçlarda başa sarıyordu (Düşük → Ultra). Artık uçlarda duruyor.

**Bilinen sorun:** Occlusion pişirmesi sırasında Unity içinden bir assertion uyarısı çıkıyor.
Bütün statik nesneler hariç tutulduğunda bile tekrarlanıyor. Sadece editörde sahne kurulurken
görülüyor. Pişirilmiş veri oluşuyor ve oyun etkilenmiyor.

### Ölçüm sonuçları — Windows build (RTX 4060 Laptop, i7-13700H, 1920×1080, 144 Hz ekran)
| Ölçüm | Önce | Sonra |
|---|---|---|
| Normal oyunda FPS | sınırsız (editörde ~230), ilk build'de 144 (VSync sınırı yok saydı) | **60 sabit** (p99 16,9 ms, takılma yok) |
| Süreç işlemci kullanımı | ~287% (≈3 çekirdek, ilk build, 144 FPS) | **~80% (≈0,8 çekirdek, toplam CPU'nun %4'ü)** |
| GPU süresi/kare, Yüksek | ölçülmedi | 0,8 ms (sınırsız modda), 60 FPS'te 2,7 ms |
| GPU süresi/kare, Düşük / Ultra | – | 0,3–0,4 ms / 0,85 ms |
| GC ayırma/kare | ~10 KB (editör) | **0 KB** (build) |
| Batch / SetPass | 772 / 101 | 349–371 / 78 |
| Gölge düşüren nesne | 443 | 191 |
| Yönetilen bellek / süreç RAM | – | 4–5 MB / ~300 MB |

**Ek bulgu:** 144 Hz ekranda VSync açıkken Unity FPS sınırını yok sayıyordu ve oyun 144 FPS çiziyordu.
Düzeltme: seçilen FPS sınırı ekran yenileme hızından düşükse sınır VSync'e üstün geliyor.

**Build'de bulunan ve düzeltilen hata:** "Failed to create agent because there is no valid NavMesh".
Build'de NavMeshAgent, NavMeshSurface'ten önce uyanabiliyordu. Ajan artık kapalı başlıyor ve
`PrisonerBehaviour.Start` içinde açılıyor. Player.log temiz.

## Faz 3 — Oyuncu kontrolü ve gardiyan yapay zekâsı (14.12.2026)

**Oyuncu**
- Eğilme (C / Sol Ctrl / gamepad B): yavaşlıyor, kapsül alçalıyor, kamera iniyor, ayak sesleri kısılıyor.
  Tavan alçaksa ayağa kalkılmıyor. Koşmaya başlamak oyuncuyu kaldırıyor.
- Ayrı hızlanma ve frenleme: oyuncu ağırlıklı başlıyor ama istediği yerde duruyor.
- Yere iniş algılanıyor: iniş sesi ve ses yayılımı.
- Prosedürel animasyona eğilme pozu, etkileşimde uzanma hareketi ve yakalanma pozu eklendi
  (dizler üstünde, eller havada).

**Ses yayılımı (NoiseSystem)**
- Her adım gürültü üretiyor. Yarıçap: eğilirken 1,6 m, yürürken 5 m, koşarken 12 m, inişte 6–12 m.
- Duvarlar bilerek hesaba katılmıyor; oyuncu kuralı önceden tahmin edebilsin diye.

**Gardiyan (GuardAI + GuardConfig)**
- Durumlar: Devriye, Bekleme, Araştırma, Arama, Kovalama, Yakalama, Dönüş.
- Görüş: mesafe, açı, yakın çevre algısı ve iki ışınla görüş hattı (göğüs ve baş). Eğilmek görüş mesafesini %60'a indiriyor.
- Şüphe 0–1 arasında: yakınlık ve duruşla hızlanıyor, zamanla azalıyor. 2,5 m içinde anında fark ediliyor.
- Duyma: GuardConfig.hearing ile ayarlanıyor. Kör bekçi için viewDistance = 0 yeterli.
- Kovalamaya başlayan gardiyan aynı kattaki diğer gardiyanları çağırıyor.
- Düşünme sıklığı mesafeye bağlı: yakında saniyede 10, orta mesafede 4, uzakta 2 kez.
- Her gardiyan türü ayrı bir asset: `Assets/_Project/Data/Guards/*.asset`.

**Yakalanma (CaptureManager)**
- Oyun bitmiyor. Oyuncu diz çöküyor, ekran kararıyor ve kısa bir cümle beliriyor.
- Oyuncu son kontrol noktasında uyanıyor. İpuçları, diyaloglar ve bulmacalar korunuyor.
- Gardiyanlar kontrol noktasına en uzak devriye noktasından yeniden başlıyor ve 4 saniyelik bir koruma süresi var.
  Testte, hareketsiz oyuncu doğma noktasında beş kez üst üste yakalandı; bu düzeltme onu önlemek için.

**Arayüz**
- Ekranın üst ortasında tehdit çubuğu: ŞÜPHE / FARK EDİLDİN — KAÇ.
- Duruş ipucu: eğiliyorsun / yürüyorsun / koşuyorsun.

**Testler (Play modunda, AgentScripts/GuardTest.cs)**
| Senaryo | Sonuç |
|---|---|
| Devriye noktaları arasında yürüme | GEÇTİ |
| Arkadan gelen ses: Araştırma, ardından gelip görme ve kovalama | GEÇTİ |
| 8,6 m önde eğilmiş oyuncu | görülmedi, GEÇTİ |
| Aynı yerde ayağa kalkma: 2 sn içinde kovalama ve yakalama | GEÇTİ |
| Yakalanma sonrası doğma ve koruma süresi: 13 sn boyunca tekrar yakalanma yok | GEÇTİ |
| NavMesh dışındaki ses kaynağı | önce gidilmiyordu; düzeltildi, artık en yakın noktaya gidiyor |
| Kat 7 döngüsünün tamamı (regresyon) | GEÇTİ |

**Build ölçümü (TheDescent_20261214_2002)**
- Gerçek ayarlarla 60 FPS, p99 16,8 ms, GC 0 KB.
- Süreç CPU'su bir çekirdeğin ~%100'ü; önceki ölçüm ~%80 idi, yani toplam CPU'nun ~%5'i.
- Sınırsız modda Yüksek kalitede 348–393 FPS. Player.log'da hata yok.

**Bilinen sınırlar**
- Gardiyan şimdilik yer tutucu Kat 6'da test devriyesi yapıyor. Oyunda Kat 6'ya inince bölüm sonu
  kartı çıktığı için oyuncu bu gardiyanla henüz karşılaşmıyor. Kat 6 bir sonraki fazda tasarıma göre yeniden yapılacak.
- Gardiyanın kendine ait ses kayıtları yok; mevcut ses efektleri kullanılıyor.

## Faz 4 — Kat 6: Gözetim Katı (14.12.2026)

**Mekân** (`GameSceneBuilder.BuildFloor6`)
- Asansör girişi (güvenli doğma noktası).
- Kamera kontrol odası: 15 monitörlük duvar, terminal, bakım defteri.
- Bakım koridoru ve şaftın arkasında Teo'nun mumlu köşesi.
- Kilitli kayıt arşivi.
- Kule avlusu, 8 m yüksekliğinde: dönen projektörlü kule, alçak beton bariyerler, kırmızı ışıklı 4 kamera direği.
- Kat 5 için yalnızca asansör inişi (yer tutucu). Bölüm sonu kartı artık Kat 5'e varınca çıkıyor.

**Hikâye** (`ContentFactory.BuildFloor6Content`)
- Teo (Denek 29), eski teknisyen. İlk karşılaşmada kasıtlı olarak yanlış bir liste veriyor: K1, K3, K4.
- Kontrol odasındaki bakım defterini Teo yazmış ("K1 bozuk, kapıyı K2 görüyor"). Oyuncu defterle
  yüzleşirse Teo yalanını itiraf ediyor (`F6_TEO_TRUTH`).
- Arşivde iki kayıt var: "İniş 39" (oyuncu kameraya "Kayıt 42'ye izin verme" diyor) ve "İniş 40"
  (Teo'nun listesine güvenip alarmı çaldırdığı önceki deneme).

**Bekçi: Gözcü** (`Guard_Gozcu.asset`)
- Kör: görüş mesafesi 0, sadece 1,6 m'den dokunarak algılıyor. Duyması keskin (×1,8).
- Her duyduğu ses şüpheyi artırıyor (`noiseSuspicion`); yeterince ses duyarsa sesin peşinden kovalıyor.
- Her 2,6 saniyede bir dil şıklatıyor, kovalarken daha sık. Ses prosedürel üretildi: `SFX_GozcuClick.wav`.
  Oyuncu onun yerini bu sesten anlıyor.

**Bulmaca: kamera döngüsü** (`CameraLoopTerminal` + `KeypadUI`)
- Direklerdeki 3 haneli kodlar terminale giriliyor. Klavye de fare de çalışıyor.
- Gereken kamera K2, K3 ve K4. K1'in kodu ya da bilinmeyen bir kod alarm çaldırıyor:
  terminal 8 saniye kilitleniyor ve 45 m yarıçaplı bir ses yayılıyor, Gözcü terminale geliyor.
- Döngü kurulunca arşiv kapısı açılıyor, projektör duruyor ve yeşile dönüyor, asansör çalışıyor.
- Her kameranın durumu ayrı bir bayrak olarak tutuluyor (`F6_LOOP_K2`...), kayıt sistemine hazır.

**Asansör düzeltmesi:** varıştan sonra kapılar açık kalıyordu ve oyuncu, katın koşulunu yerine getirmeden
kabinden aşağı inebiliyordu. `RequestDescent` artık katın kilidini kontrol ediyor. Kilit mesajı
FloorData'dan okunuyor.

**Testler** (`AgentScripts/PlaytestF6.cs`, Kat 7'den gerçek asansörle inerek)
| Senaryo | Sonuç |
|---|---|
| Kat 7 → Kat 6 inişi, bölüm sonu kartı çıkmıyor | GEÇTİ |
| Döngü kurulmadan kabin paneli | reddedildi, GEÇTİ |
| Teo diyaloğu, ipucu ve hedefin ilerlemesi | GEÇTİ |
| Eğilerek atılan adım 3 m'de duyulmuyor; yürüyüş adımı duyuluyor, araştırma ve dokunarak yakalama | GEÇTİ |
| 4 kod ve defter toplanıyor | GEÇTİ |
| K1 kodu alarm çaldırıyor; Gözcü avludan terminale gelip yakalıyor | GEÇTİ |
| Defterle yüzleşince Teo doğruyu söylüyor | GEÇTİ |
| Bilinmeyen kod alarm; doğru 3 kodla döngü kuruluyor, kapı açılıyor, projektör duruyor | GEÇTİ |
| Arşiv kaydı izleniyor, Kat 5'e iniliyor, bölüm sonu kartı çıkıyor | GEÇTİ |

**Görsel düzeltmeler (ekran görüntüsü kontrolünden sonra):**
- Tuş takımında çakışan düğmeler düzeltildi.
- Aşırı parlak monitörler kısıldı.
- Avluya 2 lamba eklendi; Teo'nun köşesi aydınlatıldı.

**Build (TheDescent_20261214_2018):**
- Gerçek ayarlarla 60 FPS, p99 17,0 ms, GC 0 KB, süreç CPU'su tek çekirdeğin %89'u. Player.log temiz.
- Sınırsız benchmark ~650 FPS ve GPU 0,38 ms gösterdi. Önceki ölçüm 0,85 ms idi.
  Bu farkın nedenini açıklayamıyorum, iyileşme olarak saymıyorum.

**Bilinen sınırlar**
- Gözcü aynı insansı modeli kullanıyor ve göğsünde mahkûm yaması duruyor; özel model yok.
- Kodlar sabit, her oyunda aynı. Teo'nun yalanını yakalamak oyuncuya bırakıldı.
- İnsan eliyle (klavyeyle) oynanış testi yapılmadı. Yollar ve zorluk insan testinde ayarlanmalı.

## Aşama 5 — Kayıt/yükleme, ana menü, ses ayarları (16.12.2026)

**Kayıt sistemi** (`Core/SaveManager.cs`)
- Tek kayıt yuvası: `%USERPROFILE%\AppData\LocalLow\TheDescent\The Descent\save_slot1.json`.
- Otomatik kayıt: bayrak değişince, ipucu bulununca (0,75 s birleştirme), oyundan çıkarken.
  Asansör hareket ederken, yakalanma sırasında, bölüm sonunda ya da menüdeyken kaydetmez.
- Yazma güvenliği: önce `.tmp`'ye yazılır, sonra yerine konur; bir önceki kayıt `.bak` olarak saklanır.
  Ana dosya bozuksa yedekten yüklenir. Daha yeni bir sürüme ait kayıt okunmaz, menüde hata gösterilir.
- Kaydedilenler: kat, bayraklar, sayaçlar, ipuçları, yakalanma sayısı, eğitimin görülüp görülmediği,
  oynama süresi, kayıt anındaki hedef.
- Yükleme: kat ve asansör o kata alınır, oyuncu katın asansör önünde başlar.
  `ProgressionManager.Restore` bayrakları sessizce yükler (alarm gibi tek seferlik tepkiler tekrar çalmaz).
  Sonra `Restored` olayıyla kapılar, projektör, hedefler ve bölüm sonu kartı yeni duruma geçer.
- **Hata düzeltmesi:** sahnedeki ipucu veritabanı boş kaydediliyordu, bu yüzden yüklemede ipuçları
  kayboluyordu. Sahne kurucu artık diskteki bütün ClueData varlıklarını (12) SerializedObject ile yazıyor.

**Ana menü ve akış** (`UI/MainMenu.cs`)
- Devam et (kat, tarih, oynama süresi), Yeni oyun (kayıt varsa silme onayı), Ayarlar, Emeği geçenler, Çıkış.
- Tek sahne olduğu için "ana menüye dön" ve "son kayda dön" sahneyi yeniden yükler. Ne yapılacağı
  statik `NextBoot` alanında taşınır.
- Yükleme ekranı; ana menüde HUD gizli.
- Duraklatma menüsü: Devam et, Ayarlar, Son kayda dön, Kaydet ve ana menü, Oyundan çık.
- Bölüm sonu kartı: Ana menü / Oyundan çık. Oyun bitti ekranı: Son kayıttan devam / Ana menü.
- `-benchmark` ve `-perflog` modları menüyü atlar ve kayıt yazmaz.

**Ses ayarları** (`Audio/AudioSettingsManager.cs`, `Audio/SoundTag.cs`)
- Ana ses, Müzik, Efektler, Ortam: %0–100. Ayarlar ekranında hemen uygulanır, PlayerPrefs'e yazılır.
- AudioMixer yok: her kaynağın tasarım ses düzeyi bir kez okunur, kategori çarpanıyla çarpılır.
  Ana ses `AudioListener.volume`'u sürer. Oyunda henüz müzik yok; Müzik ayarı şimdilik etkisiz.

**Diğer düzeltmeler**
- Kat 6'daki "KAT 6 — GÖZETİM" ve "SESSİZ OL" yazıları ters (ayna) görünüyordu; düzeltildi.
- Terminal ekranındaki ▶ karakteri yazı tipinde yoktu (kutu görünüyordu); » ile değiştirildi.

**Testler** (`AgentScripts/SaveTest.cs`; editörde, Kat 7'den Kat 6'ya gerçek oynanışla)
| Senaryo | Sonuç |
|---|---|
| İlk açılış: menü, "Kayıtlı oyun yok", Devam et kapalı | GEÇTİ |
| Yeni oyun → eğitim kartı → oynanış | GEÇTİ |
| Otomatik kayıt: eğitim, form, Mara, Memur, Kat 6'ya varış, Teo, kodlar, döngü | GEÇTİ (art arda olaylar tek yazmada birleşti) |
| Kayıt dosyası canlı durumla aynı (14 bayrak, 8 ipucu, hedef) | GEÇTİ |
| Duraklat → Kaydet ve ana menü → Devam et | GEÇTİ |
| Play modu tamamen kapatılıp açılınca Devam et: kat, 14 bayrak, 8 ipucu, hedef, açık arşiv kapısı, duran projektör | GEÇTİ |
| Yüklemeden sonra asansör çağrılıp Kat 5'e iniliyor, bölüm sonu kartı | GEÇTİ |
| Bölüm sonu kartı → Ana menü; Devam et Kat 5'i gösteriyor | GEÇTİ |
| Kayıt varken Yeni oyun → onay → kayıt siliniyor | GEÇTİ |
| Bozuk ana dosya → yedekten yükleniyor | GEÇTİ |
| Ses: Ana ses %70 → dinleyici 0,70; Ortam %40 → ortam kaynağı yarıya; PlayerPrefs'e yazılıyor | GEÇTİ |
| Ekran görüntüleri: menü, ayarlar, emeği geçenler, onay, yükleme, duraklatma | kontrol edildi |

**Build (TheDescent_20261216_1936, 104 MB, 0 hata, 0 uyarı)**
- Gerçek ayarlarla: 60 FPS, p99 16,84 ms, GC 0 KB, GPU 2,38 ms, süreç CPU'su tek çekirdeğin %43'ü.
- Benchmark (Yüksek, 1920×1080): 498–534 FPS, GPU 0,33 ms, GC 0 KB.
- Normal açılış (argümansız ve 1920×1080 pencere) 3/3 sorunsuz, Player.log'da hata yok.

**Açık sorun — 1280×720 pencerede çökme**
- Build `-screen-width 1280 -screen-height 720 -screen-fullscreen 0` ile açılınca D3D "device removed"
  (887a0005) hatasıyla çöküyor. Daha oyun kodu çalışmadan, ilk doku oluşturulurken oluyor.
- **Önceki build (20261214_2018) de aynı şekilde çöküyor**, yani bu aşamanın değişikliği değil.
- Bu çözünürlük kaydedildiyse sonraki argümansız açılış da çöküyor (Unity çözünürlüğü kayıt defterinde tutuyor).
- Nedeni bulunmadı. Ayarlardan 1280×720 pencere seçen bir oyuncu bunu yaşayabilir.

**Bilinen sınırlar**
- Kayıt yalnızca otomatik; elle kaydetme ve birden fazla yuva yok.
- Yükleme her zaman katın asansör önünden başlatır; oyuncunun tam konumu saklanmaz.
- Bölüm sonunda kayıt alınmaz: Kat 5'e iniş kaydı varış anında alınıyor.
- Ana menü yalnızca editörde, betikle test edildi. Build'de klavye/fareyle tıklanarak denenmedi.
- Editör ve build aynı kayıt klasörünü kullanıyor; şu an orada testten kalan bir Kat 6 kaydı var.

## Aşama 6 — Kat 5: Bahçe (16.12.2026)

**Kat**
- Revir ve sera. Bölümler: resepsiyon (asansör önü), batıda muayene kanadı, doğuda ilaç laboratuvarı,
  güneyde 28×17 m sera, muayene koridorunun kuzeyinde mühürlü kayıt odası.
- Bekçi: **Dr. Selin Aras, "Bahçıvan"**. Kovalamaz; ikna ve ilaçla korur. Asansör onun onayıyla iner.
- Gardiyan yapay zekâsı yok. Bu katın baskısı Selin'in diyaloğu ve haptan geliyor.

**Bulmaca — sulama basıncı (`Valve`, `ValveManifold`, `PumpLever`, `SteamCloud`)**
- Dört saksı etiketi hangi hattın (A–D) hangi günlerde sulandığını söylüyor.
  Laboratuvar takvimi bugünün Perşembe olduğunu gösteriyor. Pompa plakası: "5 bar, yalnızca günün hatları".
- Çözüm: A + C + D açık, B kapalı. B'yi açmak da 5 bar'a ulaşabiliyor (A+B), yani yalnızca sayıyla çözülmüyor.
- Yanlış pompa: boru patlar, 12 sn buhar vanaları kapatır, vanalar kapanır, gürültü (25 m) yayılır,
  sayaç `F5_BURSTS` artar. Buharın içindeki oyuncu dışarı itilir (yoksa yeni açılan çarpıştırıcıda takılı kalıyordu).
- Doğru pompa: `F5_PRESSURE_OK` → kayıt odasının hidrolik kapısı açılır.
- Gösterge iğnesi ve okuma metni yalnızca değer değişince yenileniyor (kare başına çöp yok).

**Hikâye**
- İpuçları: 4 etiket, takvim, pompa plakası, SK-7 doz defteri, Denek 41 dosyası, Budama Protokolü,
  Selin'in gönderilmemiş mektubu, isteğe bağlı hap (toplam 23 ipucu).
- Açığa çıkan: her inişten sonra anılar SK-7 ile "budanıyor"; dozlar gizlice yemeğe karıştırılıyor;
  protokolü onaylayan imza tanıdık bir el yazısı.
- Hap seçimi (`F5_TOOK_PILL`) kaydediliyor; Kat 1'deki alternatif son için ayrıldı. Henüz bir etkisi yok.
- Yüzleşme seçenekleri Budama Protokolü ve doz defteri olmadan gri görünüyor.

**Diğer**
- Kat 4 için yalnızca iniş alanı var (yer tutucu). Bölüm sonu artık Kat 4'e varışta: "BÖLÜM III — SON".
- Yeni sesler (numpy ile üretildi, özgün): vana, pompa, patlama, buhar, hidrolik açılma.
- Buhar: kameraya dönük yumuşak dörtgenler (64×64 üretilmiş doku), parçacık sistemi yok.
- HUD bildirimi daraltıldı ve aşağı alındı; uzun hedef metniyle üst üste biniyordu.
- Benchmark artık Kat 5'i de ölçüyor (sera geniş görüş + buharlı vana görüşü).

**Test (editör, betikle: `AgentScripts/PlaytestF5.cs`)**

| Kontrol | Sonuç |
|---|---|
| Kat 5 kaydından Devam et: kat, hedef, asansör kilitli | GEÇTİ |
| Kilitli asansörde düğme: hareket yok | GEÇTİ |
| Selin ilk konuşma → hapı reddet: `MET`, `REFUSED`, hedef ilerliyor | GEÇTİ |
| İkinci konuşmada hap alınabiliyor; üçüncüde seçenek gizli | GEÇTİ |
| 8 ipucu nesnesi okunuyor (etiketler, takvim, plaka, defter, dosya) | GEÇTİ |
| A+B (5 bar, yanlış hat) → patlama, buhar, vanalar kapalı, etkileşim engelli, oyuncu itildi | GEÇTİ |
| Buhar bitince A+C+D → `PRESSURE_OK`, vanalar kilitli, kapı açık | GEÇTİ |
| Protokol + mektup → hedef "Bahçıvan'ı yüzleştir" | GEÇTİ |
| Yüzleşme (iki kanıt) → `SELIN_YIELDED`, asansör açık | GEÇTİ |
| Otomatik kayıt canlı durumla aynı (15 F5 bayrağı, 20 ipucu, patlama sayacı) | GEÇTİ |
| Asansörü çağır → bin → Kat 4, bölüm sonu kartı | GEÇTİ |
| Çözülmüş kayıttan yükleme: vanalar A/C/D açık, 5 bar, kapı açık, hap bayrağı | GEÇTİ |
| Ekran görüntüleri: resepsiyon, sera, yataklar, vanalar, buhar, laboratuvar, muayene, kayıt odası, Selin | kontrol edildi |

Ekran görüntüleriyle bulunup düzeltilenler: kayıt odası tabelası ve basınç okuması aynalıydı;
vanalar sağdan sola diziliydi; yataklar vanaları kapatıyordu; odalar çok karanlıktı; buhar sert beyaz diskler gibiydi.

**Build (TheDescent_20261216_2009, 105 MB, 0 hata, 0 uyarı)**
- Benchmark (Yüksek, 1920×1080): Kat 7 671–676 FPS (GPU 0,36 ms); Kat 5 sera 454 FPS (GPU 0,72 ms);
  Kat 5 buhar 480 FPS (GPU 0,56 ms). Hepsinde GC 0 KB.
- Gerçek ayarlar (3 çalıştırma): 60 FPS, p99 16,83–17,03 ms, GC 0 KB, GPU 2,36–2,39 ms.
- Süreç CPU'su bugün %83–90 ölçüldü. Önceki build (1936) aynı anda %79 verdi; fark makinenin o anki
  durumundan, bu aşamadan değil. Önceki aşamadaki %43 ile karşılaştırılmamalı.
- Player.log'da hata yok.

**Bilinen sınırlar**
- Kat 5 ölçümü benchmark modunda; gerçek ayarlarla (60 FPS sınırı) yalnızca Kat 7 ölçüldü.
- Kat 5 build'de elle oynanmadı; yalnızca editörde betikle test edildi.
- Hap seçiminin oyunda henüz bir sonucu yok (Kat 1'e bırakıldı).
- Sera bitkileri basit kutulardan oluşuyor; Blender modeli yok.
- Kayıt klasöründe şu an testten kalan bir Kat 5 kaydı var.
- 1280×720 çökmesi hâlâ açık.

## Aşama 7 — Kat 4: Makine Katı (2026-12-20)

**İçerik**
- Kat 4 seviyesi: asansör holü, şalter odası, 32×20 m jeneratör salonu (G1, G2, sandıklar, borular),
  kazan dairesi (G3, kazan, döngü şeması, enerji defteri). Sodyum ışıkları şebekeye bağlı; kırmızı acil lambalar hep yanık.
- NPC **Usta Bekir**: ilk karşılaşma, ipucu konuşması, G3 sonrası ve asansör sonrası konuşmaları.
  Döngü şemasını okuduysan "Bir denek iner, bir denek uyanır" sorusu açılıyor (`F4_BEKIR_TRUTH`).
- Muhafız **Kazancı**: jeneratörler dönerken adımları duyamıyor (duyma çarpanı 0,15), makineler susunca
  1,3'e çıkıyor. Işıklar kapalıyken görüş mesafesi %45. Sigorta atması ve ana şalter sesi onu odaya çekiyor.
- Bulmaca (`PowerGrid`): 4 tüketici (Işıklar 1, Kapı 1, Havalandırma 1, Asansör 6), 2 birimlik 3 jeneratör.
  Kapasite aşılırsa sigorta 8 sn atıyor. G3 yalnız boş hatta senkronlanıyor: ana şalteri indir (30 sn), kazan
  dairesine yürü, kolu çevir. Asansör 6 birim istediği için ışıkları da kapatmak gerekiyor.
- 5 ipucu (yük çizelgesi, Bekir'in defteri, acil kapatma sırası, döngü şeması, enerji defteri), 5 adımlı görev zinciri,
  Kat 3 için geçici iniş alanı, "BÖLÜM IV — SON" kartı. Menü: "Kat 7–4 oynanabilir".
- Yeni sesler (numpy ile üretildi): jeneratör uğultusu (döngü), şalter, sigorta patlaması, güç iniş/çıkış, krank senkronu, Kazancı servo sesi.
- `SteamCloud` sürekli mod kazandı (havalandırma kapalıyken kazan dairesi buharla dolu kalıyor).
- `GuardAI`: `FootstepHearingScale` ve `SightScale`.

**Düzeltilen eski hatalar**
- Kat 6'nın arşiv kapısı, Kat 6 yüklü değilken (Kat 4 kaydından devam) `StartCoroutine` hatası veriyordu ve editörde
  oyunu duraklatıyordu. `SlidingDoor` artık pasifken animasyonsuz açılıyor.
- `SceneOptimizer` hareketli bulmaca parçalarını (Kat 5 vanaları, pompa kolu, buhar, kapılar) statik işaretliyordu;
  static batching bunları build'de yerinde dondurabilirdi. Artık bunlar ve `KeepDynamic` işaretli nesneler statik değil.

**Test (editör, betikle: `AgentScripts/PlaytestF4.cs`)**

| Kontrol | Sonuç |
|---|---|
| Kat 4 kaydından devam: kat, hedef, asansör kilitli, yük 1/4 | GEÇTİ |
| Bekir ilk konuşma → `MET`, hedef ilerliyor | GEÇTİ |
| 3 ipucu nesnesi (defter, çizelge, etiket) | GEÇTİ |
| Asansörü 4 birimde açmaya çalışmak → sigorta atar, makineler durur, 8 sn sonra geri gelir | GEÇTİ |
| Aşırı yükte Kazancı sese geliyor, hareketsiz oyuncuyu yakalıyor | GEÇTİ (tasarlandığı gibi) |
| Kapı + havalandırma → `BOILER_OPEN`, buhar kalkıyor | GEÇTİ |
| Dolu hatta G3 kolu → reddediliyor, uyarı veriyor | GEÇTİ |
| Uğultuda 3,5 m'deki yürüme adımı duyulmuyor (0,06 < 0,10) | GEÇTİ |
| Ana şalter → 30 sn boş hat; sessizlikte aynı adım duyuluyor (Investigate) | GEÇTİ |
| Boş hatta G3 → `G3_ONLINE`; şalter kendini kurunca kapasite 6 | GEÇTİ |
| Diğerlerini kapat + asansör → `LIFT_POWERED`, sodyum ışıkları 0/5, Kazancı görüşü 0,45 | GEÇTİ |
| Döngü şeması + enerji defteri → `READ_CYCLE`; Bekir gerçeği anlatıyor → `BEKIR_TRUTH` | GEÇTİ |
| Otomatik kayıt: 9 Kat 4 bayrağı, 4 ipucu, karartma sayacı | GEÇTİ |
| Asansörü çağır → bin → Kat 3, bölüm sonu kartı | GEÇTİ |
| Kayıttan yükleme (G3 bağlı / asansör açık): şebeke, kapı, ışıklar, Kazancı ölçekleri doğru | GEÇTİ |
| Yürüme rotası (şalter → servis kapısı → kazan): ~47 m, yürüyerek ~20 sn, eğilerek ~36 sn (pencere 30 sn) | ölçüldü (NavMesh) |
| Ekran görüntüleri: hol, şalter odası, pano, salon, kazan kapısı, kazan dairesi | kontrol edildi |

Ekran görüntüleriyle bulunup düzeltilenler: salon soğuk mavi görünüyordu (metalik ızgara gökyüzünü yansıtıyordu);
Bekir panonun önünde duruyordu; ana şalter kutusu ve kapı pervazı emisyonla beyaza taşıyordu; pano ve kazan kapısı karanlıktı.
Testte görülen zorluk: ana şalterin sesi Kazancı'yı ön kapıdan getiriyor, bu yüzden Bekir ve görev ipucu artık "servis kapısından çık" diyor.

**Build (TheDescent_20261220_2116, 106 MB, 0 hata, 0 uyarı)**
- Benchmark (Yüksek, 1920×1080): Kat 7 611–650 FPS; Kat 5 sera 432 FPS (GPU 0,76 ms); Kat 5 buhar 501 FPS;
  **Kat 4 jeneratör salonu 495 FPS (GPU 0,63 ms)**. Hepsinde GC 0 KB.
- Gerçek ayarlar (3 çalıştırma): 60 FPS, p99 16,86–16,90 ms, GC 0 KB, GPU 1,78–2,10 ms, süreç CPU %81–86.
- Player.log'da hata yok.

**Bilinen sınırlar**
- Kat 4 build'de elle oynanmadı; editörde betikle test edildi. Gürültü testleri `NoiseSystem.Emit` ile yapıldı, gerçek tuş girişiyle değil.
- Kazancı kazan dairesine giremiyor (NavMesh kapı kapalıyken pişiriliyor); kazan dairesi güvenli bölge.
- Görev adımları sıralı: Bekir'le konuşmadan kapıyı açan oyuncu hedefte hâlâ "bakımcıyı bul" görür.
- Acil kapatma sırası (3·1·4·2) Kat 2 için konuldu, henüz kullanılmıyor.
- Kat 3 yalnızca boş bir iniş alanı.
- Kayıt klasöründe şu an testten kalan bir Kat 4 başlangıç kaydı var.
- 1280×720 çökmesi hâlâ açık.

## Aşama 8 — Kat 3: Koğuş (2026-12-20)

**İçerik**
- Kat 3 seviyesi: hol, nöbet kulübesi, koridor, koğuş (ranzalar, 5 dolap), yemekhane (3 masa, anahtar panosu),
  çamaşırhane (çamaşır makineleri, 3 kurutucu), bakım odası ve ikisini bağlayan 1,35 m yüksekliğinde tünel.
  Sıcak sarı ışık, yumuşak kırmızı vurgu, koğuş uğultusu ve çamaşır makinesi sesi.
- NPC'ler: **Mara** (yukarıdan inmiş), **Defne**, **Kaan**. Her birinin güven puanı var (`F3_TRUST_*` sayaçları).
  - Defne fotoğrafı geri verilmeden (güven ≥ 1) Salı gecesini anlatmıyor.
  - Dürüst biri seni eşyaları karıştırırken görürse güveni düşüyor; Mara'ya yanlış kişiyi söylersen güveni düşüyor.
    Güven sıfırın altına inince özür dilemeden konuşma ilerlemiyor.
- Bekçi: **Muhbir** (Kaan). Muhbir maskesi düşmeden seni bir aramayı yaparken görürse anons çalar,
  nöbetçi 25 sn boyunca tam dikkatle oraya gelir. Diğer zamanlarda nöbetçi ilgisiz (görüş %25).
  Arama istemi o an kimin baktığını gösteriyor ("Kaan bakıyor"). Kaan ve Defne etrafa bakınıyor.
- Bulmaca (çıkarım): koğuş listesi (Mara Çarşamba geldi; Yusuf ve Ece revirde), oturma düzeni
  (Kanca 3'ün önünde yalnızca Kaan oturuyordu), vardiya defteri (Kurutucu 2 yalnızca gece vardiyasında çalıştı)
  ve kurutucudaki anahtar. Dört kanıt olmadan "Muhbiri buldum" seçeneği gri. İfadeler destekleyici
  (Kaan'ın yalanı defterle çelişiyor).
- Karar: Kaan'ı **teslim et** (nöbetçi götürür, asansör açılır) ya da **kurtar** (çamaşırhanedeki ızgara açılır,
  tünelden eğilerek bakım odasına git, asansör kilidini çek). `F3_HANDED_OVER` / `F3_SPARED` Kat 1 için saklanıyor.
- Açığa çıkan: Mara, Kat 7'deki notu bırakan; oyuncuyu tanıyor ve verilen sözü hatırlatıyor. **14 Mart** tarihi
  Kat 2 kodu için ipucu olarak veriliyor. Kararına göre iki ayrı konuşma.
- 10 ipucu, 6 adımlı görev zinciri, Kat 2 geçici iniş alanı, "BÖLÜM V — SON". Menü: "Kat 7–3 oynanabilir".
- Yeni kodlar: `WardWatch`, `WardWitness`, `SuspiciousSearch`, `FlagLever`; `ProgressionManager.AddCounter`.
- Yeni sesler (numpy): anons çanı, dolap, koğuş uğultusu (döngü), çamaşır makinesi (döngü).

**Test (editör, betikle: `AgentScripts/PlaytestF3.cs`)**

| Kontrol | Sonuç |
|---|---|
| Kat 3 kaydından devam: kat, hedef, asansör kilitli | GEÇTİ |
| Mara ilk konuşma → `MET`, Mara'nın anlattığı ipucu | GEÇTİ |
| Kanıtsızken "Muhbiri buldum" gri | GEÇTİ |
| Kaan'ın ifadesi; Defne güvensizken anlatmıyor | GEÇTİ |
| 4 ipucu nesnesi (liste, oturma düzeni, defter, fotoğraf) | GEÇTİ |
| Fotoğraf → Defne güveni 1, ifadesini veriyor | GEÇTİ |
| Kaan bakarken dolabını aç → istemde uyarı, ihbar 1, nöbetçi Investigate → Search → Return, 25 sn sonra yine ilgisiz | GEÇTİ |
| Kimse bakmıyorken Mara'nın dolabı → ihbar yok, güven değişmiyor | GEÇTİ |
| Defne bakarken kurutucu → anahtar alınıyor, Defne güveni 1→0 | GEÇTİ |
| Yanlış suçlama (Defne) → Mara güveni −1, suçlama kapalı; özür → 0 | GEÇTİ |
| Doğru suçlama (Kaan) → `INFORMANT_KNOWN` | GEÇTİ |
| Kurtar → ızgara açık; tünel eğilerek 12/12 noktada geçilebilir, ayakta 11/12 noktada kapalı (son nokta bakım odası); ~45 m, ~35 sn | GEÇTİ |
| Kol → asansör açık, bakım kapısı açık, kol görsel olarak çekili | GEÇTİ |
| Mara açıklaması (kurtarma sürümü) → söz, 14 Mart ipucu | GEÇTİ |
| Asansörü çağır → bin → Kat 2, bölüm sonu kartı | GEÇTİ |
| Teslim et (ayrı kayıttan) → Kaan sahneden kalkıyor, asansör ve kapı açık; Mara'nın teslim sürümü | GEÇTİ |
| Kayıttan yükleme (kurtarıldı / teslim edildi): ızgara, kapı, Kaan, kol, kilit doğru | GEÇTİ |
| Ekran görüntüleri: hol/koridor, koğuş, dolaplar, yemekhane, çamaşırhane, bakım odası | kontrol edildi |

Ekran görüntüleriyle bulunup düzeltilenler: bakım odasındaki kol duvarın içindeydi; masa numaraları bir yandan
ayna gibi okunuyordu; odalar ve duvarlar fazla koyuydu. Testte bulunan: teslim yolunda kol görseli güncellenmiyordu.

**Build (TheDescent_20261220_2144, 106 MB, 0 hata, 0 uyarı)**
- Benchmark (Yüksek, 1920×1080): Kat 7 628–693 FPS; Kat 5 463–464 FPS; Kat 4 475 FPS;
  **Kat 3 yemekhane 542 FPS (GPU 0,56 ms)**. Hepsinde GC 0 KB.
- Gerçek ayarlar (3 çalıştırma): 60 FPS, p99 16,95–16,99 ms, GC 0 KB, GPU 2,05–2,14 ms.
- Süreç CPU'su %90–96. Aynı anda arka arkaya: önceki build (2116) %91, bu build %93. Fark makinenin durumundan.
- Player.log'da hata yok.

**Bilinen sınırlar**
- Kat 3 build'de elle oynanmadı; editörde betikle test edildi. Görülme testlerinde tanığın bakış yönü test için sabitlendi;
  gerçek bakınma döngüsünde zamanlama elle denenmedi.
- Tünel geçişi fizik kapsülüyle doğrulandı, gerçek eğilerek yürüyüşle değil.
- Mahkûmlar yürümüyor; yerlerinde durup etrafa bakınıyorlar.
- Güven puanı şimdilik yalnızca Kat 3 içinde etkili; Kat 1'e yalnızca teslim/kurtar kararı taşınıyor.
- Kat 2 yalnızca boş bir iniş alanı. 1280×720 çökmesi hâlâ açık.
- Kayıt klasöründe şu an testten kalan bir Kat 3 başlangıç kaydı var.

## Aşama 9 — Kat 2, Kat 1, iki son ve son build (2026-12-20)

**Kat 2 — Arşiv ve Güvenlik**
- Güvenlik kulübesi, metal dedektörü, 36×26 m arşiv salonu (kırmızı dönen alarm lambaları, raf labirenti),
  sorgu odası, Müdürlük ofisi.
- Bekçi: iki **Avcı** (`Guard_Avci`, görüş 12 m / 70°, telsiz yarıçapı 45 m). Biri oyuncuyu görüp kovalarsa
  diğeri telsizle oraya gelir. Raflar görüşü kesiyor.
- Bulmaca (`AccessCodeTerminal`, yeni `IKeypadTerminal` arayüzüyle mevcut tuş takımı yeniden kullanıldı):
  üç aşama, önceki katların bilgisini birleştiriyor. 952 (Kat 6 kamerası), 3142 (Kat 4 acil kapatma sırası),
  1403 (Kat 3'te Mara'nın verdiği 14 Mart). Yanlış kod alarm çaldırıyor, kodu başa sarıyor, iki Avcı da terminale geliyor.
- Açığa çıkan: sorgu tutanağındaki "Bu sefer kendini hatırla" notu ve program belgelerinde Dr. Ilgaz Eren'in
  el yazısının oyuncununkiyle aynı olması. Kayıt 42 dosyası.
- 6 adımlı görev zinciri. Asansör kilidi ofisteki kolla açılıyor.

**Kat 1 — Temel**
- 48×42 m, 10 m yüksekliğinde boş beton boşluk ve ortada tek bir beyaz ışık. Gözlem kabini, sonuç odası, kapatma
  istasyonu, yüzeye çıkan merdiven boşluğu (26,6° rampa, gün ışığı).
- `RecordTerminal`: önceki katlardan toplanan 6 kaydı listeliyor (bulunan/toplam).
- `ShutdownSequence`: önce basınç (vana A, C, D açık, B kapalı; Kat 5 bilgisi), sonra güç (şalterler 3-1-4-2;
  Kat 4 bilgisi). Yanlışta sistem sıfırlanıyor. Kayıttan yüklenince vana ve şalter konumları geri geliyor.
- Müdür: sonuç odasındaki ses. Gerçek: Müdür, oyuncunun kendisi. 6 koşullu diyalog sürümü (önce/sonra,
  hap alınmış, muhbir teslim edilmiş, kararsız).
- **İki son** (`FlagEndingTrigger`):
  - **SON — YÜZEY:** "Döngüyü kırıyorum" → merdiven kapısı açılıyor → yüzeye çıkış.
  - **SON — KAYIT 42:** yalnızca Kat 5'te hapı alan ya da Kat 3'te Kaan'ı teslim eden oyuncuya sunuluyor.
- Yeni kodlar: `IKeypadTerminal`, `AccessCodeTerminal`, `FlagTriggerZone`, `RecordTerminal`, `ShutdownSequence`,
  `ShutdownValve`, `ShutdownBreaker`. Menü: "sürüm 1.0 · Kat 7–1 · iki son".

**Test (editör, betikle: `AgentScripts/PlaytestF21.cs`)**

| Kontrol | Sonuç |
|---|---|
| Kat 2 kaydından devam: kat, hedef, asansör kilitli, iki Avcı devriyede | GEÇTİ |
| Duyuru ipucu; arşiv girişi → `F2_IN_ARCHIVE`, kontrol noktası | GEÇTİ |
| Sorgu tutanağı → ipucu, hedef ilerliyor | GEÇTİ |
| Raf arkasında Avcı 1 görmüyor; Avcı 2 görünce kovalıyor, Avcı 1 telsizle Investigate'e geçiyor | GEÇTİ |
| Yakalanma → arşiv girişinde uyanma, gardiyanlar devriyeye dönüyor | GEÇTİ |
| Yanlış kod (418) → alarm, aşama 0, iki Avcı da terminale | GEÇTİ |
| 952 / 3142 / 1403 (hane sayısı aşamaya göre 3/4/4) → ofis kapısı açılıyor | GEÇTİ |
| Belgeler + Kayıt 42 → ipuçları; kol → asansör açık | GEÇTİ |
| Gerçek asansörle Kat 1'e iniş, varışta otomatik kayıt | GEÇTİ |
| Kayıtlar işlenmeden şalter → "Panel kilitli" | GEÇTİ |
| Gözlem terminali (5/6 kayıt bulunan kayıtla) → `F1_RECORDS` | GEÇTİ |
| Yanlış vanalar → hata, sıfırlanma; yanlış şalter sırası → hata, sıfırlanma | GEÇTİ |
| Doğru vanalar + 3-1-4-2 → `F1_SHUTDOWN`, sonuç odası açık, vanalar kilitli | GEÇTİ |
| Müdür (hap yok, kurtarıldı) → gerçek, ipucu; "Biraz düşüneyim" konuşmayı kapatıyor | GEÇTİ |
| "Döngüyü kırıyorum" → merdiven kapısı açık; rampa çıkılıyor (5 m) → **SON — YÜZEY** | GEÇTİ |
| Hap alınmış kayıt → teklif → kabul → **SON — KAYIT 42** | GEÇTİ |
| Teslim edilmiş kayıt → teklifin teslim sürümü → kabul → **SON — KAYIT 42** | GEÇTİ |
| Kat 1 ortasında kayıttan yükleme: hedef, kapılar, vana ve şalter konumları doğru | GEÇTİ |
| Ekran görüntüleri: Kat 2 hol, arşiv, sorgu, terminal, ofis; Kat 1 boşluk, istasyon, gözlem, merdiven | kontrol edildi |

Testte bulunan: test betiği, gizli (koşulu sağlanmayan) bir diyalog seçeneğini seçebiliyordu; oyunda değil betikte hataydı.
Ekran görüntüleriyle bulunup düzeltilenler: kapatma istasyonunda vanalar ve şalterler oyuncunun baktığı yönden
D-C-B-A ve 4-3-2-1 diye ters okunuyordu; açık/kapalı göstergeleri beyaza patlıyordu (yeni `M_IndGreen`/`M_IndRed`);
tek beyaz ışık zayıftı (140 → 320); Kat 2 terminali bir rafın içindeydi; arşiv koridoru fazla karanlıktı.

**1280×720 çökmesinin çözümü**
- Belirti: 1920×1080 ve 2560×1440 dışındaki her pencere boyutunda (1280×720, 1366×768, 1600×900, tam ekran 720p)
  build açılırken D3D "device removed" (887a0005) ile çöküyordu. D3D12 ve Vulkan'da da çöktü. `-adapter` ile GPU seçmek
  işe yaramadı (Optimus: ekran Intel'de, oyun NVIDIA'da).
- Neden (deneyle bulundu): DXGI flip-model takas zinciri. `PlayerSettings.useFlipModelSwapchain = false` ile
  aynı denemelerin hepsi açıldı (`AgentScripts/FlipModel.cs`).
- Bedeli: sınırsız benchmark modunda FPS düştü (Kat 7 593 → 186, en kötü Kat 3 512 → 154). Gerçek oyunda VSync/60 FPS
  sınırı olduğu için fark yok: 60 FPS, p99 16,8–17,1 ms. Sunum bilgisayarının çözünürlüğü bilinmediği için
  çökmemek tercih edildi.

**Son build (TheDescent_20261220_2248, 107 MB, 0 hata, 0 uyarı, flip-model kapalı)**

| Görüş (benchmark, Yüksek, 1920×1080, sınırsız) | 2240 (flip açık) | **2248 (flip kapalı)** |
|---|---|---|
| Kat 7 hücre | 593 FPS | 186 FPS |
| Kat 7 salon | 449 | 182 |
| Kat 5 sera / vanalar | 436 / 509 | 164 / 186 |
| Kat 4 jeneratör salonu | 467 | 165 |
| Kat 3 yemekhane | 512 | 154 |
| Kat 2 arşiv | 539 | 246 |
| Kat 1 temel | 555 | 279 |

- Gerçek ayarlar (2248): 1920×1080 pencerede 3 çalıştırma, 1280×720 pencere, 1920×1080 tam ekran. Hepsinde 60 FPS,
  GC 0 KB, GPU 1,5–2,5 ms. Player.log'da hata yok.
- Önceki build'ler (2144, 2240) silinmedi.

**Bilinen sınırlar**
- Kat 2 ve Kat 1 build'de elle baştan sona oynanmadı; editörde betikle test edildi. Oyunun tamamı tek seferde
  Kat 7'den Kat 1'e elle oynanmadı. Katlar, bir önceki katın test kaydından devam edilerek zincirleme test edildi.
- Kat 1'de Müdür bir ses ve bir konsol; yürüyen bir karakter değil.
- Merdiven çıkışı fizik kapsülüyle (CharacterController.Move) test edildi.
- Gamepad elle denenmedi.

## 22 Aralık 2026 — Elle oynama testi ve dört düzeltme

Oyun build'de (2248) elle oynandı. Önceki test betikleri `Interact()` metodunu doğrudan çağırdığı için mesafe ve görüş hattı
hatalarını görmüyordu.

| Hata | Neden | Çözüm |
|---|---|---|
| Kat 7'de zemin/duvarlar kayboluyor, ekran kararıyor (160 bakışın 99'u bozuk) | Pişirilmiş occlusion verisi | Occlusion culling kapatıldı, veri silindi |
| Kayıt Memuru'yla masanın önünden konuşulamıyor | Masanın çarpışma kutusu lambayla birlikte 1,65 m; göz 1,6 m | Kutu tezgâh yüksekliğinde (1,15 m) kesildi (Kat 7 ve 5) |
| Terminalde üst sıra rakamları yazmıyor | `Key` enum sırası 1..9, 0; kod 0..9 varsayıyordu | `KeypadUI.DigitKey` |
| Kat 6 kaseti, Kat 4 çizelgesi, Kat 3 fotoğrafı alınamıyor; Kat 7 kapı notu zor | Dolabın/masanın içinde ya da menzil dışında | Yerleri değiştirildi |

- Ölçüm (oyuncunun mesafe + görüş hattı kuralıyla): 71 nesnenin hepsi en az 15 noktadan kullanılabiliyor.
- Build `TheDescent_20261222_1405` (107 MB, 0 hata, 0 uyarı). Dört düzeltme bu build'de elle doğrulandı.
- Benchmark (Yüksek, 1920×1080, sınırsız), 2248 → 1405: Kat 7 hücre 186 → 196, salon 182 → 222, Kat 5 164/186 → 200/220,
  Kat 4 165 → 188, Kat 3 154 → 229, Kat 2 246 → 230, Kat 1 279 → 253 FPS. Tek ölçüm; en düşük değer 188 FPS.

**İkinci tur: kalan hatalar (build `TheDescent_20261222_1424`, 0 hata, 0 uyarı)**

| Hata | Çözüm |
|---|---|
| Duvar kenarında kamera kafanın içine giriyor | Kamera 1,0 m'den yakınsa gövde gizlenir, gölgesi kalır (1,2 m'de geri gelir). 28 noktada ölçüm: gövdenin görüşü kapattığı nokta 23 → 0; dururken titreme yok (en çok 0,5 cm) |
| Menülerde klavye seçimi görünmüyor / kayboluyor | `ButtonHighlight` + `MenuFocus`: her panel açılırken ve kapanırken seçim verilir; duraklatma, ayarlar, son ekranı dahil. Esc emeği geçenleri ve onay kutusunu kapatır |
| Kilitli diyalog seçeneği bulmacayı ele veriyor | Metin yerine "??? (bunu söylemek için bir ipucu eksik)" |
| Yön tarifleri var, yön göstergesi yok | Üstte pusula şeridi (`CompassUI`), açıklaması "Nasıl oynanır" kartında |
| Kat 5 vanalarının durumu belli değil | Vana başına yeşil/kırmızı lamba, yazıda (açık)/(kapalı) |
| Ters hücre numaraları, "KAYıT", çift form başlığı, eksik C tuşu, kilitliyken "Kat 5'e in" yazısı | Düzeltildi |

- Elle denendi: menüler, ayarlar, Kat 5 vanası, Kat 7 hücre/koridor/Memur, Kat 6 Teo. Asansör yazısı editörde betikle denendi.
- Benchmark (editör açıkken): en düşük Kat 3 yemekhane 165 FPS. Player.log'da hata yok.
- Denenmeyen: oyun kolu, menüde gerçek fare tıklaması, "Yüzey" sonu ve Kat 3–4 bulmacalarının bu build'de elle baştan sona oynanması.

## Her katta farklı düşman ve Animator (2026-12-22, build `TheDescent_20261222_1610`)

Hocanın isteği: düşman özellikleri her katta farklı olsun. `GuardAI` ortak beyin olarak kaldı; kata özgü kısımlar
`AI/Behaviours/` altında ayrı bileşenler. Yeni düşmanlar: Kat 7 Memur (kovalıyor), Kat 5 Budayıcı, Kat 1 Gölge.
Yeni davranışlar: Kat 4 onarım, Kat 3 sorgu, Kat 2 yol kesme. Kat 5 ve 1'e NavMesh eklendi.
`ProceduralHumanoidAnimator` yerine Animator (blend tree) ve `CharacterAnimator` geldi.

| Test sırasında bulunan hata | Çözüm |
|---|---|
| Gölge ışıklı alandan geçebiliyordu | Işıklı alanlar NavMesh'ten kesildi (en yakın 4,6 → 8 m) |
| Gölge oyuncunun hemen arkasında donuyordu (üçüncü şahıs kamera onu görüyordu) | Yalnızca oyuncunun önündeyse "bakılıyor" sayılıyor |
| Gölge 35 m öteden, karanlıkta bile donuyordu (elle oynarken bulundu) | Bakış yalnızca 16 m içinde sayılıyor |
| Gölge'ye karşı "[C] eğil" önerisi yanlıştı | Kendi ipucu: "ona dön ya da ışığa gir" |
| Memur'un verdiği süre konuşma açıkken doluyordu | Süre konuşma kapanınca başlıyor |

- Editörde, oyun modunda denendi: altı davranışın durum geçişleri, takılmadan geri dönüş; Kat 7, 5, 4, 2 ve 1 bulmacaları düşmanlar uyanıkken çözüldü (Kat 3 bulmacası bu turda yeniden oynatılmadı).
- Elle oynanan: Kat 1 (Gölge; yaklaşma, donma, geri püskürtme, yakalanma, kontrol noktasına dönüş), 1535 ve 1600 build'lerinde.
- Benchmark (1600, editör açıkken): en düşük Kat 4, 145 FPS. Player.log'da hata yok.
- Elle denenmeyen: Kat 2–5 ve 7 düşmanları build içinde, "Yüzey" sonu, oyun kolu.

## Görsel yenileme: gerçekçi karakterler, ışık, malzemeler (2026-12-22)

- **Işık:** Siyah duvarların nedeni ışık eksikliği değil, renk ayarındaki `LiftGammaGain` idi (ölçüm: efektsiz 0,185, efektli 0,003). Kaldırıldı,
  ortam ışığı ve pozlama yeniden ayarlandı. Karanlık piksel oranı katlarda %45–100'den %0–5'e, Kat 1'de %89'dan yaklaşık %12'ye indi; patlayan beyaz %0.
- **Karakterler:** Tek kukla model yerine 15 farklı insan (MakeHuman CC0 tabanı, Blender betikleri). 3 LOD, humanoid iskelet, göz kırpma, konuşurken çene.
- **Animasyon:** 13 klip; çoğu CMU mocap. 16 karakterde ölçüldü: yürürken ayak kayması 0,03–0,12 m/s, tabanın zemine batması en çok 2,6 cm.
- **Çevre:** 11 özgün PBR yüzey dokusu, metre ölçekli UV, yeniden modellenen yatak/sandalye/masa/dolap/sandık, 5 bitki, duvar kuşağı, süpürgelik, cam kayıtları.
- **Menü:** "Emeği geçenler" ekranı kaldırıldı. Kaynaklar README'de.

| Bulunan hata | Çözüm |
|---|---|
| Karakter kurulumu `LODGroup` eklerken çöküyordu | İçe aktarıcı adında `_LOD` geçen modele bileşeni kendisi ekliyor; var olan kullanılıyor |
| Dokular uzun duvarlarda uzuyordu | Kutu başına metre ölçekli UV'li mesh (`BoxMeshes.asset`) |
| Kapı kenarında boya kuşağı titriyordu | Kuşak duvardan her yönde 4 mm taşıyor |
| İki saç modelinin dosyasında AGPL3 yazıyordu | CC0 lisanslı saçlarla değiştirildi, dosyalar silindi |

- Editörde, oyun modunda: yedi katın düşman davranışları betikle denendi, hepsi geçti, hata kaydı yok. 71 etkileşim nesnesinin erişilebilirliği denetlendi.
- Kullanılmayan eski dosyalar bağımlılık denetiminden sonra silindi: `CH_Humanoid.fbx`, 9 `CH_*.anim`, 12 `M_Suit_*`, 4 `T_Concrete_*`. Sahnede kopuk bağ yok.
- **Son build:** `TheDescent_20261222_1730` (297 MB, 0 hata, 0 uyarı). Önceki sürüm 107 MB idi; fark karakter ve yüzey dokularından geliyor.
- **Tam oyun testi (editör, betikle, tek oturum):** Kat 7 → Kat 1 bütün bulmacalar, asansör yolculukları, kayıttan yükleme ve iki son ("Yüzey", "Kayıt 42"). Konsolda 0 hata, 0 uyarı.
- **Elle (build 1718):** menü, yeni oyun onayı, rehber kartı, yürüme, koşma, eğilme, kamera, duraklatma. Bulunan üç kusur 1730'da düzeltildi: kazak eteğinden pantolon görünmesi, hücrelerin karşısındaki siyah asansör duvarı, kopuk zemin derzleri.
- **Benchmark (1730, sınırsız, editör açıkken):** 138–207 FPS; 1610'da 156–241 idi. Gerçek ayarlarda 60 FPS sınırında sabit, GC 0 KB, Player.log'da hata yok.
- **Denenmeyen:** oyun kolu, baştan sona elle oynama, 1730'un elle oynanması (yalnızca ölçüm modları çalıştırıldı), başka bir bilgisayar.

## Sürüm 2.0: kapsamlı görsel, atmosfer ve oynanış geliştirmesi (2026-12-27)

Hikâye, katlar, ana bulmacalar ve iki son aynı. Yedek dallar: `backup/before-overhaul`, `backup/before-visual-upgrade`.

- **Modeller:** Blender betiğiyle 101 özgün eşya (`Tools/Blender/Props/make_kit.py`). Her kat kendi eşyası, zemini, ışığı ve tozuyla yeniden döşendi (`GameSceneBuilder.Dressing.cs`).
- **Oynanış:** her katta bir kasa ve gizli kayıt, 9 çıkarım (biri Müdür'e fazladan cevap açar), üç kademeli ipucu, avlu hoparlörü, arşiv radyosu, kırık cam.
- **Arayüz:** yeni defter, belge görüntüleyici, diyalog, odak halkası, son ekranında özet.
- **Ses:** kat ortamı, zemine göre adım, gerilim müziği ve kalp atışı.
- **Karakterler:** oyuncuya bakma (`Gaze`), Gölge'nin dumanı.

| Bulunan hata | Çözüm |
|---|---|
| Kat 6 ipucu yanlış yönü söylüyordu | Yön düzeltildi |
| Oyuncu buhar engelinin içindeyken duvardan dışarı itilebiliyordu (testte ışınlanınca oldu) | `CatchFall`: katın 3 m altına inen oyuncu kontrol noktasına döner |
| Müdür'e "biraz düşüneyim" deyince çıkarımla açılan cevap kayboluyordu | İkinci konuşmaya da eklendi |
| Açık ipucu kutusu defterin ve belgelerin üstünde kalıyordu (elle oynarken görüldü) | Defter, belge ya da menü açılınca gizleniyor |
| Radyo yazısı iki Avcı'nın geleceğini söylüyordu, yalnızca 30 m içindeki geliyor | Metinler düzeltildi |

**Test (editör, betikle):** yedi katın bulmacaları, asansör yolculukları, iki son, Müdür'ün yeni cevabı, yedi katın düşmanları; kasalar, defter ve ortam 42/42; radyo, gerilim ve düşme koruması 6/6; kasa ve çıkarımların kaydedilip yüklenmesi; beş sunum kaydı. Konsolda 0 hata, 0 uyarı.
Bu sınamalar tek oturumda değil, kat kat ve düzeltmeler arasında yapıldı; oyuncu bulmacalar arasında ışınlanarak taşındı.

**Elle (build 1852, Kat 7 başlangıcı):** menü, yeni oyun, kâğıt okuma, ipucu, defter, çekmece, koşma, duraklatma. Son build'de yalnızca ipucu kutusu düzeltmesi farklı.

**Build:** `TheDescent_20261227_1858` (370 MB, 0 hata, 0 uyarı). Gerçek ayarlarda (1852) 60 FPS, p99 17,1 ms, GC 0.

**Dayanıklılık (editör, 6 dakika, katlar arasında sürekli dolaşarak):** toplam bellek 699–723 MB arasında, nesne sayısı sabit (yaklaşık 32.000), 0 hata. Saatler süren oturum denenmedi.

**Denenmeyen:** oyun kolu, başka bilgisayar, baştan sona elle oynama.

## Yedi farklı düşman (2026-12-27)

Hocanın isteği: düşmanlar her katta farklı özellikte olsun, hepsi nöbetçi olmasın. Beş kattaki nöbetçi kaldırıldı,
yerlerine başka bir şeyi algılayan tehlikeler geldi. Kat 7 (Memur) ve Kat 1 (Gölge) kaldı, yakalama yazıları kendilerine özgü oldu.

| Kat | Önce | Şimdi | Algısı |
|---|---|---|---|
| 6 | Gözcü | **Göz** (rayda kamera robotu) | görüş |
| 5 | Budayıcı | **Sarmaşık** | topraktaki adım |
| 4 | Kazancı | **Akım** (elektrikli zemin) | ritim |
| 3 | Nöbetçi | **Muhbir ve sayım** | güven |
| 2 | iki Avcı | **Arşivci** (altı bacaklı kör yaratık) | ses |

- **Kod:** `AI/FloorThreat.cs`, `AI/Threats/`, `AI/Behaviours/ArchivistBehaviour.cs`, `Animation/CrawlerLegs.cs`, `Editor/GameSceneBuilder.Enemies.cs`.
- **Model ve ses:** 9 model (`make_kit.py`) ve 10 ses (`generate_audio_kit.py`) betiklerle üretildi; dışarıdan varlık yok.

| Bulunan hata | Çözüm |
|---|---|
| Bir katın tehlikesi komşu katta da göstergede görünüyordu (komşu katlar açık duruyor) | `CaptureManager` yalnız oyuncunun katını sayıyor |
| Radyonun menzili 30 m idi, tek kalan Arşivci 38 m uzakta olabiliyordu | Menzil 60 m, araştırma süresi 25 sn |

**Test (editör, betikle; `AgentScripts/EnemyTest.cs`, `make_story.py`):** yedi düşmanın fark etme, yakalama, kurtulma ve sıfırlanması sanal oyun
kolundan gelen gerçek girişle denendi. Hikâye Kat 7'den "Yüzey" sonuna bir oturumda oynatıldı; Kat 3'ün iki kararı ayrıca denendi.
Kasalar, defter, ortam 40/40; radyo, gerilim, düşme koruması 6/6. Oyuncu bulmacalar arasında ışınlanarak taşındı.

**Build:** `TheDescent_20261227_2049` (329 MB, 0 hata, 0 uyarı). Sınırsız benchmark, 8 görüş, tek tur: 144–229 FPS, GC 0 KB, Player.log'da hata yok.
**Elle (build 2049, yalnız Kat 4):** eski bir kayıt yüklendi, akımlı zeminde yüründü, üç kez çarpılıp yakalanma görüldü. Öbür katların düşmanları exe'de elle denenmedi.
Beş sunum kaydı editörde yeni sahneye hatasız yüklendi.
**Denenmeyen:** oyun kolunun kendisi, başka bilgisayar, baştan sona elle oynama. Hocaya gösterilecek video yeniden çekilmedi.

Artık sahnede kullanılmayan, silinmemiş dosyalar: `AmbushBehaviour`, `MechanicBehaviour`, `InformedGuard`, `HunterTeam` ve eski düşman modelleri.

## Karakter duruşu, kıyafet kenarları ve yeni video (2026-12-27)

- **Duruş:** `Tools/Blender/Characters/posture.py` klipleri yeniden üretir: ayakta dik duruş, kollar gövdeye yakın, parmaklar gevşek; yürüme, koşma, dönme ve konuşma da düzeltildi.
- **Kıyafet:** `clothes.py` kazak ve tişört eteğini düzgün bir halkaya oturtur, altta kalıp dışarı taşan pantolon ve bot parçalarını kaldırır (oyuncu, Mara, Teo, Kaan, Defne).
- **Gösterge:** uzun tehlike yazıları iki satıra bölünüp pusulayla çakışıyordu; alan genişletildi. Sarmaşık sayacı `|` karakteriyle çiziliyor.
- **Build:** `TheDescent_20261227_2118` (329 MB, 0 hata, 0 uyarı). FPS ölçümü bu build'de yinelenmedi, son ölçüm 2049'da.
- **Elle, exe'de:** yedi düşman da denendi. Yakalanma: Kat 7, 6, 5, 4, 2, 1. Kurtulma: Kat 5 (E ile) ve Kat 3 (sayıma yetişme). Son karar ve "Yüzey" sonu oynandı. Kat 6, 4 ve 2 build 2109'da, öbürleri 2118'de. Her kat hazır kayıttan başlatıldı.
- **Video:** `Builds/TheDescent_Oynanis.mp4`; beş ara sahne eski exe'den.
