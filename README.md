# Turnuva Yönetim

![Testler](https://github.com/CihanOzden9/turnuva-yonetim/actions/workflows/test.yml/badge.svg)

Şampiyonlar Ligi'nin güncel lig aşaması formatını yöneten bir konsol uygulaması.
36 takım tek bir lig tablosunda 8'er maç oynar; ilk 8 doğrudan Son 16'ya, 9–24.
sıralar play-off'a kalır, 25–36. sıralar elenir. Uygulama takım kaydını, fikstür
oluşturmayı, maç sonucu girmeyi ya da simüle etmeyi, puan tablosunu ve raporları
tek yerden yapar.

**Alan:** Şampiyonlar Ligi turnuvası (lig aşaması) · **Geliştiren:** CihanOzden9

İleri Programlama I (C# · .NET 10) dersinin dönem projesi olarak geliştirildi.

## Çalıştırma

.NET 10 SDK gerekir (`dotnet --version`). Komutları proje kökünden çalıştırın.

```
dotnet run --project src/Uygulama
```

Testler:

```
dotnet test
```

Hızlı deneme için menüden **8) Örnek takımları yükle**, ardından **3) Fikstür oluştur**
ve **5) Haftayı simüle et** yeterli.

Kayıtlar proje kökündeki `veri/` klasöründe, her tip kendi JSON dosyasında durur
(`veri/Takim.json`, `veri/Mac.json`). Klasör programı hangi dizinden başlattığınıza
bağlı değildir; `Proje.slnx` bulunamazsa (yayınlanmış uygulama) programın yanına konur.
`veri/` git'e eklenmez. Silerseniz turnuva sıfırlanır.

## Menü

| Seçim | İş |
| ----- | -- |
| 1 | Takım ekle (ad, ülke, güç 1–100) |
| 2 | Takımları listele |
| 3 | Fikstür oluştur (8 hafta, haftada 18 maç) |
| 4 | Maç sonucu gir |
| 5 | Haftayı simüle et (güce göre rastgele skor) |
| 6 | Puan tablosu (Son 16 / Play-off / Elendi durumuyla) |
| 7 | Raporlar: ülkeye göre, gol krallığı, yenilgisiz takımlar, Son 16, play-off |
| 8 | Örnek 36 takımı yükle |
| 0 | Çıkış |

## Örnek kullanım

Aşağıdaki çıktı gerçek bir çalıştırmadandır: 36 örnek takım yüklenmiş, fikstür kurulmuş ve
8 haftanın tamamı simüle edilmiştir. Günlük (`info`) satırları ve menü tekrarları çıkarıldı;
skorlar rastgele olduğu için her çalıştırmada değişir.

```
Seçiminiz: 8
36 örnek takım yüklendi.
Seçiminiz: 3
Fikstür oluşturuldu: 144 maç.
Seçiminiz: 5
Hafta no: 1
Maç oynandı: Real Madrid 2-0 Slovan Bratislava
Maç oynandı: Manchester City 2-1 Sturm Graz
Maç oynandı: Brest 2-2 Bayern Münih
... (15 maç daha)
1. hafta: 18 maç oynandı.
Seçiminiz: 6
  # Takım                 O  G  B  M  AG  YG  Av   P  Durum
  1 Sporting              8  7  1  0  21   9  12  22  Son 16
  2 Club Brugge           8  7  0  1  17   7  10  21  Son 16
  3 Paris Saint-Germain   8  5  2  1  14   5   9  17  Son 16
  4 Atlético Madrid       8  5  2  1  14   9   5  17  Son 16
  5 Real Madrid           8  5  1  2  15   9   6  16  Son 16
  6 Bologna               8  5  1  2  14  11   3  16  Son 16
  7 Aston Villa           8  5  0  3  21  13   8  15  Son 16
  8 Bayern Münih          8  4  3  1  16   8   8  15  Son 16
  9 Crvena Zvezda         8  4  2  2  14  13   1  14  Play-off
 10 Arsenal               8  4  1  3  12   8   4  13  Play-off
...
 23 Milan                 8  3  1  4  12  17  -5  10  Play-off
 24 Young Boys            8  3  1  4  13  19  -6  10  Play-off
 25 Girona                8  2  3  3   9   9   0   9  Elendi
 26 Feyenoord             8  2  3  3  10  12  -2   9  Elendi
...
```

