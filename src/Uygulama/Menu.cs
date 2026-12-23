using System.Globalization;
using Cekirdek;
using Microsoft.Extensions.Logging;

namespace Uygulama;

// Konsol menüsü. Yalnızca kullanıcıyla konuşur: girdiyi okur, servisi
// çağırır, sonucu yazar. İş kuralı BURADA DEĞİL, Cekirdek'teki servislerde
// durur; böylece kurallar konsol olmadan test edilebilir.
public sealed class Menu
{
    private readonly TakimServisi _takimlar;
    private readonly FiksturServisi _fikstur;
    private readonly MacServisi _maclar;
    private readonly PuanDurumuServisi _puanDurumu;
    private readonly RaporServisi _raporlar;
    private readonly ILogger<Menu> _gunluk;

    public Menu(TakimServisi takimlar, FiksturServisi fikstur, MacServisi maclar,
                PuanDurumuServisi puanDurumu, RaporServisi raporlar, ILogger<Menu> gunluk)
    {
        _takimlar = takimlar;
        _fikstur = fikstur;
        _maclar = maclar;
        _puanDurumu = puanDurumu;
        _raporlar = raporlar;
        _gunluk = gunluk;

        // Olayın gerçek abonesi: oynanan her maç ekrana yazılır
        _maclar.MacOynandi += MacOynandiYaz;
    }

