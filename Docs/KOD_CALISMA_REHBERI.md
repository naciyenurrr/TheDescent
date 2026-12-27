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
| Investigate | Şüpheli noktaya gider | Varır → Search; 15 sn'de varamaz → Return |
| Search | Çevrede rastgele noktalara bakar | Süre dolar → Return |
| Chase | Oyuncuyu kovalar | Yaklaşır → Capture; izini kaybeder → Search |
| Capture | Oyuncuyu yakalar | Oyuncu geri dönünce sıfırlanır → Patrol |
| Return | En yakın devriye noktasına döner | Varır → Patrol |

Şüphe 1 olduğunda, Chase ve Capture dışındaki her durumdan Chase'e geçilir.

## 2. Algı
- **Görüş (`CanSee`)**: önce mesafe, sonra açı (görüş konisi), en son Raycast. Göğse giden ışın engellenirse başa da bakılır.
- **Duyma (`OnNoiseHeard`)**: `NoiseSystem.Emit` sesin yarıçapındaki dinleyicilere haber verir. Yakın ses daha yüksektir. Duvarlar hesaba katılmaz.
- **Haberleşme (`EnterChase` → `ReceiveAlert`)**: kovalayan gardiyan aynı kattaki, `alertRadius` içindeki diğerlerini çağırır.

## 3. Her katın düşmanı (`AI/Behaviours/`)
**Fikir:** ortak beyin `GuardAI`, kata özgü kısım küçük bir bileşen (`GuardBehaviour`). `GuardAI` her düşünmede önce
bileşene sorar: `Think` **true** dönerse "kararı ben verdim", **false** dönerse "normal gardiyan gibi devam et".
Alarm ya da çağrı gelince `OnAlert`, oyuncu yakalanıp geri dönünce `OnGuardReset` çağrılır.

| Kat | Düşman | Kendi durumları | Tek cümleyle |
|---|---|---|---|
| 7 | Kayıt Memuru (`RegistrarBehaviour`) | Post | Yanlış cevaba kadar kör ve sağır; sonra 2,5 sn verip kovalar. |
| 6 | Gözcü (yalnızca `GuardConfig`) | — | `viewDistance = 0`: görmez, sesle avlanır. |
| 5 | Budayıcı (`AmbushBehaviour`) | Ambush, Flee | Devriye gezmez, saklanır; yaklaşana saldırır, buhardan kaçar. |
| 4 | Kazancı (`MechanicBehaviour`) | Repair | Işıklar 6 sn kapalı kalırsa panele gidip 4 sn'de açar. |
| 3 | Nöbetçi (`InformedGuard`) | Question | İhbar yerinde seni bulamazsa Muhbir'e sorar; o seni görüyorsa gösterir. |
| 2 | Avcılar (`HunterTeam`) | CutOff | Gören kovalar, çağrılan tek çıkışı tutar. |
| 1 | Gölge (`StalkerBehaviour`) | Stalk, Frozen, Flee | Bakınca donar, bakmayınca yaklaşır, 4 sn bakınca kaçar. |

**Durum geçişleri**
- **Memur:** Post → (yanlış cevap, konuşma kapandıktan 2,5 sn sonra) Chase → Capture; seni kaybederse Search → Return → Post. En çok 20 sn kovalar.
- **Budayıcı:** Ambush → (yakında görür ya da ses duyar) Chase/Investigate → bitince başka saklanma yerinde Ambush. Buhar 10 m içindeyse Flee. Seradan çıkarsan bırakır. Selin'le konuşana kadar uyur (`F5_MET_SELIN`).
- **Kazancı:** Patrol → (karanlık) Repair → Return → Patrol. Onarırken seni görür ya da duyarsa işi bırakır. Asansör çalışınca elektriğe dokunmaz, yoksa bulmacayı bozardı.
- **Nöbetçi:** Investigate → Search → (5 sn) Question → Muhbir seni görüyorsa Investigate, görmüyorsa Return. İhbar başına bir kez sorar. Muhbir'e karar verilince (`F3_DECIDED`) bu yolu kapanır.
- **Avcılar:** eşi kovalarken CutOff; kovalama bitince 8 sn daha bekler → Return. Terminal alarmında (çağıran yok, `caller == null`) ikisi de alarma gider.
- **Gölge:** Idle → (kayıtlar işlenir) Stalk ↔ Frozen → Flee → Stalk. Yakalama mesafesi 1,2 m.