Raporlar (menü 7), aynı lig için. Ülkeye göre rapor (ilk 5 satır):

```
Ülke         Takım  Ort. puan
Belçika          1      21,00
Portekiz         2      16,50
Sırbistan        1      14,00
İspanya          4      13,00
İngiltere        4      12,75
...
```

Gol krallığı ve yenilgisiz takımlar:

```
-- Gol krallığı --
  # Takım                 O  G  B  M  AG  YG  Av   P
  1 Sporting              8  7  1  0  21   9  12  22
  2 Aston Villa           8  5  0  3  21  13   8  15
  3 Liverpool             8  4  0  4  19  18   1  12
  4 Club Brugge           8  7  0  1  17   7  10  21
  5 Bayern Münih          8  4  3  1  16   8   8  15
-- Yenilgisiz takımlar --
  # Takım                 O  G  B  M  AG  YG  Av   P
  1 Sporting              8  7  1  0  21   9  12  22
```

## Mimari

| Proje | Sorumluluk |
| ----- | ---------- |
| `src/Cekirdek` | Kayıtlar (`Takim`, `Mac`, `PuanSatiri`, `UlkeRaporu`), servisler, `IDepo<T>`, `ISkorUretici`, `Sonuc<T>`, `TurnuvaAyarlari`. Dosyaya ve konsola bağımlı değildir |
| `src/Altyapi` | `JsonDepo<T>` (JSON dosya deposu), `DepoYolu` (veri klasörünün yeri) |
| `src/Uygulama` | Konsol menüsü, DI kayıtları (`Program.cs`), `appsettings.json` |
| `tests/Testler` | xUnit testleri; servisler dosya yerine bellekte duran `BellekDepo<T>` ile sınanır |
| `bench/Benchmarks` | BenchmarkDotNet ölçümü (elle çalıştırılır) |

İş kuralları yalnızca `Cekirdek`'tedir. Menü girdiyi okur, servisi çağırır, sonucu yazar; kural
içermez. Servisler depoya `IDepo<T>` arayüzü üzerinden, kurucudan bağlanır: uygulamada arkasında
`JsonDepo<T>`, testlerde `BellekDepo<T>` çalışır. Bütün servisler `Program.cs`'te DI kabına
kaydedilir ve kap açılışta doğrulanır (`ValidateOnBuild`); eksik bir kayıt program çalışırken
değil açılırken fark edilir.

| Servis | Ne yapar |
| ------ | -------- |
| `TakimServisi` | Takım ekleme (tek ve toplu), listeleme. Boş ad, aynı ad, 1–100 dışı güç reddedilir |
| `FiksturServisi` | 8 haftalık fikstür kurar (aşağıda) |
| `MacServisi` | Sonuç girme, tek maç ve hafta simülasyonu, ayarlardan puanlama; `MacOynandi` olayını tetikler |
| `PuanDurumuServisi` | Puan tablosu (puan, averaj, atılan gol) ve sıraya göre tur durumu |
| `RaporServisi` | Ülkeye göre gruplama, gol krallığı, yenilgisizler, tura göre takımlar (LINQ) |
| `GucTabanliSkorUretici` | `ISkorUretici`'nin gerçek sürümü: takım gücüne göre Poisson dağılımlı skor |

Simülasyondaki rastgelelik `ISkorUretici` ile dışarıdan verilir; testlerde sabit skor veren sahte
bir sürüm kullanılır.

### Fikstür

Gerçek formattaki gibi lig aşaması **8 hafta** sürer, her takım **her hafta tam bir maç** oynar ve
8 farklı rakiple eşleşir (4 maç evinde, 4 maç deplasmanda). Çember (round-robin) yöntemiyle
kurulan turlardan ilk 8'i alınır; ev/deplasman dağılımı her takımda eşit çıkacak biçimde
yönlendirilir. Gerçek Şampiyonlar Ligi'ndeki torbalı kura **uygulanmadı**: `Takim` kaydında torba
bilgisi yok, rakipler halka düzenine göre seçilir.

