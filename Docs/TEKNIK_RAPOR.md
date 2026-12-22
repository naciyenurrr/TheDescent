# THE DESCENT — Teknik Rapor (sürüm 1.0, 2026-12-20)

## 1. Özet
| | |
|---|---|
| Motor | Unity 6000.3.26f1 (6.3 LTS), Universal Render Pipeline |
| Paketler | Cinemachine, AI Navigation, Input System, TextMeshPro (Unity paketleri) |
| Platform | Windows 64-bit (Direct3D 11) |
| Kod | 97 C# dosyası, yaklaşık 13.000 satır (`Assets/_Project/Scripts`) |
| İçerik | 7 kat, 9 konuşan karakter (Müdür dahil), 7 düşman türü (her katta farklı), 7 bulmaca, 43 ipucu, 37 diyalog, 2 son |
| Varlıklar | 15 insan karakteri (MakeHuman CC0 tabanlı), 13 hareket klibi (çoğu CMU mocap), 24 eşya/bitki modeli ve 11 PBR yüzey dokusu (özgün, betikle), 33 ses (Python/numpy) |
| Son build | `Builds/Windows/TheDescent_20261222_1730` (297 MB) |

## 2. Mimari

### 2.1 Tek sahne, katlar komşuluğa göre açılıyor
- Bütün oyun tek sahnede: `Scenes/Game/Game.unity`. Katlar dikey olarak üst üste duruyor; aralarında 14 m var.
- `FloorManager` yalnızca bulunulan katı ve iki komşusunu etkin tutuyor. Asansör inerken bir sonraki kat zaten hazır,
  bu yüzden yükleme ekranı ve takılma yok.
- Toplam varlık boyutu küçük (yönetilen bellek 7–8 MB). Bu yüzden katları ayrı sahnelere bölmek (additive) gerekmedi.

### 2.2 Sahne kodla üretiliyor
- `Editor/GameSceneBuilder.cs`: yedi katın duvarlarını, ışıklarını, eşyalarını, gardiyanlarını, bulmacalarını,
  NavMesh'lerini ve arayüzü kuruyor (**The Descent → Build Game Scene**).
