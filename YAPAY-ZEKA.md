# Yapay Zekâ Kullanım Günlüğü

Bu projede yapay zekâ araçlarını kullanmanız serbesttir. Bu dosya, onları
**nasıl** kullandığınızı gösterir: ne istediniz, ne aldınız, neyi kabul
ettiniz, neyi düzelttiniz ya da reddettiniz ve doğru olduğundan nasıl emin
oldunuz.

İyi bir kayıt kısa ve dürüsttür. "Hepsini yapay zekâ yazdı, çalıştı" bir
kayıt değildir; "testim kırıldı, nedeni şuydu, şöyle düzelttim" bir
kayıttır. **Reddettiğiniz ya da düzelttiğiniz öneriler, kabul ettiklerinizden
daha değerlidir.**

Her önemli adımda (yeni bir servis, bir hata, bir tasarım kararı) tabloya
bir satır ekleyin. Commit'lerinizle aynı gün yazın; sonradan hatırlamak zordur.

| Tarih | Araç | Ne istedim | Ne aldım | Ne yaptım: kabul / düzelttim / reddettim, neden | Nasıl doğruladım |
| ----- | ---- | ---------- | -------- | ----------------------------------------------- | ---------------- |
| 10.12 | Claude Code | Ara teslim için `Takim` kaydı, `TakimServisi` (ekleme kuralları), testler için `BellekDepo` ve 5 alan testi | `TakimServisi.EkleAsync` (boş ad / aynı ad / güç 1–100 dışı → `Hatali`, null → `ArgumentNullException`), `BellekDepo<T>`, `TakimServisiTestleri` | Kabul ettim | `dotnet build` uyarısız, `dotnet test` yeşil, GitHub Actions |
| 15.12 | Claude Code | Haftanın işleri: `Mac`, `TurnuvaAyarlari`, `FiksturServisi`, `MacServisi` + `MacOynandi` olayı, `ISkorUretici`, menü 1–5 ve testleri | Halka düzeninde fikstür eşleştirme, olaylı maç servisi, güce göre Poisson skor üreticisi, 32 yeni test | Kabul ettim | `dotnet build` uyarısız, `dotnet test` 44/44, küçük ayarlarla (4 takım, 2 maç) menüyü elle çalıştırdım |
| 15.12 | Claude Code | Fikstür gerçek formata uysun: 8 hafta, her takım her hafta bir maç | Çember (round-robin) turlarından ilk 8 turu alıp ev/deplasmanı kapalı yürüyüşlerle dengeleyen eşleştirme | Düzelttim: ilk sürüm halka düzeniydi ve hafta sayısı 8'i aşabiliyordu; haftalık tek maç kuralı ve tam 8 hafta testlerini ekleyip algoritmayı değiştirdim | `dotnet test` 47/47 (hafta sayısı, haftalık tek maç, 4 ev / 4 deplasman, tekrarsız eşleşme) |
| 16.12 | Claude Code | Bir özellik daha: puan tablosu | `PuanDurumuServisi` (puan, averaj, atılan gol sıralaması; Son 16 / Play-off / Elendi), menü 6 ve 15 yeni test | Kabul ettim | `dotnet build` uyarısız, `dotnet test` 62/62, 36 takım ve 8 haftalık simülasyonda tabloyu kontrol ettim |
| 19.12 | Claude Code | Plandaki 1. parça: raporlar | `RaporServisi` (ülkeye göre gruplama, gol krallığı, yenilgisizler, tura göre takımlar) ve 11 test | Düzelttim: ilk yazılan bir testin beklentisi yanlıştı (averaj sıralamasını yanlış hesaplamıştım); kod doğruydu, testi düzelttim | `dotnet build` uyarısız, `dotnet test` 73/73 |
| 22.12 | Claude Code | Plandaki 2. parça, ilk yarı: raporları menüye bağla | Menü 7 alt menüsü (ülke, gol krallığı, yenilgisizler, Son 16, play-off); puan tablosu ve raporlar ortak satır yazdırma yardımcısını kullanıyor | Kabul ettim | 36 takım, 8 hafta simülasyonuyla her raporu elle çalıştırıp çıktıyı kontrol ettim |
| 22.12 | Claude Code | Plandaki 2. parça, ikinci yarı (hafta 14): puan tablosu hesabını ölç ve iyileştir | BenchmarkDotNet projesi; önce/sonra ölçümü; takım x maç taraması yerine tek geçişli `Dictionary` toplamı | Düzelttim: benchmark ilk çalıştırmada hiç ölçüm yapmadı, çünkü BenchmarkDotNet'i proje klasörü dışından çalıştırmıştım; proje klasöründen yeniden çalıştırdım. İyileştirmeden önce ölçüm alıp ayrı commit'ledim | `dotnet test` 73/73 değişmeden geçti; 1000 takımda 18,19 ms -> 0,28 ms (65 kat), bellek 627 KB -> 181 KB |
| 23.12 | Claude Code | Plandaki 3. parça: 36 takımlık örnek veri ve hafta 12 (yarış durumu, kilit) | `OrnekVeri`, `TakimServisi.TopluEkleAsync` (hepsi ya da hiçbiri), menü 8; `TakimServisi`, `MacServisi`, `FiksturServisi`'ne `SemaphoreSlim` kilidi; olay kilit bırakıldıktan sonra tetikleniyor; 14 yeni test | Önce yarış testlerini yazıp kilitsiz kodda çalıştırdım: 3 test başarısız oldu (ör. 10 maç sonucundan 9'u kayboldu, iki fikstür birden oluştu), yarışın gerçek olduğunu böyle gördüm. Sonra kilidi ekledim. Servisler `IDisposable` olunca derleyici bir test sınıfında CA1001 uyarısı verdi; test sınıfını da `IDisposable` yaptım | `dotnet build` uyarısız, `dotnet test` 87/87; menü 8 ile 36 takım yükleyip fikstür ve hafta simülasyonunu elle denedim |
| 26.12 | Claude Code | Plandaki 4. parça: veri klasörü, güvenli dosya yazma ve hafta simülasyonunda `Channel` (hafta 12) | `DepoYolu` (veri klasörü çözüm dosyasına göre sabit), `JsonDepo` geçici dosya + taşıma + kilit, `MacServisi.HaftayiSimuleEtAsync` sınırlı kanalla üretici-tüketici, 11 yeni test | Düzelttim (kendi yanlışım): daha önce verilerin `bin/Debug` altına yazıldığını söylemiştim, ölçmeden söylemişim; asıl yer çalışma klasöründeki `veri/` idi, bunu çalıştırıp doğruladım. Güvenli yazma testlerini önce eski kodda çalıştırınca iki gerçek hata çıktı: iptal edilen yazma dosyayı boşaltıyor, iki yazma çakışınca IOException. İlk kanal kodunda parametreye `is` adını verdim (ayrılmış sözcük), derleyici yakaladı. Kanalda tüketici hata verirse üretici sonsuza dek bekleyebilirdi; ortak iptal ve ilk hatayı koruyan düzen kurdum, iki yönde test yazdım | `dotnet build` uyarısız, `dotnet test` 99/99 (5 kez art arda); uygulamayı başka klasörden çalıştırınca veriler proje köküne yazıldı, `.tmp` kalmadı |
| 26.12 | Claude Code | Plandaki 5. parça: README | Güncel README: menü tablosu, gerçek örnek çıktı, mimari, yapılandırma, hata yönetimi, eşzamanlılık, başarım tablosu, test sayıları, derste öğrenilenlerin projedeki yeri | Düzelttim: ilk taslakta iki raporu yan yana gösteren bir blok yazmıştım; uygulama böyle yazmadığı için uydurma bir çıktıydı, gerçek çıktıyla ayrı bloklara çevirdim. Sayıları (99 test, 94 kendi testim, benchmark değerleri) hafızadan değil çalıştırıp ölçerek yazdım | Örnek çıktıyı 36 takım ve 8 haftalık gerçek bir çalıştırmadan aldım; README'deki komutları (`dotnet run`, benchmark) çalıştırıp denedim |

## Değişiklik isteği

Son teslimden sonra reponuza bir **issue** açılacak ve sizden bir değişiklik
istenecek. O değişikliği yaparken kullandığınız yapay zekâ adımlarını da bu
tabloya ekleyin ve pull request açıklamasında bu bölüme bağlantı verin.
