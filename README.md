# Turnuva Yönetim

![Testler](https://github.com/CihanOzden9/turnuva-yonetim/actions/workflows/test.yml/badge.svg)

Şampiyonlar Ligi'nin güncel lig aşaması formatını yöneten bir konsol uygulaması.
36 takım tek bir lig tablosunda 8'er maç oynar; ilk 8 doğrudan Son 16'ya, 9–24.
sıralar play-off'a kalır, 25–36. sıralar elenir. Uygulama takım kaydını,
fikstür oluşturmayı, maç sonucu girmeyi ya da simüle etmeyi, puan tablosunu ve
raporları tek yerden yapar.

**Alan:** Şampiyonlar Ligi turnuvası (lig aşaması) · **Geliştiren:** CihanOzden9

İleri Programlama I (C# · .NET 10) dersinin dönem projesi olarak geliştirildi.

## Çalıştırma

.NET 10 SDK gerekir (`dotnet --version`).

```
dotnet run --project src/Uygulama
```

Testler:

```
dotnet test
```

Kayıtlar programın yanındaki `veri/` klasöründe, her tip kendi JSON
dosyasında durur (ör. `veri/Takim.json`). Klasör `appsettings.json` içindeki
`Depo:Klasor` ayarıyla değiştirilebilir.

## Örnek kullanım

> Menü geliştirme aşamasında; tamamlanınca gerçek bir çalıştırmanın konsol
> çıktısı buraya eklenecek.

Planlanan menü:

```
1) Takım ekle
2) Takımları listele
3) Fikstür oluştur
4) Maç sonucu gir
5) Haftayı simüle et
6) Puan tablosu
7) Raporlar (ülke, gol krallığı, play-off)
0) Çıkış
```

## Mimari

| Proje | Sorumluluk |
| ----- | ---------- |
| `src/Cekirdek` | Kayıtlar (`Takim`), servisler (`TakimServisi`), `IDepo<T>` arayüzü, `Sonuc<T>` |
| `src/Altyapi` | JSON dosya deposu (`JsonDepo<T>`) |
| `src/Uygulama` | Konsol menüsü, DI kayıtları, `appsettings.json` |
| `tests/Testler` | xUnit testleri; servisler dosya yerine bellekte duran `BellekDepo<T>` ile sınanır |

İş kuralları yalnızca `Cekirdek`'tedir ve dosyaya ya da konsola bağımlı
değildir. Servisler depoya `IDepo<T>` arayüzü üzerinden, kurucudan bağlanır;
uygulamada arkasında `JsonDepo<T>`, testlerde `BellekDepo<T>` çalışır. Bütün
servisler `Program.cs`'te DI kabına kaydedilir ve kap açılışta doğrulanır
(`ValidateOnBuild`), böylece eksik bir kayıt program çalışırken değil açılırken
fark edilir.

`TakimServisi` takım ekleme kurallarını uygular: ad boş olamaz, aynı adda
(büyük/küçük harf fark etmeden) ikinci takım eklenemez, güç 1–100 arasında
olmalıdır.

### Hata yönetimi

Başarısızlıklar üç türe ayrılır:

- **Yanlış argüman** (programcı hatası, ör. `null` takım): koruma cümlesiyle
  istisna fırlatılır (`ArgumentNullException.ThrowIfNull`).
- **Yanlış durum** (ör. fikstür oluşturulmadan maç oynatmak):
  `InvalidOperationException`.
- **Olağan başarısızlık** (kullanıcı girdisinden kaynaklanan, ör. boş ad, aynı
  adlı takım, sınır dışı güç): istisna değil, `Sonuc<T>` döner. Menü sonucu
  `switch` ile okuyup `Basarili` ya da `Hatali` mesajını yazar.

## Yapay zekâ kullanımı

Bu projede yapay zekâ araçlarını nasıl kullandığım [`YAPAY-ZEKA.md`](YAPAY-ZEKA.md) dosyasında.