- `Editor/ContentFactory.cs`: diyalogları, ipuçlarını, kat verilerini ve görev zincirlerini ScriptableObject olarak üretiyor.
- `Editor/SceneOptimizer.cs`: statik işaretleme, gölge ayıklama. Occlusion culling bilerek kullanılmıyor (Kat 7'de görünen duvarları gizliyordu).
- Yararı: tasarımdaki bir değişiklik bütün sahneye tutarlı biçimde yansıyor ve sahne her an yeniden üretilebiliyor.

### 2.3 Olay ve bayrak tabanlı ilerleme
- `ProgressionManager`: oyunun bütün durumu adlandırılmış bayraklar (`F2_UNLOCKED`, `F5_TOOK_PILL`…) ve sayaçlardan oluşuyor.
- `ObjectiveManager`: her katın görev zinciri bayraklara bağlı. H tuşu o adımın ipucunu gösteriyor.
- `FlagReaction`, `FlagTriggerZone`, `FlagEndingTrigger`: kapılar, kollar ve sonlar bayraklara tepki veriyor.
  Kayıttan yüklenince aynı tepkiler animasyonsuz uygulanıyor.
- Katlar arası bağlantılar da bayraklarla kuruluyor: Kat 5'teki hap ve Kat 3'teki teslim kararı, Kat 1'deki sonu belirliyor.

### 2.4 Diyalog
- `DialogueData` (ScriptableObject): düğümler, seçenekler, koşullar (gerekli ipucu, gerekli ya da yasak bayrak),
  eylemler (bayrak koy, ipucu ver, olay yayınla).
- `NPCDialogue`: koşullu diyalog listesi; koşulu sağlanan ilk diyalog oynatılıyor. Örnek: Müdür'ün 6 sürümü.

### 2.5 Gardiyan yapay zekâsı (`AI/GuardAI.cs`, `GuardConfig`)
- Durum makinesi: Devriye → Bekleme → Araştırma → Arama → Kovalama → Yakalama → Dönüş.
- Görüş: mesafe, açı ve iki ışınla görüş hattı. Eğilmek görüş mesafesini azaltıyor.
- Duyma: `NoiseSystem`. Adım, koşu, iniş, alarm gibi olaylar yarıçaplı ses yayıyor.
- Telsiz: kovalamaya başlayan gardiyan, çevresindeki gardiyanları çağırıyor (`ReceiveAlert`).
- Her düşman türünün ayarları bir asset (`GuardConfig`), kendine özgü davranışı ayrı bir bileşen (`AI/Behaviours/`).
  `GuardAI` her düşünmede önce bu bileşene soruyor: `Think` true dönerse karar onundur, false dönerse ortak mantık sürer.

  | Kat | Düşman | Bileşen | Kendine özgü durumlar |
  |---|---|---|---|
  | 7 | Kayıt Memuru | `RegistrarBehaviour` | Post (masa başı); yanlış cevapta Chase |
  | 6 | Gözcü | yok (yalnızca ayar) | kör, sesle avlanır |
  | 5 | Budayıcı | `AmbushBehaviour` | Ambush, Flee (buhardan) |
  | 4 | Kazancı | `MechanicBehaviour` | Repair |
  | 3 | Nöbetçi | `InformedGuard` | Question |
  | 2 | Avcılar | `HunterTeam` | CutOff |
  | 1 | Gölge | `StalkerBehaviour` | Stalk, Frozen, Flee |
- Düşünme sıklığı mesafeye göre değişiyor (saniyede 10/4/2) ve bellek ayırmıyor.
- Yakalanmak oyunu bitirmiyor: `CaptureManager` oyuncuyu son kontrol noktasına döndürüyor, ilerleme korunuyor.

### 2.6 Bulmacalar (`Puzzles/`)
| Kat | Sınıflar | Mantık |
|---|---|---|
| 7 | `GuardianChallenge` | Kimlik sorusu. İpucu (form) olmadan doğru seçenek kapalı. 3 yanlış cevap oyunu bitirir. |
| 6 | `CameraLoopTerminal`, `KeypadUI` | Kamera kodları; bozuk kameranın kodu alarm. |
| 5 | `Valve`, `ValveManifold`, `PumpLever`, `SteamCloud` | Basınç hattı. Yanlışta patlama, buhar, gürültü. |
| 4 | `PowerGrid`, `PowerSwitch`, `MainBreaker`, `GeneratorCrank` | Kapasite yönetimi, aşırı yükte sigorta, boş hatta senkron. |
| 3 | `WardWatch`, `WardWitness`, `SuspiciousSearch` | Çıkarım + güven puanı + tanıkların bakışı. |
| 2 | `AccessCodeTerminal` (`IKeypadTerminal`) | Önceki katların bilgisini birleştiren 3 aşamalı kod. |
| 1 | `RecordTerminal`, `ShutdownSequence`, `ShutdownValve`, `ShutdownBreaker` | Kayıt işleme, basınç + güç sırası, karar. |

`IKeypadTerminal` arayüzü sayesinde aynı tuş takımı arayüzü hem Kat 6'da hem Kat 2'de kullanılıyor.

### 2.7 Kayıt sistemi (`Core/SaveManager.cs`)
- Tek yuva, JSON: `%USERPROFILE%\AppData\LocalLow\TheDescent\The Descent\save_slot1.json`.
- Bayraklar, sayaçlar, ipuçları, kat, hedef, oyun süresi, yakalanma sayısı kaydediliyor.
- Otomatik kayıt: önemli olaylarda ve kata varışta. Asansör hareketindeyken, yakalanırken ve menüdeyken kayıt alınmıyor.
- Yazma önce geçici dosyaya yapılıyor ve `.bak` yedeği tutuluyor; bozuk kayıt menüde hata olarak gösteriliyor.

### 2.8 Arayüz ve ses
- Ana menü (Yeni oyun / Devam et / Ayarlar / Çıkış), duraklatma menüsü, ayarlar (grafik + ses),
  defter (Tab), inceleme paneli, tuş takımı, tehdit göstergesi, açılış rehberi, son ekranları.
- `AudioSettingsManager`: ana, müzik, efekt ve ortam ses düzeyleri.
- Sesler `numpy` ile sentezlendi (uğultu, alarm, vana, pompa, şalter, adım vb.).

## 3. Performans

### 3.1 Uygulanan optimizasyonlar
- VSync + 60 FPS sınırı (144 Hz ekranda da sınır geçerli).
- `LightBudget`: kameradan uzak ışıkları kapatıyor, yalnızca en yakın N spot ışık gölge düşürüyor. Point light gölgesi yok.
- Statik birleştirme, gölge düşüren nesnelerin ayıklanması (443 → 191), kamera uzak düzlemi 120 m.
- 4 kalite seviyesi (Düşük/Orta/Yüksek/Ultra). SSAO yarım çözünürlükte, Düşük/Orta'da kapalı.
- Her karede bellek ayırmayan HUD ve AI (GC 0 KB/kare, build'de ölçüldü).

### 3.2 Ölçümler (build 1730; RTX 4060 Laptop, i7-13700H)
| Ölçüm | Sonuç |
|---|---|
| Gerçek ayarlarda FPS (tam ekran, Kat 7) | **60 FPS** (sınır), p99 17,0 ms |
| GC ayırma | **0 KB** (hiçbir karede ayırma yok) |
| GPU süresi / kare (60 FPS'te) | 5,8 ms |
| Sınırsız benchmark, 8 görüş | 138–207 FPS; en ağırı Kat 7 salonu, 138 FPS (7,2 ms) |
| Görsel yenilemeden önce (build 1610), aynı ölçüm | 156–241 FPS |
| Yönetilen bellek | 7 MB |
| Player.log | hata yok |

Ölçüm yöntemi: `TheDescent.exe -benchmark` her kattan sabit görüşlerde sınırsız FPS ölçüyor (`benchmark.txt`).
`TheDescent.exe -perflog` gerçek ayarlarla 6 sn ölçüyor (`perflog.txt`). İkisi de `PerformanceMonitor.cs` içinde.

### 3.3 Flip-model takas zinciri kararı
Flip-model açıkken build 1920×1080 ve 2560×1440 dışındaki pencere boyutlarında D3D "device removed" hatasıyla çöküyordu.
Sorun D3D11, D3D12 ve Vulkan'da da vardı. Bu makinede ekran Intel, oyun NVIDIA GPU'sunda çalışıyor.
`useFlipModelSwapchain` kapatılınca 1280×720, 1366×768 ve 1600×900 açıldı. Bedeli, sınırsız benchmark FPS'inin düşmesi
(örneğin 593 → 186). 60 FPS sınırıyla oynarken fark yok. Kararlılık tercih edildi.

## 4. Test yöntemi
- Her kat için editörde çalışan bir test betiği var: `AgentScripts/PlaytestF*.cs`. Betik, oyunu Play modunda gerçek
  bileşenler üzerinden oynatıyor: oyuncuyu taşıyor, etkileşime giriyor, yalnızca o an görünen diyalog seçeneklerini
  seçiyor, kod giriyor, asansörü çağırıyor. Sonra bayrakları, hedefleri, gardiyan durumlarını ve kapı konumlarını okuyor.
- Her kat, bir önceki katın test kaydından devam edilerek test edildi (`AgentScripts/SaveTest.cs continue`).
- Her katta kayıttan yükleme ayrıca test edildi: kapılar, kollar, vanalar ve bulmaca durumları geri geliyor.
- Görsel kontrol: her kattan ekran görüntüleri alınıp tek tek incelendi. Bulunan sorunlar (ters okunan yazılar, duvar
  içinde kalan kollar, karanlık odalar, ters sıralı vanalar) düzeltildi.
- Build kontrolü: `-benchmark`, `-perflog` ve Player.log.
- Ayrıntılı test tabloları: `Docs/DEVLOG.md`.

## 5. Bilinen sınırlar (dürüst durum)
- Oyun, Kat 7'den Kat 1'e **tek seferde elle** oynanmadı. Editörde betikle tek oturumda baştan sona
  oynatıldı ve iki sona da ulaşıldı (oyuncu bulmacalar arasında ışınlanarak taşındı). Build'de elle yalnızca menü ve Kat 7 başlangıcı denendi.
- Mahkûmlar yürümüyor; olduğu yerde duruyor, etrafa bakınıyor ve konuşuyor. Oturma klibi hazır ama oyunda henüz kullanılmıyor.
- Konuşurken çene oynuyor ama dudaklar sözcüklerle eşleşmiyor (ses kaydı da yok).
- Kat 1'deki Müdür bir ses ve konsol, yürüyen bir karakter değil.
- Gamepad eşlemeleri var ama elle denenmedi.
- Işıklar gerçek zamanlı. Pişirilmiş ışık (lightmap) yapılmadı.
