# Kod çalışma rehberi

Rubrik: açıklayamadığın özellik 0 puan. Önce kodu oku, sonra cevaba bakmadan soruları yanıtla.

## 1. Genel akış (`AI/GuardAI.cs`)
Saniyede 2–10 kez iki iş yapılır (oyuncu yakınsa daha sık):
1. **`Perceive`**: Oyuncuyu görüyor muyum? Şüpheyi artır ya da azalt.
2. **`Think`**: Şüpheye, sese ve bulunduğum duruma göre ne yapacağıma karar ver.

| Durum | Ne yapar | Nasıl çıkar |
|---|---|---|
| Idle | Olduğu yerde bekler | Süre dolar → Patrol |
| Patrol | Noktalar arasında gezer | Ses ya da görüntü → Investigate |
| Investigate | Şüpheli noktaya gider | Varır → Search; 25 sn'de varamaz → Return |
| Search | Çevrede rastgele noktalara bakar | Süre dolar → Return |
| Chase | Oyuncuyu kovalar | Yaklaşır → Capture; izini kaybeder → Search |
| Capture | Oyuncuyu yakalar | Oyuncu geri dönünce sıfırlanır → Patrol |
| Return | En yakın devriye noktasına döner | Varır → Patrol |

Şüphe 1 olduğunda, Chase ve Capture dışındaki her durumdan Chase'e geçilir.

## 2. Algı
- **Görüş (`CanSee`)**: önce mesafe, sonra açı (görüş konisi), en son Raycast. Göğse giden ışın engellenirse başa da bakılır.
- **Duyma (`OnNoiseHeard`)**: `NoiseSystem.Emit` sesin yarıçapındaki dinleyicilere haber verir. Yakın ses daha yüksektir. Duvarlar hesaba katılmaz.
- **Haberleşme (`EnterChase` → `ReceiveAlert`)**: kovalayan gardiyan aynı kattaki, `alertRadius` içindeki diğerlerini çağırır.

## 3. Her katın düşmanı
**Fikir:** iki aile var, ortak noktaları `CaptureManager`.
- **Yürüyenler** (`AI/Behaviours/`): ortak beyin `GuardAI`, kata özgü kısım küçük bir `GuardBehaviour`. `GuardAI` her düşünmede önce
  bileşene sorar: `Think` **true** dönerse "kararı ben verdim", **false** dönerse "normal devam et". Yakalayınca `OnPlayerTaken` çağrılır.
- **Yürümeyenler** (`AI/Threats/`): `FloorThreat`'ten türer. Her biri kendi algısını yazar; dışarıya yalnızca `Level` (0–1), `Label`, `Hint` verir.
  Yakalayınca `CaptureManager.Take("yazı")` çağırır.

| Kat | Düşman | Dosya | Algısı | Yakalarsa |
|---|---|---|---|---|
| 7 | Kayıt Memuru | `RegistrarBehaviour` | bilgi: yanlış cevaba kadar zararsız | hücre kapısına dönüş; 3 yanlışta oyun biter |
| 6 | Göz | `WatchingEye`, `EyeDecoy` | görüş: yalnız ışık konisi, duymaz | avlu kapısı iner; kırmızı ışıkta 2,6 sn kalırsan yakalanırsın |
| 5 | Sarmaşık | `CreepingVine` | dokunma: topraktaki adım | bacağa dolanır; 6 sn içinde 9 kez E |
| 4 | Akım | `LiveFloor` | zamanlama: algısı yok, ritmi var | çarpar, geri atar; arka arkaya üçüncüde yakalanırsın |
| 3 | Muhbir ve sayım | `WardWatch`, `RollCall` | güven: Muhbir seni karıştırırken görürse | sayım; süre dolmadan ranzaya dön |
| 2 | Arşivci | `ArchivistBehaviour`, `CrawlerLegs` | ses: kör, her sesi duyar | son belge rafına döner, yeniden okuman gerekir |
| 1 | Gölge | `StalkerBehaviour` | bakış: bakınca durur | karanlık çöker, başa dönersin |

