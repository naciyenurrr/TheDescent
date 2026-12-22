# Düşman kodu: çalışma rehberi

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

## 3. Kat farkları (`GuardConfig` dosyaları)
| Düşman | Fark |
|---|---|
| Gözcü (Kat 6) | `viewDistance = 0`: kör. Duyması yüksek; tekrarlanan ses kovalamayı başlatır. |
| Kazancı (Kat 4) | Makine gürültüsünde ayak sesini zor duyar, karanlıkta az görür (`PowerGrid`). |
| Nöbetçi (Kat 3) | Normalde görüşü %25. İhbar gelince 25 sn tam görür (`WardWatch`). |
| Avcılar (Kat 2) | İki kişi; `alertRadius = 45`, birbirini çağırır. |

## 4. Kendini sına
1. Gardiyan neden her karede düşünmüyor?
2. Neden önce mesafe, en son Raycast kontrol ediliyor?
3. Eğilmek hangi iki değeri etkiliyor?
4. Gözcü kör olduğu halde seni nasıl yakalıyor?
5. Ayarlar neden kodda değil de ScriptableObject'te?
6. Yakalandıktan hemen sonra neden tekrar yakalanmıyorsun?

<details><summary>Cevaplar</summary>

1. Performans için. NavMeshAgent arada hareketi sürdürdüğü için fark edilmez.
2. Raycast daha pahalıdır; ucuz kontroller gereksiz ışını önler.
3. Görülme mesafesi (`crouchVisibility`) ve şüphenin dolma hızı (0,6 katı). Eğilerek yürümek ayrıca daha sessizdir.
4. Sesle yerini bulur, 1,6 m içindeyken seni hisseder (`peripheralDistance`).
5. Aynı kodla farklı düşmanlar yapılır ve değerler Inspector'dan değişir.
6. `CaptureManager.GraceUntil` süresince görmez ve duymaz; ayrıca en uzak devriye noktasından başlar.
</details>