**Gölge bakıldığını nasıl anlıyor? (`PlayerLooksAtMe`)** Dört şart: 16 m içinde mi, oyuncunun önünde mi, kameranın
görüntüsünde mi (`WorldToViewportPoint`, 0–1 arası), arada duvar yok mu (`Linecast`).
**Işığa neden giremiyor?** O alanlar NavMesh'ten kesildi (`NavMeshModifierVolume`, Not Walkable). Yol bulma oradan geçemez.

**`GuardConfig` farkları:** Kazancı uğultuda ayak sesini zor duyar, karanlıkta az görür (`PowerGrid`). Nöbetçi'nin görüşü
normalde %25, ihbar gelince 25 sn tamdır (`WardWatch`). Avcıların çağrı menzili 45 m (`alertRadius`).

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
| Kasa | `Puzzles/CodeLock.cs` | `IKeypadTerminal` arayüzünü kullanır, yani Kat 6 ve 2'deki tuş takımının aynısı açılır. Yanlışta `NoiseSystem.Emit` ile ses çıkarır (bekçi duyabilir), üç yanlışta 20 sn kilitlenir. |
| Üç kademeli ipucu | `Core/FloorData.cs`, `UI/TutorialGuide.cs` | Her hedefin üç metni var: `softHint`, `hint`, `solution`. H her basışta bir sonrakini gösterir, hedef değişince başa döner. |
| Bakış | `Animation/Gaze.cs` | Saniyede 4 kez bakar: oyuncu 5 m içindeyse hedef verir. Kafayı çeviren `CharacterAnimator`. |
| Kat ortamı | `Audio/FloorAmbience.cs` | İki ses kaynağı arasında çapraz geçiş; arada rastgele yönden uzak bir ses. |
| Zemine göre adım | `Audio/SurfaceAudio.cs` | Ayağın altına kısa bir Raycast; malzemenin adından zemin türü. Sonuç collider başına saklanır. |
| Gerilim | `Audio/TensionAudio.cs` | `Danger` (0–1) = şüphe ya da bekçinin yakınlığı, büyük olan. Müzik, kalp atışı ve kırmızı kenar bu tek değere bağlı. |
| Düşme koruması | `AI/CaptureManager.cs`, `CatchFall` | Oyuncu katın 3 m altına inerse kontrol noktasına döner. |

## 6. Kendini sına
1. Gardiyan neden her karede düşünmüyor?
2. Neden önce mesafe, en son Raycast kontrol ediliyor?
3. Eğilmek hangi iki değeri etkiliyor?
4. Gözcü kör olduğu halde seni nasıl yakalıyor?
5. Ayarlar neden kodda değil de ScriptableObject'te?
6. Yakalandıktan hemen sonra neden tekrar yakalanmıyorsun?
7. Yeni bir düşman eklemek isteseydin hangi dosyalara dokunurdun?
8. `Think` neden true/false döndürüyor?
9. İki Avcı neden aynı yere koşmuyor?
10. Gölge ile diğer düşmanların görüşü arasındaki temel fark ne?
11. Kazancı oyuncu için hem tehlike hem fırsat: neden?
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
7. `GuardBehaviour`'dan türeyen yeni bir sınıf ve bir `GuardConfig` asset'i. `GuardAI` yalnızca yeni bir durum adı gerekiyorsa değişir.
8. Kararı kimin verdiğini söyler: true ise ortak mantık atlanır, false ise görme/kovalama kodu tekrar yazılmadan kullanılır.
9. Çağrılan Avcı `OnAlert`'te yolunu çıkışa çevirir (CutOff). Böylece oyuncu iki yönden sıkışır.
10. Diğerlerinde düşmanın görüş konisi, Gölge'de oyuncunun kamerası önemlidir.
11. Işığı kapatmak onu panele çeker: yeri bilinir, ama panelin yanında olmak tehlikelidir.
12. Klipler arasında ani geçiş yerine yumuşak karışım verir. Hız, konum farkı / süre ile her karede ölçülür.
13. Çözülen çıkarım bir ilerleme bayrağıdır; kayıt sistemi bütün bayrakları zaten yazıyor.
14. İkisi de `IKeypadTerminal` arayüzünü uyguluyor. `KeypadUI` karşısındakinin ne olduğunu bilmez, yalnızca `Submit` çağırır.
15. Sonuç bir sözlükte (`Dictionary<Collider, FloorSurface>`) saklanır.
</details>