**Durum geçişleri**
- **Memur:** Post → (yanlış cevap, konuşma kapandıktan 2,5 sn sonra) Chase → Capture; seni kaybederse Search → Return → Post. En çok 20 sn kovalar.
- **Göz:** Patrol → (1,1 sn ışıkta kalırsan) Lockdown → 14 sn görmezse Patrol. İşaret lambası: Decoyed. Kameralar döngüye girince: Blind.
- **Sarmaşık:** toprakta koşarken 1,8 sn'de, yürürken 5 sn'de, eğilirken 15 sn'de dolar; taş yolda ve dururken boşalır. Buhardan sonra 20 sn saklanır.
- **Akım:** zemin 8 şerit. `StateOf(şerit)` zamandan hesaplanır: her üçüncü şerit canlı, sıradaki sarı yanar. Vuruş 1,3 sn. Siyah paspaslar yalıtır.
- **Sayım:** ilki 24 sn, her seferinde 3 sn kısalır, en az 15 sn. Muhbir hakkında karar verilince (`F3_DECIDED`) biter.
- **Arşivci:** ortak beynin durumları. `viewDistance = 0`; 1,6 m içinde seni hisseder. Bacakları iki kemikli IK ile basar (`CrawlerLegs`).
- **Gölge:** Idle → (kayıtlar işlenir) Stalk ↔ Frozen → Flee → Stalk. Yakalama mesafesi 1,2 m.

**Komşu katlar neden karışmıyor?** Asansörde takılma olmasın diye bir alt ve bir üst kat da açık durur. `CaptureManager`
yalnızca oyuncunun katındaki tehlikeleri sayar (`FloorThreat.SameFloor`), geride kalanı sıfırlar.

**Gölge bakıldığını nasıl anlıyor? (`PlayerLooksAtMe`)** Dört şart: 16 m içinde mi, oyuncunun önünde mi, kameranın
görüntüsünde mi (`WorldToViewportPoint`, 0–1 arası), arada duvar yok mu (`Linecast`).
**Işığa neden giremiyor?** O alanlar NavMesh'ten kesildi (`NavMeshModifierVolume`, Not Walkable). Yol bulma oradan geçemez.

## 4. Animasyon (`Animation/CharacterAnimator.cs`)
- Karakterin gerçek hızı ölçülür ve Animator'daki `Speed` değerine yazılır.
- **Blend tree** bu hıza göre dört klibi karıştırır: bekle (0), yavaş yürü (0,95 m/s), yürü (1,40), koş (3,31). Eğilmenin ayrı blend tree'si var.
- **Ayak kayması olmasın diye** hız, karakterin boyuna bölünür (`StrideScale`); koşu klibinden hızlı gidiliyorsa klip hızlandırılır (`Rate`).
- Kollar için ikinci bir katman: konuşma, tetikte durma, uzanma. `AM_UpperBody` maskesi sayesinde bacaklar yürürken kollar başka şey yapabilir.
- Olduğu yerde dönme (`Turn`) ve uzun süre durunca etrafa bakınma (`LookAround`) ayrı durumlardır.
- **Humanoid iskelet:** 15 karakterin boyu farklı ama kemikleri aynı şemaya bağlı. Bu yüzden 13 klip hepsinde çalışır (retargeting).
- `FaceAnimator.cs`: göz kırpma ve konuşurken çene.
- Hareketler CMU hareket yakalama kayıtlarından Blender'da temizlendi (`Tools/Blender/Characters/anim.py`). Modelleri Unity'ye `Editor/CharacterFactory.cs`,
  Animator'ı `Editor/AnimatorFactory.cs` kurar. Controller: `Art/Characters/Animation/AC_Humanoid.controller` (Animator penceresinde aç, bak).

