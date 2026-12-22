# THE DESCENT

Yeraltında, yedi kat derinliğinde bir tesiste geçen, üçüncü şahıs kamerayla oynanan psikolojik gizem ve kaçış oyunu.
Belleği olmadan Kat 7'deki bir hücrede uyanırsın. Asansörle kat kat inersin. Her katta bir bulmaca, bir bekçi ve
gerçeğin bir parçası var. Kat 1'de son kararı verirsin. İki son var.

- **Motor:** Unity 6000.3.26f1 (6.3 LTS), URP, Cinemachine, AI Navigation, Input System, TextMeshPro
- **Platform:** Windows 64-bit
- **Süre:** baştan sona yaklaşık 60–90 dakika (oyuncuya göre değişir)
- **Dil:** Türkçe

## Çalıştırma

Hazır build: `Builds/Windows/TheDescent_20261222_1424/TheDescent.exe`
(Build klasörü git'e eklenmiyor. Başka bilgisayara götürmek için bu klasörün tamamı kopyalanmalı.)

Editörden: `Assets/_Project/Scenes/Game/Game.unity` sahnesini aç ve Play'e bas.
Sahne bir editör betiğiyle üretiliyor: **The Descent → Build Game Scene**.

## Kontroller

| Tuş | İşlev |
|---|---|
| WASD | yürü |
| Shift | koş (gürültülü) |
| C / Sol Ctrl | eğil (sessiz, gardiyanlar daha zor görür) |
| E | etkileşim / konuş |
| Tab | defter (toplanan ipuçları) |
| H | o anki hedef için ipucu |
| Esc | duraklat, ayarlar, ana menü |
| F3 | performans katmanı (FPS, CPU/GPU süresi, GC) |
| Fare | kamera |

Gamepad için de giriş eşlemeleri var (gamepad ile elle test edilmedi). Diyalog seçenekleri fareyle ya da 1–4 tuşlarıyla seçiliyor.

## Katlar ve çözüm rehberi (sunum için)

> Aşağıdaki bilgiler oyunu bitirmek için gerekenleri verir. Oyuncu bunları oyun içinde, ipuçlarından bulur.

| Kat | Mekân | Bekçi | Bulmaca ve çözüm | Açığa çıkan |
|---|---|---|---|---|
| 7 | Kayıt Katı | Kayıt Memuru (3 yanlış cevap oyunu bitirir) | Formu oku, Mara'yla konuş. Kayıt Memuru'na **"Ben Denek 41'im."** de. Sonra asansör kilidini aç. | Bu ilk iniş değil: 40 çentik var. |
| 6 | Gözetim | **Gözcü** (kör, sesle avlanır) | Kamera direklerindeki kodları topla. Terminale **K2 952, K3 207, K4 663** gir. K1 (418) bozuk ve alarm çaldırır. | Kameralar seni yıllardır izliyor. |
| 5 | Bahçe (revir, sera) | yok, baskıyı Dr. Selin Aras kurar | Basınç vanaları: **A, C, D açık, B kapalı**, sonra pompa. Yanlış hatta boru patlar. Hapı almak isteğe bağlı. | Anılar "budanıyor". |
| 4 | Makine | **Kazancı** (uğultuda sağır) | Ana şalteri indir, 30 sn içinde kazan dairesinde G3 kolunu çevir. Sonra ışıkları kapat, asansöre güç ver (6 birim). | Asansör döngüyle çalışıyor. |
| 3 | Koğuş | **Muhbir** + nöbetçi | Dört kanıtla muhbirin **Kaan** olduğunu bul. Sonra karar ver: teslim et ya da kurtar (tünelden kaç). | Mara seni tanıyor; tarih **14 Mart**. |
| 2 | Arşiv ve Güvenlik | iki **Avcı** (birbirini çağırır) | Erişim terminalinde üç aşama: **952** (kamera), **3142** (Kat 4 kapatma sırası), **1403** (14 Mart). Yanlış kod alarmı çaldırır ve kodu sıfırlar. | Program belgelerindeki el yazısı senin. |
| 1 | Temel | yok, Müdür'ün sesi | Kayıtları gözlem terminaline işle. Vanalar **A, C, D açık, B kapalı**, sonra şalterler **3-1-4-2** sırasıyla. Sonuç odasında Müdür'le yüzleş, son kararını ver. | Müdür sensin (Dr. Ilgaz Eren). |

### Sonlar
- **SON — YÜZEY (ana son):** Müdür'e "Döngüyü kırıyorum…" seçeneğiyle cevap ver, açılan merdivenden yüzeye çık.
- **SON — KAYIT 42 (alternatif son):** Yalnızca Kat 5'te hapı alan ya da Kat 3'te Kaan'ı teslim eden oyuncuya
  Müdür bir teklif sunar. Kabul edersen döngü sürer, Mara serbest kalır.

## Sunumda hızlı atlama: hazır kayıtlar

Oyunun tamamı uzun sürdüğü için `Docs/SunumKayitlari/` klasöründe hazır kayıtlar var. PowerShell'de:

```powershell
powershell -ExecutionPolicy Bypass -File Docs\SunumKayitlari\KayitYukle.ps1 kat1
```

Ardından oyunu aç ve **Devam et**'e bas. Seçenekler: `kat4`, `kat3`, `kat2`, `kat1`, `kat1_hap` (Kayıt 42 sonunu
görmek için). Aynı klasör build klasörünün içinde de var (`SunumKayitlari\KayitYukle.ps1 kat1`). Betik, var olan kaydı önce `save_slot1.json.yedek` olarak saklıyor.

## Klasörler

| Yol | İçerik |
|---|---|
| `Assets/_Project/Scripts` | 85 C# dosyası, yaklaşık 11.700 satır |
| `Assets/_Project/Scripts/Editor/GameSceneBuilder.cs` | Yedi katı, ışıkları, NavMesh'i ve arayüzü kuran sahne üreticisi |
| `Assets/_Project/Scripts/Editor/ContentFactory.cs` | Diyaloglar, ipuçları, katlar ve görev zincirleri (ScriptableObject) |
| `Assets/_Project/Art` | Blender modelleri (FBX), malzemeler, dokular |
| `Assets/_Project/Audio` | Python/numpy ile üretilmiş özgün sesler |
| `AgentScripts/` | Editörde çalışan otomatik oyun testleri (PlaytestF*.cs), build ve benchmark betikleri |
| `Docs/` | Tasarım belgesi, geliştirme günlüğü, teknik rapor, sunum notları |

## Belgeler
- `Docs/OYUN_TASARIMI.md`: hikâye ve kat tasarımları
- `Docs/TEKNIK_RAPOR.md`: mimari, sistemler, test ve performans sonuçları, bilinen sınırlar
- `Docs/DEVLOG.md`: aşama aşama geliştirme günlüğü
- `Docs/SUNUM_NOTLARI.md`: hocaya sunum için akış ve konuşma notları

## Varlıklar ve lisans
Bütün modeller Blender'da, bütün sesler Python ile bu proje için üretildi. Hazır oyun şablonu ya da kit
kullanılmadı. Unity paketleri (URP, Cinemachine, AI Navigation, Input System, TextMeshPro) Unity'nin kendi paketleri.
