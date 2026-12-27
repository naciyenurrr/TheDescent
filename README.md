# THE DESCENT

Yeraltında, yedi kat derinliğinde bir tesiste geçen, üçüncü şahıs kamerayla oynanan psikolojik gizem ve kaçış oyunu.
Belleği olmadan Kat 7'deki bir hücrede uyanırsın. Asansörle kat kat inersin. Her katta bir bulmaca, farklı bir düşman ve
gerçeğin bir parçası var. Kat 1'de son kararı verirsin. İki son var.

- **Track:** 3D (CSE 4213 Final Project)
- **Motor:** Unity 6000.3.26f1 (6.3 LTS), URP, Cinemachine, AI Navigation, Input System, TextMeshPro
- **Platform:** Windows 64-bit
- **Süre:** baştan sona yaklaşık 60–90 dakika (oyuncuya göre değişir)
- **Dil:** Türkçe

## Çalıştırma

Hazır build: `Builds/Windows/TheDescent_20261227_2118/TheDescent.exe`
(Build klasörü git'e eklenmiyor. Başka bilgisayara götürmek için bu klasörün tamamı kopyalanmalı.)

Editörden: `Assets/_Project/Scenes/Game/Game.unity` sahnesini aç ve Play'e bas.
Sahne bir editör betiğiyle üretiliyor: **The Descent → Build Game Scene**.

## Kontroller

| Tuş | İşlev |
|---|---|
| WASD | yürü |
| Shift | koş (gürültülü) |
| Space | zıpla |
| C / Sol Ctrl | eğil (sessiz, toprağı daha az titretir) |
| E | etkileşim / konuş |
| Tab | defter: ipuçlarını oku, iki kanıtı bağlayıp çıkarım yap |
| H | ipucu; her basışta biraz daha açık (ipucu → yol tarifi → çözüm) |
| Esc | duraklat, ayarlar, ana menü |
| F3 | performans katmanı (FPS, CPU/GPU süresi, GC) |
| Fare | kamera |

Gamepad için de giriş eşlemeleri var (gamepad ile elle test edilmedi). Diyalog seçenekleri fareyle ya da 1–4 tuşlarıyla seçiliyor.

## Katlar ve çözüm rehberi (sunum için)

> Aşağıdaki bilgiler oyunu bitirmek için gerekenleri verir. Oyuncu bunları oyun içinde, ipuçlarından bulur.

| Kat | Mekân | Düşman | Bulmaca ve çözüm | Açığa çıkan |
|---|---|---|---|---|
| 7 | Kayıt Katı | **Kayıt Memuru** (yanlış cevapta masadan kalkıp seni hücrene götürür; 3 yanlış oyunu bitirir) | Formu oku, Mara'yla konuş. Kayıt Memuru'na **"Ben Denek 41'im."** de. Sonra asansör kilidini aç. | Bu ilk iniş değil: 40 çentik var. |
| 6 | Gözetim | **Göz** (tavandaki rayda gezen kamera robotu; sağır, yalnız ışık konisinde görür; yakalayınca avlu kapısını kilitler) | Kamera direklerindeki kodları topla. Terminale **K2 952, K3 207, K4 663** gir. K1 (418) bozuk ve alarm çaldırır. | Kameralar seni yıllardır izliyor. |
| 5 | Bahçe (revir, sera) | **Sarmaşık** (yerinden ayrılmayan bitki; topraktaki adımı hisseder, bacağa dolanır, buhardan çekilir) | Basınç vanaları: **A, C, D açık, B kapalı**, sonra pompa. Yanlış hatta boru patlar. Hapı almak isteğe bağlı. | Anılar "budanıyor". |
| 4 | Makine | **Akım** (metal zeminde ritimle yürüyen elektrik; çarpar ve geri atar; ana şalter inince kesilir) | Ana şalteri indir, 30 sn içinde kazan dairesinde G3 kolunu çevir. Sonra ışıkları kapat, asansöre güç ver (6 birim). | Asansör döngüyle çalışıyor. |
| 3 | Koğuş | **Muhbir** (kovalamaz; şüpheli hareketi görünce ihbar eder, sayım başlar; süre dolmadan 41 numaralı ranzana dön) | Dört kanıtla muhbirin **Kaan** olduğunu bul. Sonra karar ver: teslim et ya da kurtar (tünelden kaç). | Mara seni tanıyor; tarih **14 Mart**. |
| 2 | Arşiv ve Güvenlik | **Arşivci** (raflar arasında gezen kör yaratık; her sesi duyar, yakalarsa son belgeyi yerine geri koyar) | Erişim terminalinde üç aşama: **952** (kamera), **3142** (Kat 4 kapatma sırası), **1403** (14 Mart). Yanlış kod alarmı çaldırır ve kodu sıfırlar. | Program belgelerindeki el yazısı senin. |
| 1 | Temel | **Gölge** (ona dönükken durur, arkandan yaklaşır, ışığa giremez) | Kayıtları gözlem terminaline işle. Vanalar **A, C, D açık, B kapalı**, sonra şalterler **3-1-4-2** sırasıyla. Sonuç odasında Müdür'le yüzleş, son kararını ver. | Müdür sensin (Dr. Ilgaz Eren). |

### Sonlar
- **SON — YÜZEY (ana son):** Müdür'e "Döngüyü kırıyorum…" seçeneğiyle cevap ver, açılan merdivenden yüzeye çık.
- **SON — KAYIT 42 (alternatif son):** Yalnızca Kat 5'te hapı alan ya da Kat 3'te Kaan'ı teslim eden oyuncuya
  Müdür bir teklif sunar. Kabul edersen döngü sürer, Mara serbest kalır.

### İsteğe bağlı: kasalar ve çıkarımlar
Oyunu bitirmek için gerekmezler, hikâyeyi derinleştirirler. Son ekranında kaçının bulunduğu yazar.

- **Gizli kayıtlar:** Her katta sayı kilitli bir kasa var. Kilidin üstündeki bilmece, sayının hangi bilgilerden oluştuğunu söyler.
  Yanlış sayı ses çıkarır, üç yanlış kilidi 20 saniye sıkıştırır.
  Kodlar: Kat 7 **4140**, Kat 6 **814**, Kat 5 **4075**, Kat 4 **6331**, Kat 3 **173**, Kat 2 **3842**, Kat 1 **4117**.
- **Çıkarımlar:** Defterde birbirini tamamlayan iki ipucunu bağla (9 tane). Biri, *39. inişin bandı* ile *Kayıt 42 taslağı*,
  Müdür'ün teklifine fazladan bir cevap açar.
- **Düşmanı oyalama:** Kat 6 kontrol odasındaki işaret lambası Göz'ü uzak köşeye baktırır, Kat 2 arşivindeki radyo Arşivci'yi kendine çeker.

## Sunumda hızlı atlama: hazır kayıtlar

Oyunun tamamı uzun sürdüğü için `Docs/SunumKayitlari/` klasöründe hazır kayıtlar var. PowerShell'de:

```powershell
powershell -ExecutionPolicy Bypass -File Docs\SunumKayitlari\KayitYukle.ps1 kat1
```

Ardından oyunu aç ve **Devam et**'e bas. Seçenekler: `kat4`, `kat3`, `kat2`, `kat1`, `kat1_hap` (Kayıt 42 sonunu
görmek için). Aynı klasör build klasörünün içinde de var (`SunumKayitlari\KayitYukle.ps1 kat1`). Betik, var olan kaydı önce `save_slot1.json.yedek` olarak saklıyor.