### Yapılandırma

Kurallar kodda değil `appsettings.json`'ın `Turnuva` bölümündedir (`IOptions<TurnuvaAyarlari>`):

| Ayar | Değer | Anlamı |
| ---- | ----- | ------ |
| `TakimSayisi` | 36 | Fikstür için gereken takım sayısı (çift olmalı) |
| `MacSayisi` | 8 | Her takımın maç sayısı (çift ve takım sayısından küçük) |
| `GalibiyetPuani` / `BeraberlikPuani` | 3 / 1 | Puanlama |
| `DogrudanTur` / `PlayOffSon` | 8 / 24 | Son 16 ve play-off sınırları (sıra) |

Günlükleme `ILogger<T>` ve mesaj şablonlarıyla yapılır (ör. `"{Ev} {EvGol}-{DepGol} {Dep}"`).

## Hata yönetimi

Başarısızlıklar üç türe ayrılır:

- **Yanlış argüman** (programcı hatası): koruma cümlesiyle istisna. Örnekler:
  `ArgumentNullException.ThrowIfNull(takim)`, negatif gol için
  `ArgumentOutOfRangeException.ThrowIfNegative`.
- **Yanlış durum**: `InvalidOperationException`. Örnekler: fikstür zaten kurulmuşken yeniden
  kurmak, oynanmamış maçın puanını hesaplamak. Menü bunu yakalayıp "İşlem yapılamadı" yazar.
- **Olağan başarısızlık** (kullanıcı girdisinden gelen): istisna değil `Sonuc<T>`. Örnekler: boş
  takım adı, aynı adlı takım, bulunamayan ya da zaten oynanmış maç, takım sayısı ayarla
  uyuşmuyor. Menü sonucu `switch` ile okuyup `Basarili` ya da `Hatali` mesajını yazar.

Toplu takım ekleme **hepsi ya da hiçbiri** çalışır: tek takım geçersizse ya da çakışıyorsa
hiçbiri eklenmez.

## Eşzamanlılık

Servisler "oku, değiştir, yaz" yapar. İki çağrı aynı anda girerse ikisi de eski listeyi okuyup biri
diğerinin yazdığını ezebilirdi (kayıp güncelleme). Bu gerçekten yaşanıyordu: testler önce
kilitsiz kodda çalıştırıldığında 10 maç sonucundan 9'u kayboldu, iki fikstür birden oluştu.

- **Kilit:** `TakimServisi`, `MacServisi` ve `FiksturServisi` bu adımları `SemaphoreSlim` ile
  sıraya sokar. `MacOynandi` olayı kilit bırakıldıktan sonra tetiklenir; abone servise geri
  dönse bile kilitlenme olmaz.
- **Güvenli yazma:** `JsonDepo` önce geçici dosyaya yazıp sonra asıl dosyanın üstüne taşır. Eski
  sürümde iptal edilen bir yazma mevcut dosyayı boşaltıyordu, eşzamanlı yazmalar `IOException`
  veriyordu; ikisi de testlerle gösterilip düzeltildi.
- **Kanal (`Channel<T>`):** hafta simülasyonu üretici–tüketici çalışır. Üretici skorları sınırlı
  bir kanala yazar, tüketici geldikçe kaydeder ve olayı tetikler; sonuçlar hafta bitmeden ekrana
  düşer. Taraflardan biri hata alırsa ortak iptal öbürünün kanalda sonsuza dek beklemesini
  önler. 18 maçlık bir hafta zaten çok hızlı olduğundan **hız kazancı yoktur**; kazanç mimaridedir
  (canlı sonuç, tek yazıcı, geri basınç). Skoru tek üretici ürettiği için `Random` paylaşılmaz.

Kilit tek bir program içinde korur; iki ayrı program aynı `veri/` klasörüne yazarsa korumaz.
Tek kullanıcılı bu uygulama için yeterlidir.

## Başarım

