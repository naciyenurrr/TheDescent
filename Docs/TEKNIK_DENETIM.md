# THE DESCENT — Teknik Denetim (2026-12-14)

Dal: `feature/full-game` (yedek: `backup/milestone-1-final`)

## 1. Mevcut durum
- Unity 6000.3.26f1, URP, tek sahne: `Assets/_Project/Scenes/Game/Game.unity`.
- Sahne, editör betiğiyle üretiliyor: **The Descent → Build Game Scene** (`GameSceneBuilder.cs`).
- Toplam 40 C# betiği (~4.300 satır). Konsolda 0 hata, 0 uyarı.
- Varlıklar çok küçük: 15 FBX (toplam ~350 KB), 4 doku (512 px, ~520 KB), 15 WAV (~3,7 MB).
  **Bellek ve varlık boyutu bir sorun değil.**

## 2. Çalışan özellikler (Play modunda test edildi)
| Sistem | Durum |
|---|---|
| Üçüncü şahıs oyuncu (CharacterController, yeni Input System) | Çalışıyor |
| Cinemachine kamera, duvar çarpışması | Çalışıyor |
| Etkileşim (E), odak taraması 0,1 sn'de bir | Çalışıyor |
| Koşullu, dallanan diyalog (ScriptableObject) | Çalışıyor |
| İpucu envanteri + Defter (Tab) | Çalışıyor |
| Kat 7: form → Mara → Kayıt Memuru sorusu → asansör kilidi | Uçtan uca test edildi |
| Yanlış cevap cezası, alarm, 3 hatada oyun sonu | Test edildi |
| Fiziksel asansör, Kat 7 → Kat 6 iniş | Test edildi |
| Açılış rehberi, adım ipuçları, H ipucu tuşu | Test edildi |
| Duraklatma menüsü | Kısmen (görsel olarak görüldü) |

## 3. Eksikler
- Katlar 5–1 yok; Kat 6 sadece yer tutucu.
- Gardiyan yapay zekâsı (devriye/görüş/duyma/takip) yok.
- Kayıt/yükleme sistemi yok.
- Ana menü, Ayarlar, Yapımcılar, yükleme ekranı yok.
- Grafik ayarları yok. Projede sadece "PC" ve "Mobile" kalite seviyeleri var.
- Ses mikseri ve ses ayarları yok.
- Karakter animasyonları prosedürel ve basit (eğilme, toplama, yakalanma yok).
- Sonlar yok (sadece "Bölüm I — Son" kartı).
- Windows build alınmadı.

## 4. Bilgisayarı neden bu kadar yoruyor? (Ölçüm: Play modu, 1920×1080)
| Ölçüm | Değer |
|---|---|
| FPS | **~232 (sınırsız)** |
| Ana iş parçacığı | 4,2 ms/kare |
| Betikler (tümü) | 0,13 ms/kare (sorun değil) |
| Batches / SetPass | 772 / 101 |
| Gölge düşüren nesne | 443 |
| Gerçek zamanlı ışık | 29 (6 tanesi gölgeli, 2'si point light → 16 gölge haritası) |
| SSAO | Açık, tam çözünürlük, yüksek bulanıklık kalitesi |
| VSync / FPS sınırı | **Kapalı / yok** |
| Kamera uzak düzlemi | 5000 m (Cinemachine varsayılanı) |
| GC ayırma | ~10 KB/kare (bir kısmı editörden) |

**Ana neden:** VSync kapalı ve FPS sınırı yok. Ekran kartı saniyede ~230 kare çizmeye
çalışıyor, ekranınız ise 60 kare gösteriyor. Fazladan ~170 kare tamamen boşa harcanıyor.
Bu da ekran kartını ve işlemciyi sürekli %100'de tutuyor.

**İkincil nedenler:**
1. **Gölgeler.** Point light gölgesi 6 yöne çizilir. 6 gölgeli ışık, her karede 16 gölge haritası
   ediyor. Bunun yanında 443 nesne gölge düşürüyor: zemin levhaları ve küçük eşyalar dahil.
2. **SSAO** tam çözünürlükte, ekran boyu pahalı bir efekt.
3. **Statik birleştirme eksik.** Blender modellerinin hiçbiri statik işaretli değil. Bu yüzden 772 batch var.
4. **Occlusion culling** pişirilmemiş. Üst üste duran katlar birbirini gizlediği hâlde çiziliyor.
5. Kamera 5 km uzağa kadar çiziyor.

## 5. En büyük kazancı sağlayacak değişiklikler (öncelik sırasıyla)
1. VSync açık ve FPS sınırı (varsayılan 60). Tek başına yükü ~%70 azaltır.
2. Mesafeye göre ışık ve gölge yönetimi. Sadece kameraya yakın birkaç ışık gölge düşürsün,
   uzak ışıklar kapansın. Point light gölgeleri kaldırılsın.
3. Gölge düşüren nesnelerin ayıklanması: zeminler ve küçük eşyalar gölge düşürmesin.
4. Bütün statik çevre için statik birleştirme ve occlusion culling.
5. Dört kalite seviyesi (Düşük/Orta/Yüksek/Ultra). SSAO, gölge çözünürlüğü ve
   yumuşak gölgeler seviyeye bağlansın.
6. Kamera uzak düzlemi 120 m.
7. Her karede yapılan metin oluşturmanın kaldırılması (GC).

**Pişirilmiş ışık (lightmap):** Çevre tasarımı (Öncelik 4–5) tamamlanınca yapılacak.
Şimdi pişirmek, katlar yeniden tasarlanınca boşa gider. Pişirme sonrası ışıkların çoğu
"Mixed/Baked" moda alınacak.

**Kat yükleme kararı:** Katlar tek sahnede. Sadece içinde bulunulan kat ve komşusu aktif
(`FloorManager`). Toplam varlık boyutu 5 MB'ın altında. Bu yüzden sahneleri ayrı yüklemek
(additive) bellekte anlamlı bir kazanç sağlamaz, asansör geçişini ise yükleme takılmasına açar.
Yedi kat tamamlandığında bellek yeniden ölçülecek. Gerekirse kat başına additive sahneye geçilecek.

## 6. Öncelikli geliştirme planı
1. **Performans** (bu adım): FPS sınırı, ışık/gölge yönetimi, kalite seviyeleri, statik birleştirme,
   occlusion culling, grafik ayarları menüsü.
2. **Oynanış çekirdeği:** oyuncu ivmesi, kamera yumuşatma, eğilme, etkileşim animasyonları, iniş sesleri.
3. **Gardiyan yapay zekâsı:** durum makinesi, görüş konisi, duyma, arama, mesafeye göre güncelleme sıklığı.
4. **Yedi kat:** her kat için kendi mekânı, NPC'si, bulmacası, bekçisi ve hikâye açığa çıkışı.
5. **Arayüz ve akış:** ana menü, ayarlar (ses dahil), kayıt/yükleme, yükleme ekranı, sonlar.
6. **Ses:** mikser, kat müzikleri, takip müziği, ortam sesleri.
7. **Son test, pişirilmiş ışık, Windows build, README.**