## Rubrik eşleşmesi (3D track)

| Rubrik maddesi | Oyunda | Nerede | Eksik / sınır |
|---|---|---|---|
| NPC and enemy AI (25) | Her katta başka bir şeyi algılayan yedi düşman: bilgi, görüş, dokunma, zamanlama, güven, ses, bakış. Yürüyenler (Memur, Arşivci, Gölge) ve mahkûm Mara NavMesh üzerinde; ortak beyin 7 durumlu: bekle, devriye, araştır, ara, kovala, yakala, dön. Göz kendi durum makinesiyle (devriye, oyalanma, kilitleme, kör) rayda gezer: ışık konisi, mesafe ve Raycast ile görür. Muhbir görüş kontrolüyle ihbar eder. | `AI/GuardAI.cs`, `AI/Behaviours/`, `AI/FloorThreat.cs`, `AI/Threats/`, `AI/NoiseSystem.cs`, `Puzzles/WardWatch.cs` | Sarmaşık, Akım ve Sayım yürüyen karakter değil; NavMesh kullanmazlar. |
| Player control and camera (15) | Input System, CharacterController, hızlanma/frenleme, koşma, eğilme, zıplama; engelden kaçan Cinemachine kamera | `Player/PlayerController.cs`, `Camera/PlayerCameraRig.cs` | Gamepad elle denenmedi. |
| Core loop and game state (10) | Ana menü, duraklatma, oyun sonu, yeniden başlama, iki son, kayıt sistemi | `Core/GameStateManager.cs`, `UI/MainMenu.cs`, `UI/PauseMenu.cs` | İki son editörde betikle oynatıldı, elle oynanmadı. |
| Level and environment design (10) | Modüler parçalarla kurulmuş yedi farklı kat, yönlendiren ışıklar, kat başına NavMesh | `Editor/GameSceneBuilder.cs` | |
| 3D physics and interaction (8) | Trigger, katman ve Raycast; kapı, kol, vana, tuş takımı, toplanan ipuçları | `Interaction/`, `Puzzles/` | Fırlatılan nesne yok. |
| UI and HUD (7) | Olaylarla güncellenen HUD, pusula, tehdit göstergesi, kanıt bağlanan defter, belge görüntüleyici, klavyeyle gezilen menüler | `UI/` | Etkileşim yazısı ekranda, dünya uzayında değil. |
| Animation and visual feedback (8) | Animator: hıza bağlı bekle/yürü/koş blend tree, eğilme blend tree, yakalanma durumu; kollar için ayrı katman (konuş, tetikte, uzan). Buhar, alarm ışıkları, post-processing | `Animation/CharacterAnimator.cs`, `Editor/AnimatorFactory.cs`, `Art/Characters/Animation/AC_Humanoid.controller` | Kliplerin çoğu CMU hareket yakalama kaydı (Blender'da temizlendi); eğilme, teslim olma, tetikte durma ve uzanma pozları kodla üretildi. Dudak eşleme yok. |
| Audio (5) | Kat başına ortam sesi, zemine göre değişen adımlar, tehlikeye göre yükselen gerilim müziği ve kalp atışı, 3D makine sesleri, menüde dört ses ayarı | `Audio/` | |
| Code architecture (7) | Tek görevli bileşenler, ScriptableObject verileri, olaylar | `Assets/_Project/Scripts` | Sahne üreten editör betiği büyük (parçalara bölündü; editör kodu yaklaşık 5900 satır). |
| Build, stability and performance (5) | Windows build, `-benchmark` modu, F3 performans katmanı | `Docs/TEKNIK_RAPOR.md` | |

## Klasörler

| Yol | İçerik |
|---|---|
| `Assets/_Project/Scripts` | 112 C# dosyası, yaklaşık 14.700 satır |
| `Assets/_Project/Scripts/Editor/GameSceneBuilder.cs` | Yedi katı, ışıkları, NavMesh'i ve arayüzü kuran sahne üreticisi |
| `Assets/_Project/Scripts/Editor/ContentFactory.cs` | Diyaloglar, ipuçları, katlar ve görev zincirleri (ScriptableObject) |
| `Assets/_Project/Art` | Blender modelleri (FBX), malzemeler, dokular |
| `Assets/_Project/Audio` | Python/numpy ile üretilmiş özgün sesler |
| `Tools/` | Karakter, eşya, doku ve ses üreten Blender/Python betikleri |
| `AgentScripts/` | Editörde çalışan otomatik oyun testleri (PlaytestF*.cs), build ve benchmark betikleri |
| `Docs/` | Tasarım belgesi, geliştirme günlüğü, teknik rapor, sunum notları |

## Belgeler
- `Docs/OYUN_TASARIMI.md`: hikâye ve kat tasarımları
- `Docs/TEKNIK_RAPOR.md`: mimari, sistemler, test ve performans sonuçları, bilinen sınırlar
- `Docs/DEVLOG.md`: aşama aşama geliştirme günlüğü
- `Docs/SUNUM_NOTLARI.md`: hocaya sunum için akış ve konuşma notları
- `Docs/KOD_CALISMA_REHBERI.md`: düşman kodunu açıklamak için çalışma rehberi
- `Docs/VIDEO_PLANI.md`: 2–3 dakikalık oynanış videosunun planı

## Varlıklar ve lisans
Hazır oyun şablonu ya da kit kullanılmadı. Mekân, mobilya ve bitki modelleri Blender'da, duvar/zemin dokuları ve
bütün sesler Python ile bu proje için üretildi (`Tools/`). İnsanlar aşağıdaki açık lisanslı kaynaklardan yola çıkıyor:

| Kaynak | Ne için | Lisans |
|---|---|---|
| [MakeHuman](https://static.makehumancommunity.org/) temel insan modeli ve varlık paketleri (ten, saç, kaş, giysi, ayakkabı) | 15 karakterin gövdesi, yüzü ve kıyafetleri | CC0 1.0 |
| [MPFB 2.0.18](https://extensions.blender.org/add-ons/mpfb/) Blender eklentisi | Karakterleri Blender'da kurmak (oyunun içinde yok) | GPL (yalnızca araç; ürettiği modeller serbest) |
| [CMU Graphics Lab Motion Capture Database](http://mocap.cs.cmu.edu/) (BVH) | Yürüme, koşma, bekleme, konuşma, bakınma, dönme, oturma hareketleri | Serbest kullanım. The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217. |

Yüz ve vücut oranları, renkler, kıyafet seçimi, iskelete bağlama, LOD'lar ve hareketlerin temizlenip döngüye alınması
bu proje için betiklerle yapıldı (`Tools/Blender/Characters`). Eğilme, teslim olma, tetikte durma ve uzanma pozları özgün.
 Unity paketleri (URP, Cinemachine, AI Navigation, Input System, TextMeshPro) Unity'nin kendi paketleri.

- **Yazı tipi:** Liberation Sans (SIL Open Font License 1.1)
- **Yapay zekâ kullanımı:** Kod, hikâye metinleri, 3B modeller ve ses efektleri Claude (Anthropic) yardımıyla
  üretildi.