Puan tablosu hesabı (`PuanDurumuServisi`) ilk yazıldığında her takım için bütün maçları baştan
tarıyordu (takım × maç). BenchmarkDotNet ile ölçüldü, sonra maçlar tek geçişte dolaşılıp
toplamlar bir `Dictionary`'de biriktirilerek iyileştirildi. Her takım 8 maç oynamış, bütün maçlar
bitmiş durumda:

| Takım sayısı | Önce | Sonra | Hızlanma | Bellek (önce → sonra) |
| ------------ | ---- | ----- | -------- | --------------------- |
| 36 | 33,97 µs | 5,66 µs | 6 kat | 24,4 KB → 8,3 KB |
| 360 | 2.173,72 µs | 58,91 µs | 37 kat | 228,9 KB → 69,2 KB |
| 1000 | 18.191,48 µs | 279,63 µs | 65 kat | 627,0 KB → 180,6 KB |

Önce takım sayısı arttıkça süre karesel büyüyordu (2,8 kat takım → 8,4 kat süre), şimdi
neredeyse doğrusal. 36 takımlık gerçek ligde ikisi de mikrosaniyeler düzeyindedir, kullanıcı
farkı hissetmez; kazanç büyük liglerde görünür. Ölçüm ortamı: AMD Ryzen 7 7435HS, .NET 10.0.12,
BenchmarkDotNet 0.15.8. Mevcut testler iyileştirmeden önce ve sonra aynen geçti.

Yeniden ölçmek için (BenchmarkDotNet projeyi bulunduğu klasörden arar):

```
cd bench/Benchmarks
dotnet run -c Release
```

## Testler

`dotnet test` ile **99 test** çalışır; 5'i şablondan gelir, **94'ü bu projeye aittir**. Servis
testleri dosya yerine `BellekDepo<T>` kullanır. Boş, sınır ve geçersiz girdi durumları ile
`[Theory]/[InlineData]` sınır değerleri vardır. Ayrıca:

- eşitlikte sıralama (puan → averaj → atılan gol), Son 16 / play-off / elenme sınırları (8/9, 24/25),
- ayar değişince puanlamanın değişmesi (`Options.Create(...)`),
- iptal edilmiş token'ın `OperationCanceledException` vermesi,
- eşzamanlılık: aynı anda ekleme, sonuç girme, fikstür kurma; kanalda iki yönde hata iletimi,
- `JsonDepo` güvenli yazma ve `DepoYolu`.

Her push'ta GitHub Actions derler ve testleri çalıştırır (rozet yukarıda).

## Derste öğrenilenlerin projedeki yeri

| Konu | Nerede |
| ---- | ------ |
| `record` (2. hf) | `Takim`, `Mac`, `PuanSatiri`, `UlkeRaporu`, `Sonuc<T>` |
| Jenerikler (3. hf) | `IDepo<T>` / `JsonDepo<T>`; `Takim` ve `Mac` iki ayrı depoda |
| Olay (4. hf) | `MacServisi.MacOynandi`; abonesi `Menu` (oynanan maçı yazar) |
| LINQ, desen eşleme (6. hf) | `RaporServisi`, `PuanDurumuServisi`; `DurumBelirle` (ilişkisel desen), `PuanlariHesapla` (özellik deseni) |
| Hata yönetimi (9. hf) | Yukarıdaki üç tür; `Sonuc<T>` |
| DI, yapılandırma, günlükleme (10. hf) | `Program.cs`, `TurnuvaAyarlari`, `ILogger<T>` |
| `async`, `CancellationToken` (11. hf) | Menüden servise, servisten depoya iletilir; `Task.WhenAll` ile takım ve maç okuması |
| Eşzamanlılık (12. hf, artı puan) | Kilit, güvenli yazma, `Channel<T>` |
| Başarım (14. hf, artı puan) | BenchmarkDotNet, `Dictionary` ile tek geçiş |

## Yapay zekâ kullanımı

Bu projede yapay zekâ araçlarını nasıl kullandığım [`YAPAY-ZEKA.md`](YAPAY-ZEKA.md) dosyasında.
