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