    public async Task CalistirAsync(CancellationToken iptal)
    {
        _gunluk.LogInformation("Uygulama başladı");

        while (!iptal.IsCancellationRequested)
        {
            Console.WriteLine();
            Console.WriteLine("1) Takım ekle");
            Console.WriteLine("2) Takımları listele");
            Console.WriteLine("3) Fikstür oluştur");
            Console.WriteLine("4) Maç sonucu gir");
            Console.WriteLine("5) Haftayı simüle et");
            Console.WriteLine("6) Puan tablosu");
            Console.WriteLine("7) Raporlar");
            Console.WriteLine("8) Örnek takımları yükle (36 takım)");
            Console.WriteLine("0) Çıkış");
            Console.Write("Seçiminiz: ");

            string? secim = Console.ReadLine();
            if (secim is null or "0")   // null: girdi akışı kapandı
                break;

            try
            {
                switch (secim.Trim())
                {
                    case "1": await TakimEkleAsync(iptal); break;
                    case "2": await TakimlariListeleAsync(iptal); break;
                    case "3": await FiksturOlusturAsync(iptal); break;
                    case "4": await SonucGirAsync(iptal); break;
                    case "5": await HaftaSimuleEtAsync(iptal); break;
                    case "6": await PuanTablosuYazAsync(iptal); break;
                    case "7": await RaporlarAsync(iptal); break;
                    case "8": await OrnekTakimlariYukleAsync(iptal); break;
                    default: Console.WriteLine("Geçersiz seçim."); break;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (InvalidOperationException hata)
            {
                // Yanlış durum (ör. fikstür zaten var) programı düşürmesin
                Console.WriteLine($"İşlem yapılamadı: {hata.Message}");
            }
        }

        _gunluk.LogInformation("Uygulama kapanıyor");
    }

    private async Task TakimEkleAsync(CancellationToken iptal)
    {
        string ad = Sor("Takım adı: ");
        string ulke = Sor("Ülke: ");
        if (!TamSayiOku("Güç (1-100): ", out int guc))
            return;

        Yaz(await _takimlar.EkleAsync(new Takim(ad, ulke, guc), iptal), t => $"Eklendi: {t.Ad}");
    }

    private async Task OrnekTakimlariYukleAsync(CancellationToken iptal)
        => Yaz(await _takimlar.TopluEkleAsync(OrnekVeri.Takimlar, iptal), sayi => $"{sayi} örnek takım yüklendi.");

    private async Task TakimlariListeleAsync(CancellationToken iptal)
    {
        var takimlar = await _takimlar.ListeleAsync(iptal);
        if (takimlar.Count == 0)
        {
            Console.WriteLine("Henüz takım yok.");
            return;
        }

        foreach (var t in takimlar)
            Console.WriteLine($"{t.Ad} ({t.Ulke}) - güç {t.Guc}");
    }

    private async Task FiksturOlusturAsync(CancellationToken iptal)
        => Yaz(await _fikstur.OlusturAsync(iptal), m => $"Fikstür oluşturuldu: {m.Count} maç.");

    private async Task SonucGirAsync(CancellationToken iptal)
    {
        var oynanmamis = (await _maclar.ListeleAsync(iptal)).Where(m => !m.Oynandi).Take(10).ToList();
        if (oynanmamis.Count == 0)
        {
            Console.WriteLine("Oynanacak maç yok.");
            return;
        }

        foreach (var m in oynanmamis)
            Console.WriteLine($"{m.Id}) Hafta {m.Hafta}: {m.Ev} - {m.Deplasman}");

        if (!TamSayiOku("Maç no: ", out int id)
            || !TamSayiOku("Ev sahibi golü: ", out int evGol)
            || !TamSayiOku("Deplasman golü: ", out int depGol))
            return;

        if (evGol < 0 || depGol < 0)
        {
            Console.WriteLine("Gol sayısı negatif olamaz.");
            return;
        }

        Yaz(await _maclar.SonucGirAsync(id, evGol, depGol, iptal), m => $"Kaydedildi: maç {m.Id}");
    }

    private async Task HaftaSimuleEtAsync(CancellationToken iptal)
    {
        if (!TamSayiOku("Hafta no: ", out int hafta))
            return;

        Yaz(await _maclar.HaftayiSimuleEtAsync(hafta, iptal), m => $"{hafta}. hafta: {m.Count} maç oynandı.");
    }

    private async Task PuanTablosuYazAsync(CancellationToken iptal)
    {
        var tablo = await _puanDurumu.HesaplaAsync(iptal);
        if (tablo.Count == 0)
        {
            Console.WriteLine("Henüz takım yok.");
            return;
        }

        SatirBasligiYaz(durumlu: true);
        for (int i = 0; i < tablo.Count; i++)
            SatirYaz(i + 1, tablo[i], DurumYazisi(_puanDurumu.DurumBelirle(i + 1)));
    }

    private async Task RaporlarAsync(CancellationToken iptal)
    {
        while (!iptal.IsCancellationRequested)
        {
            Console.WriteLine();
            Console.WriteLine("  1) Ülkeye göre");
            Console.WriteLine("  2) Gol krallığı (ilk 5)");
            Console.WriteLine("  3) Yenilgisiz takımlar");
            Console.WriteLine("  4) Son 16'ya kalanlar");
            Console.WriteLine("  5) Play-off'a kalanlar");
            Console.WriteLine("  0) Geri");
            Console.Write("Rapor: ");

            string? secim = Console.ReadLine();
            if (secim is null or "0")
                return;

            switch (secim.Trim())
            {
                case "1": await UlkeRaporuYazAsync(iptal); break;
                case "2": SatirlariYaz("Gol krallığı", await _raporlar.EnCokGolAtanlarAsync(5, iptal)); break;
                case "3": SatirlariYaz("Yenilgisiz takımlar", await _raporlar.YenilgisizTakimlarAsync(iptal)); break;
                case "4": SatirlariYaz("Son 16", await _raporlar.TurDurumunaGoreAsync(TurDurumu.Son16, iptal)); break;
                case "5": SatirlariYaz("Play-off", await _raporlar.TurDurumunaGoreAsync(TurDurumu.PlayOff, iptal)); break;
                default: Console.WriteLine("Geçersiz seçim."); break;
            }
        }
    }

    private async Task UlkeRaporuYazAsync(CancellationToken iptal)
    {
        var rapor = await _raporlar.UlkeRaporuAsync(iptal);
        if (rapor.Count == 0)
        {
            Console.WriteLine("Henüz takım yok.");
            return;
        }

        Console.WriteLine($"{"Ülke",-12} {"Takım",5} {"Ort. puan",10}");
        foreach (var r in rapor)
            Console.WriteLine($"{r.Ulke,-12} {r.TakimSayisi,5} {r.OrtalamaPuan.ToString("F2", CultureInfo.CurrentCulture),10}");
    }

    private static void SatirlariYaz(string baslik, IReadOnlyList<PuanSatiri> satirlar)
    {
        Console.WriteLine($"-- {baslik} --");
        if (satirlar.Count == 0)
        {
            Console.WriteLine("Kayıt yok.");
            return;
        }

        SatirBasligiYaz(durumlu: false);
        for (int i = 0; i < satirlar.Count; i++)
            SatirYaz(i + 1, satirlar[i], durum: null);
    }

    private static void SatirBasligiYaz(bool durumlu)
        => Console.WriteLine($"{"#",3} {"Takım",-20} {"O",2} {"G",2} {"B",2} {"M",2} {"AG",3} {"YG",3} {"Av",3} {"P",3}{(durumlu ? "  Durum" : "")}");

    private static void SatirYaz(int sira, PuanSatiri s, string? durum)
        => Console.WriteLine($"{sira,3} {s.Takim.Ad,-20} {s.O,2} {s.G,2} {s.B,2} {s.M,2} {s.AG,3} {s.YG,3} {s.Averaj,3} {s.Puan,3}{(durum is null ? "" : "  " + durum)}");

    private static string DurumYazisi(TurDurumu durum) => durum switch
    {
        TurDurumu.Son16 => "Son 16",
        TurDurumu.PlayOff => "Play-off",
        TurDurumu.Elendi => "Elendi",
        _ => throw new InvalidOperationException("Bilinmeyen durum."),
    };

    private static void Yaz<T>(Sonuc<T> sonuc, Func<T, string> basariMesaji)
    {
        string mesaj = sonuc switch
        {
            Basarili<T>(var deger) => basariMesaji(deger),
            Hatali<T>(var neden) => $"Olmadı: {neden}",
            _ => throw new InvalidOperationException(),
        };
        Console.WriteLine(mesaj);
    }

    private static void MacOynandiYaz(object? gonderen, MacOynandiBilgisi bilgi)
        => Console.WriteLine($"Maç oynandı: {bilgi.Mac.Ev} {bilgi.Mac.EvGol}-{bilgi.Mac.DepGol} {bilgi.Mac.Deplasman}");

    private static string Sor(string soru)
    {
        Console.Write(soru);
        return Console.ReadLine()?.Trim() ?? "";
    }

    private static bool TamSayiOku(string soru, out int deger)
    {
        if (int.TryParse(Sor(soru), NumberStyles.Integer, CultureInfo.InvariantCulture, out deger))
            return true;

        Console.WriteLine("Geçerli bir sayı girin.");
        return false;
    }
}