## 5. Sürüm 2.0 ile gelen sistemler
| Sistem | Dosya | Nasıl çalışır |
|---|---|---|
| Çıkarım | `Inventory/DeductionManager.cs`, `DeductionData.cs` | Her çıkarım iki ipucu ve bir bayraktır. Defterde iki ipucu seçilince `TryLink` listede bu çifti arar (sıra önemli değil), bulursa bayrağı koyar. Bayrak olduğu için kayıt sistemi ek kod istemez. |
| Kasa | `Puzzles/CodeLock.cs` | `IKeypadTerminal` arayüzünü kullanır, yani Kat 6 ve 2'deki tuş takımının aynısı açılır. Yanlışta `NoiseSystem.Emit` ile ses çıkarır (Kat 2'de Arşivci duyabilir), üç yanlışta 20 sn kilitlenir. |
| Üç kademeli ipucu | `Core/FloorData.cs`, `UI/TutorialGuide.cs` | Her hedefin üç metni var: `softHint`, `hint`, `solution`. H her basışta bir sonrakini gösterir, hedef değişince başa döner. |
| Bakış | `Animation/Gaze.cs` | Saniyede 4 kez bakar: oyuncu 5 m içindeyse hedef verir. Kafayı çeviren `CharacterAnimator`. |
| Kat ortamı | `Audio/FloorAmbience.cs` | İki ses kaynağı arasında çapraz geçiş; arada rastgele yönden uzak bir ses. |
| Zemine göre adım | `Audio/SurfaceAudio.cs` | Ayağın altına kısa bir Raycast; malzemenin adından zemin türü. Sonuç collider başına saklanır. |
| Gerilim | `Audio/TensionAudio.cs` | `Danger` (0–1) = düşmanın tehlike düzeyi ya da yakınlığı, büyük olan. Müzik, kalp atışı ve kırmızı kenar bu tek değere bağlı. |
| Düşme koruması | `AI/CaptureManager.cs`, `CatchFall` | Oyuncu katın 3 m altına inerse kontrol noktasına döner. |

## 6. Kendini sına
1. Gardiyan neden her karede düşünmüyor?
2. Neden önce mesafe, en son Raycast kontrol ediliyor?
3. Eğilmek hangi iki değeri etkiliyor?
4. Arşivci kör olduğu halde seni nasıl yakalıyor?
5. Ayarlar neden kodda değil de ScriptableObject'te?
6. Yakalandıktan hemen sonra neden tekrar yakalanmıyorsun?
7. Yeni bir düşman eklemek isteseydin hangi dosyalara dokunurdun?
8. `Think` neden true/false döndürüyor?
9. Göz'ün seni görmesi için hangi üç şart gerekir?
10. Gölge ile diğer düşmanların görüşü arasındaki temel fark ne?
11. Akım neden ana şalter inince duruyor?
12. Blend tree ne işe yarıyor, `Speed` nereden geliyor?
13. Çıkarımlar neden ayrıca kaydedilmiyor?
14. Kasa ile Kat 6 terminali aynı tuş takımını nasıl paylaşıyor?
15. Adım sesi için her adımda malzeme aranmasını ne önlüyor?

<details><summary>Cevaplar</summary>

1. Performans için. NavMeshAgent arada hareketi sürdürdüğü için fark edilmez.
2. Raycast daha pahalıdır; ucuz kontroller gereksiz ışını önler.
3. Görülme mesafesi (`crouchVisibility`) ve şüphenin dolma hızı (0,6 katı). Eğilerek yürümek ayrıca daha sessizdir.
4. Sesle yerini bulur, 1,6 m içindeyken seni hisseder (`peripheralDistance`).
5. Aynı kodla farklı düşmanlar yapılır ve değerler Inspector'dan değişir.
6. `CaptureManager.GraceUntil` süresince görmez ve duymaz; ayrıca en uzak devriye noktasından başlar.
7. Yürüyen bir düşmansa `GuardBehaviour`'dan türeyen bir sınıf ve bir `GuardConfig`. Yürümüyorsa `FloorThreat`'ten türeyen bir sınıf: `Level`, `Label`, `Hint` ve `ResetThreat` yazılır; HUD, müzik ve yakalanma kendiliğinden çalışır.
8. Kararı kimin verdiğini söyler: true ise ortak mantık atlanır, false ise görme/kovalama kodu tekrar yazılmadan kullanılır.
9. Menzil içinde olman, ışık konisinin (yarı açısı 15°) içinde olman ve arada duvar olmaması (Raycast).
10. Göz'de düşmanın ışık konisi, Gölge'de oyuncunun kamerası önemlidir.
11. `LiveFloor.Charged`, `PowerGrid.Capacity` değerine bakar. Hat boşsa kapasite 0 olur, zemin ölüdür. Bulmaca ile düşman aynı veriyi kullanır.
12. Klipler arasında ani geçiş yerine yumuşak karışım verir. Hız, konum farkı / süre ile her karede ölçülür.
13. Çözülen çıkarım bir ilerleme bayrağıdır; kayıt sistemi bütün bayrakları zaten yazıyor.
14. İkisi de `IKeypadTerminal` arayüzünü uyguluyor. `KeypadUI` karşısındakinin ne olduğunu bilmez, yalnızca `Submit` çağırır.
15. Sonuç bir sözlükte (`Dictionary<Collider, FloorSurface>`) saklanır.
</details>
